using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

internal static partial class BattleAttackCalculator
{
    private static class TargetResolver
    {
        private const int PercentMax = 100;

        public sealed record Context(
            BattleState State,
            IEngineContext Engine,
            BattleUnit Attacker,
            UnitAttackDefinition Attack,
            UnitAttackStats AttackStats);

        public static TargetInfo Resolve(BattleAttackTarget target, Context context)
        {
            return target switch
            {
                BattleAttackUnitTarget unitTarget => ResolveUnit(unitTarget, context),
                BattleAttackTileTarget tileTarget => ResolveTile(tileTarget, context)
            };
        }

        public static ImmutableArray<BattleUnitId> RollUnitIds(
            BattleAttackTarget target,
            IReadOnlyList<BattleUnitId> hitIds,
            Context context,
            IRandomProvider random)
        {
            BattleUnitId? targetId = target.GetUnitId();

            if (targetId is null)
            {
                return [];
            }

            BattleUnit targetUnit = context.State.GetUnit(targetId.Value);

            return RollAreaUnitIds(context.AttackStats.Reach.Area, targetUnit, hitIds, context, random);
        }

        public static BattleUnitId[] RollProtectorIds(IReadOnlyList<BattleUnitId> targetIds, Context context, IRandomProvider random)
        {
            if (!IgnoresProtection(context))
            {
                List<BattleUnitId> unitIds = [];

                foreach (BattleUnitId targetId in targetIds)
                {
                    BattleUnit? protector = FindProtector(targetId, targetIds, context);

                    int percent = GetProtectionPercent(protector, context);
                    if (protector is not null && percent > 0 && random.Next(PercentMax) < percent)
                    {
                        unitIds.Add(protector.Id);
                    }
                    else
                    {
                        unitIds.Add(targetId);
                    }
                }

                return [.. unitIds];
            }
            else
            {
                return [.. targetIds];
            }
        }

        private static BattleUnit? FindProtector(BattleUnitId targetId, IReadOnlyList<BattleUnitId> targetIds, Context context)
        {
            BattleUnit target = context.State.GetUnit(targetId);
            GridPosition position = context.State.GetUnitPosition(targetId);

            if (target.Side == context.Attacker.Side || !position.IsBackLine)
            {
                return null;
            }

            BattleUnit? protector = GetPositionUnit(target.Side, GridPosition.AtFrontLine(position.Flank), context);

            if (protector is null || protector.Id == targetId || targetIds.Contains(protector.Id))
            {
                return null;
            }

            return protector;
        }

        private static bool IgnoresProtection(Context context)
        {
            return GetEffects(context.Attacker, context).Any(effects => effects.IgnoreAttackProtection);
        }

        private static int GetProtectionPercent(BattleUnit? protector, Context context)
        {
            if (protector is null)
            {
                return 0;
            }

            return Math.Clamp(GetEffects(protector, context).Sum(effects => effects.AttackProtectionPercent), 0, PercentMax);
        }

        public static (int Percent, bool Variable) GetCover(BattleUnitId id, IReadOnlyList<BattleUnitId> ids, Context context)
        {
            BattleUnit? protector = IgnoresProtection(context) ? null : FindProtector(id, ids, context);
            int percent = GetProtectionPercent(protector, context);
            if (protector is null || percent == 0)
            {
                return (0, false);
            }

            // RollUnitIds runs before RollProtectorIds. A protector also selected
            // as an extra target cannot intercept. Bound both cases without rolling.
            return CoverFor(context.AttackStats.Reach.Area);

            (int, bool) CoverFor(UnitAttackArea area) => area switch
            {
                UnitAttackArea.Pierce { ChancePercent: >= PercentMax } => (0, false),
                UnitAttackArea.Pierce { ChancePercent: > 0 } => (percent, true),
                UnitAttackArea.Pierce pierce => CoverFor(pierce.Area),
                UnitAttackArea.WhenWounded wound when IsWounded(wound, context) => CoverFor(wound.Area),
                UnitAttackArea.StatusUnits status when status.ChancePercent > 0 && HasStatus(protector, status.Type) => (percent, true),
                UnitAttackArea.StatusUnits status => CoverFor(status.Area),
                UnitAttackArea.SlowerUnits slower => (percent, GetSlowerUnitChancePercent(protector, slower, context) > 0),
                UnitAttackArea.RandomPick pick => (percent, GetRandomPickCount(pick, context) > 0 && CanPick(protector, pick, context)),
                UnitAttackArea.ChancePick => (percent, true),
                _ => (percent, false)
            };
        }

        private static ImmutableArray<UnitModifierEffects> GetEffects(BattleUnit unit, Context context)
        {
            UnitDefinition definition = context.Engine.Definitions.GetUnit(unit.DefinitionId);

            return UnitModifierCalculator.GetEffects(
                unit.Modifiers,
                definition,
                unit.Level,
                unit.Hitpoints,
                context.Engine.Definitions,
                context.Engine.Globals);
        }

        private static TargetInfo ResolveUnit(BattleAttackUnitTarget target, Context context)
        {
            BattleUnit targetUnit = context.State.GetUnit(target.UnitId);

            if (!IsTargetSide(context, targetUnit.Side))
            {
                return TargetInfo.Fail(BattleCommandError.TargetIncorrect);
            }

            if (!IsReachable(context, targetUnit))
            {
                return TargetInfo.Fail(BattleCommandError.TargetNotReachable);
            }

            IReadOnlyList<BattleUnit> units = GetAreaUnits(context.AttackStats.Reach.Area, targetUnit, context);

            if (units.Count > 0)
            {
                return new TargetInfo([.. units.Select(unit => new BattleAttackUnitTarget(unit.Id))], null);
            }
            else
            {
                return TargetInfo.Fail(BattleCommandError.TargetIncorrect);
            }
        }

        private static TargetInfo ResolveTile(BattleAttackTileTarget target, Context context)
        {
            if (context.AttackStats.Reach.Area is not UnitAttackArea.All)
            {
                return TargetInfo.Fail(BattleCommandError.AttackRequiresUnitTarget);
            }

            if (!IsTargetSide(context, target.Side))
            {
                return TargetInfo.Fail(BattleCommandError.TargetIncorrect);
            }

            List<BattleUnit> units = [.. EnumerateSideUnits(context, target.Side)];

            if (units.Count <= 0)
            {
                return TargetInfo.Fail(BattleCommandError.TargetIncorrect);
            }

            if (!units.Any(unit => IsReachable(context, unit)))
            {
                return TargetInfo.Fail(BattleCommandError.TargetNotReachable);
            }

            return new TargetInfo([.. units.Select(unit => new BattleAttackUnitTarget(unit.Id))], null);
        }

        private static IReadOnlyList<BattleUnit> GetAreaUnits(UnitAttackArea area, BattleUnit targetUnit, Context context)
        {
            return area switch
            {
                UnitAttackArea.All => GetAllUnits(targetUnit, context),
                UnitAttackArea.AllReachable => GetAllReachableUnits(targetUnit, context),
                UnitAttackArea.NearestLineOrAll => GetNearestLineOrAllUnits(targetUnit, context),
                UnitAttackArea.Pattern pattern => GetPatternUnits(targetUnit, pattern, context),
                UnitAttackArea.Block block => GetBlockUnits(targetUnit, block, context),
                UnitAttackArea.NearNeighbor => GetNearNeighborUnits(targetUnit, context),
                UnitAttackArea.NearLine => GetNearLineUnits(targetUnit, context),
                UnitAttackArea.NearPierce => GetNearPierceUnits(targetUnit, context),
                UnitAttackArea.Pierce pierce => GetAreaUnits(pierce.Area, targetUnit, context),
                UnitAttackArea.RandomPick pick => GetRandomPickUnits(targetUnit, pick, context),
                UnitAttackArea.SlowerUnits slowerUnits => GetSlowerUnits(targetUnit, slowerUnits, context),
                UnitAttackArea.WhenWounded whenWounded => GetWhenWoundedUnits(targetUnit, whenWounded, context),
                UnitAttackArea.StatusUnits statusUnits => GetStatusUnits(targetUnit, statusUnits, context),
                UnitAttackArea.ChancePick chancePick => GetAreaUnits(chancePick.Area, targetUnit, context)
            };
        }

        private static ImmutableArray<BattleUnitId> RollAreaUnitIds(
            UnitAttackArea area,
            BattleUnit targetUnit,
            IReadOnlyList<BattleUnitId> hitIds,
            Context context,
            IRandomProvider random)
        {
            return area switch
            {
                UnitAttackArea.All => [],
                UnitAttackArea.AllReachable => [],
                UnitAttackArea.NearestLineOrAll => [],
                UnitAttackArea.Pattern => [],
                UnitAttackArea.Block => [],
                UnitAttackArea.NearNeighbor => [],
                UnitAttackArea.NearLine => [],
                UnitAttackArea.NearPierce => [],
                UnitAttackArea.Pierce pierce => RollPierceUnitIds(targetUnit, pierce, hitIds, context, random),
                UnitAttackArea.RandomPick pick => RollRandomPickUnitIds(targetUnit, pick, hitIds, context, random),
                UnitAttackArea.SlowerUnits slowerUnits => RollSlowerUnitIds(targetUnit, slowerUnits, hitIds, context, random),
                UnitAttackArea.WhenWounded whenWounded => RollWhenWoundedUnitIds(targetUnit, whenWounded, hitIds, context, random),
                UnitAttackArea.StatusUnits statusUnits => RollStatusUnitIds(targetUnit, statusUnits, hitIds, context, random),
                UnitAttackArea.ChancePick chancePick => RollChancePickUnitIds(targetUnit, chancePick, hitIds, context, random)
            };
        }

        private static IReadOnlyList<BattleUnit> GetAllUnits(BattleUnit targetUnit, Context context)
        {
            List<BattleUnit> units = [.. EnumerateSideUnits(context, targetUnit.Side)];

            if (units.Contains(targetUnit))
            {
                return units;
            }
            else
            {
                return [];
            }
        }

        private static IReadOnlyList<BattleUnit> GetAllReachableUnits(BattleUnit targetUnit, Context context)
        {
            List<BattleUnit> units = [targetUnit];

            foreach (BattleUnit unit in EnumerateSideUnits(context, targetUnit.Side))
            {
                if (unit.Id != targetUnit.Id && IsReachable(context, unit))
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        private static IReadOnlyList<BattleUnit> GetNearestLineOrAllUnits(BattleUnit targetUnit, Context context)
        {
            bool inNearestLine = ReachCalculator.IsInNearestLine(context.State, context.Attacker);
            List<BattleUnit> units = [targetUnit];

            foreach (BattleUnit unit in EnumerateSideUnits(context, targetUnit.Side))
            {
                if (unit.Id != targetUnit.Id && (inNearestLine || ReachCalculator.IsInNearestLine(context.State, unit)))
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        private static IReadOnlyList<BattleUnit> GetPatternUnits(BattleUnit targetUnit, UnitAttackArea.Pattern pattern, Context context)
        {
            GridPosition targetPosition = context.State.GetUnitPosition(targetUnit.Id);
            IReadOnlyList<BattleUnit> units = GetOffsetUnits(targetUnit, targetPosition, pattern.Offsets, context);

            if (units.Count <= 1 && pattern.BothLines && IsLarge(targetUnit, context))
            {
                return GetOffsetUnits(targetUnit, GridPosition.AtBackLine(targetPosition.Flank), pattern.Offsets, context);
            }
            else
            {
                return units;
            }
        }

        private static IReadOnlyList<BattleUnit> GetOffsetUnits(
            BattleUnit targetUnit,
            GridPosition position,
            ImmutableArray<UnitAttackAreaOffset> offsets,
            Context context)
        {
            List<BattleUnit> units = [targetUnit];

            foreach (UnitAttackAreaOffset offset in offsets)
            {
                BattleUnit? unit = GetPositionUnit(targetUnit.Side, new GridPosition(position.Line + offset.Line, position.Flank + offset.Flank), context);

                if (unit is not null && !units.Contains(unit))
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        private static IReadOnlyList<BattleUnit> GetBlockUnits(BattleUnit targetUnit, UnitAttackArea.Block block, Context context)
        {
            GridPosition attackerPosition = context.State.GetUnitPosition(context.Attacker.Id);
            GridPosition targetPosition = context.State.GetUnitPosition(targetUnit.Id);
            List<BattleUnit> units = [targetUnit];

            foreach (GridPosition position in AttackAreaCalculator.GetBlockPositions(block, targetPosition, attackerPosition))
            {
                BattleUnit? unit = GetPositionUnit(targetUnit.Side, position, context);

                if (unit is not null && !units.Contains(unit))
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        private static IReadOnlyList<BattleUnit> GetNearNeighborUnits(BattleUnit targetUnit, Context context)
        {
            GridPosition attackerPosition = context.State.GetUnitPosition(context.Attacker.Id);
            GridPosition targetPosition = context.State.GetUnitPosition(targetUnit.Id);

            foreach (GridPosition position in AttackAreaCalculator.GetNearNeighborPositions(targetPosition, attackerPosition))
            {
                BattleUnit? unit = GetPositionUnit(targetUnit.Side, position, context);

                if (unit is not null && context.State.GetUnitPosition(unit.Id).Line == targetPosition.Line)
                {
                    return [targetUnit, unit];
                }
            }

            return [targetUnit];
        }

        private static IReadOnlyList<BattleUnit> GetNearLineUnits(BattleUnit targetUnit, Context context)
        {
            GridPosition attackerPosition = context.State.GetUnitPosition(context.Attacker.Id);
            GridPosition targetPosition = context.State.GetUnitPosition(targetUnit.Id);
            List<BattleUnit> units = [targetUnit];

            foreach (GridPosition position in AttackAreaCalculator.GetNearLinePositions(targetPosition, attackerPosition))
            {
                BattleUnit? unit = GetPositionUnit(targetUnit.Side, position, context);

                if (unit is not null && !units.Contains(unit))
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        private static IReadOnlyList<BattleUnit> GetNearPierceUnits(BattleUnit targetUnit, Context context)
        {
            GridPosition attackerPosition = context.State.GetUnitPosition(context.Attacker.Id);
            GridPosition targetPosition = context.State.GetUnitPosition(targetUnit.Id);
            bool isNear = Math.Abs(targetPosition.Flank - attackerPosition.Flank) <= 1 || GetLineUnits(targetUnit.Side, GridPosition.FrontLine, context).Count == 1;

            if (isNear && ReachCalculator.IsInNearestLine(context.State, context.Attacker))
            {
                return [targetUnit, .. GetFlankUnits(targetUnit.Side, targetPosition.Flank, context).Where(unit => unit.Id != targetUnit.Id)];
            }
            else
            {
                return [targetUnit];
            }
        }

        private static ImmutableArray<BattleUnitId> RollPierceUnitIds(
            BattleUnit targetUnit,
            UnitAttackArea.Pierce pierce,
            IReadOnlyList<BattleUnitId> hitIds,
            Context context,
            IRandomProvider random)
        {
            ImmutableArray<BattleUnitId> areaIds = RollAreaUnitIds(pierce.Area, targetUnit, hitIds, context, random);
            List<BattleUnitId> piercedIds = [.. hitIds, .. areaIds];
            List<BattleUnitId> result = [.. areaIds];

            foreach (BattleUnitId piercedId in piercedIds)
            {
                GridPosition position = context.State.GetUnitPosition(piercedId);

                foreach (BattleUnit unit in GetFlankUnits(targetUnit.Side, position.Flank, context))
                {
                    if (!piercedIds.Contains(unit.Id) &&
                        !result.Contains(unit.Id) &&
                        random.Next(PercentMax) < pierce.ChancePercent)
                    {
                        result.Add(unit.Id);
                    }
                }
            }

            return [.. result];
        }

        private static IReadOnlyList<BattleUnit> GetRandomPickUnits(BattleUnit targetUnit, UnitAttackArea.RandomPick pick, Context context)
        {
            if (CanPick(targetUnit, pick, context))
            {
                return [targetUnit];
            }
            else
            {
                IReadOnlyList<BattleUnit> pool = GetRandomPickPool(targetUnit, pick, [], context);

                return [.. pool.OrderBy(GetDistance).Take(1)];
            }

            int GetDistance(BattleUnit unit)
            {
                GridPosition targetPosition = context.State.GetUnitPosition(targetUnit.Id);
                GridPosition position = context.State.GetUnitPosition(unit.Id);

                return Math.Abs(position.Line - targetPosition.Line) + (Math.Abs(position.Flank - targetPosition.Flank) / 2);
            }
        }

        private static ImmutableArray<BattleUnitId> RollRandomPickUnitIds(
            BattleUnit targetUnit,
            UnitAttackArea.RandomPick pick,
            IReadOnlyList<BattleUnitId> hitIds,
            Context context,
            IRandomProvider random)
        {
            List<BattleUnitId> result = [];
            BattleUnit fromUnit = targetUnit;
            int count = GetRandomPickCount(pick, context);
            bool hasPool = true;

            for (int index = 0; index < count && hasPool; index++)
            {
                IReadOnlyList<BattleUnit> pool = GetRandomPickPool(fromUnit, pick, [.. hitIds, .. result], context);

                if (pool.Count > 0)
                {
                    BattleUnit unit = pool[random.Next(pool.Count)];

                    result.Add(unit.Id);

                    if (pick.IsChained)
                    {
                        fromUnit = unit;
                    }
                }
                else
                {
                    hasPool = false;
                }
            }

            return [.. result];
        }

        private static int GetRandomPickCount(UnitAttackArea.RandomPick pick, Context context)
        {
            if (pick.LevelsPerCount is null)
            {
                return pick.Count;
            }
            else
            {
                UnitDefinition definition = context.Engine.Definitions.GetUnit(context.Attacker.DefinitionId);
                int levelDifference = context.Attacker.Level - definition.Level;

                return pick.Count * (levelDifference / pick.LevelsPerCount.Value);
            }
        }

        private static IReadOnlyList<BattleUnit> GetRandomPickPool(
            BattleUnit fromUnit,
            UnitAttackArea.RandomPick pick,
            IReadOnlyList<BattleUnitId> hitIds,
            Context context)
        {
            GridPosition fromPosition = context.State.GetUnitPosition(fromUnit.Id);
            bool isLarge = IsLarge(fromUnit, context);

            foreach (IReadOnlyList<GridPosition> positions in GetRandomPickPositions(fromPosition, isLarge, pick.Type))
            {
                List<BattleUnit> pool = [];

                foreach (GridPosition position in positions)
                {
                    BattleUnit? unit = GetPositionUnit(fromUnit.Side, position, context);

                    if (unit is not null &&
                        !hitIds.Contains(unit.Id) &&
                        !pool.Contains(unit) &&
                        CanPick(unit, pick, context))
                    {
                        pool.AddRange(Enumerable.Repeat(unit, GetRandomPickWeight(unit, pick, context)));
                    }
                }

                if (pool.Count > 0)
                {
                    return pool;
                }
            }

            return [];
        }

        private static IReadOnlyList<IReadOnlyList<GridPosition>> GetRandomPickPositions(
            GridPosition fromPosition,
            bool isLarge,
            UnitAttackPickType type)
        {
            List<GridPosition> positions = [];

            for (int flank = 0; flank < GridPosition.FlankCount; flank++)
            {
                for (int line = 0; line < GridPosition.LineCount; line++)
                {
                    positions.Add(new GridPosition(line, flank));
                }
            }

            return type switch
            {
                UnitAttackPickType.LineNeighbor =>
                    [[.. positions.Where(position => IsWithinOneFlank(position) && position.Line == fromPosition.Line)]],
                UnitAttackPickType.LineNeighborBothLines when isLarge =>
                    [[.. positions.Where(position => IsWithinOneFlank(position) && position.Line == fromPosition.Line)], [.. positions.Where(IsWithinOneFlank)]],
                UnitAttackPickType.LineNeighborBothLines =>
                    [[.. positions.Where(position => IsWithinOneFlank(position) && position.Line == fromPosition.Line)]],
                UnitAttackPickType.Neighbor =>
                    [[.. positions.Where(IsWithinOneFlank)]],
                UnitAttackPickType.Any =>
                    [positions],
                UnitAttackPickType.AnyExceptAttacker =>
                    [positions],
                UnitAttackPickType.BackLineFirst =>
                    [[.. positions.Where(position => position.IsBackLine)], [.. positions.Where(position => position.IsFrontLine)]]
            };

            bool IsWithinOneFlank(GridPosition position)
            {
                return Math.Abs(position.Flank - fromPosition.Flank) <= 1;
            }
        }

        private static bool CanPick(BattleUnit unit, UnitAttackArea.RandomPick pick, Context context)
        {
            return pick.Type != UnitAttackPickType.AnyExceptAttacker || unit.Id != context.Attacker.Id;
        }

        private static int GetRandomPickWeight(BattleUnit unit, UnitAttackArea.RandomPick pick, Context context)
        {
            if (IsLarge(unit, context))
            {
                return pick.LargeUnitWeight;
            }
            else
            {
                return 1;
            }
        }

        private static IReadOnlyList<BattleUnit> GetSlowerUnits(BattleUnit targetUnit, UnitAttackArea.SlowerUnits slowerUnits, Context context)
        {
            List<BattleUnit> units = [targetUnit];

            foreach (BattleUnit unit in EnumerateSideUnits(context, targetUnit.Side))
            {
                if (unit.Id != targetUnit.Id && GetSlowerUnitChancePercent(unit, slowerUnits, context) >= PercentMax)
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        private static ImmutableArray<BattleUnitId> RollSlowerUnitIds(
            BattleUnit targetUnit,
            UnitAttackArea.SlowerUnits slowerUnits,
            IReadOnlyList<BattleUnitId> hitIds,
            Context context,
            IRandomProvider random)
        {
            List<BattleUnitId> result = [];

            foreach (BattleUnit unit in EnumerateSideUnits(context, targetUnit.Side))
            {
                if (!hitIds.Contains(unit.Id) && random.Next(PercentMax) < GetSlowerUnitChancePercent(unit, slowerUnits, context))
                {
                    result.Add(unit.Id);
                }
            }

            return [.. result];
        }

        private static int GetSlowerUnitChancePercent(BattleUnit unit, UnitAttackArea.SlowerUnits slowerUnits, Context context)
        {
            UnitDefinition attackerDefinition = context.Engine.Definitions.GetUnit(context.Attacker.DefinitionId);
            UnitStats attackerStats = context.Engine.UnitStats.GetBattleUnitStats(context.State, context.Attacker.Id);
            UnitStats unitStats = context.Engine.UnitStats.GetBattleUnitStats(context.State, unit.Id);
            int levelDifference = context.Attacker.Level - attackerDefinition.Level;
            int levelChancePercent = Math.Min(slowerUnits.MaxLevelChancePercent, slowerUnits.ChancePercentPerLevel * levelDifference);

            return attackerStats.Initiative - unitStats.Initiative + levelChancePercent;
        }

        private static IReadOnlyList<BattleUnit> GetWhenWoundedUnits(BattleUnit targetUnit, UnitAttackArea.WhenWounded whenWounded, Context context)
        {
            if (IsWounded(whenWounded, context))
            {
                return GetAreaUnits(whenWounded.Area, targetUnit, context);
            }
            else
            {
                return [targetUnit];
            }
        }

        private static ImmutableArray<BattleUnitId> RollWhenWoundedUnitIds(
            BattleUnit targetUnit,
            UnitAttackArea.WhenWounded whenWounded,
            IReadOnlyList<BattleUnitId> hitIds,
            Context context,
            IRandomProvider random)
        {
            if (IsWounded(whenWounded, context))
            {
                return RollAreaUnitIds(whenWounded.Area, targetUnit, hitIds, context, random);
            }
            else
            {
                return [];
            }
        }

        private static bool IsWounded(UnitAttackArea.WhenWounded whenWounded, Context context)
        {
            UnitStats stats = context.Engine.UnitStats.GetBattleUnitStats(context.State, context.Attacker.Id);

            return context.Attacker.Hitpoints * PercentMax < whenWounded.HitpointsPercent * stats.MaxHitpoints;
        }

        private static IReadOnlyList<BattleUnit> GetStatusUnits(BattleUnit targetUnit, UnitAttackArea.StatusUnits statusUnits, Context context)
        {
            List<BattleUnit> units = [.. GetAreaUnits(statusUnits.Area, targetUnit, context)];

            if (statusUnits.ChancePercent >= PercentMax)
            {
                foreach (BattleUnit unit in EnumerateSideUnits(context, targetUnit.Side))
                {
                    if (!units.Contains(unit) && HasStatus(unit, statusUnits.Type))
                    {
                        units.Add(unit);
                    }
                }
            }

            return units;
        }

        private static ImmutableArray<BattleUnitId> RollStatusUnitIds(
            BattleUnit targetUnit,
            UnitAttackArea.StatusUnits statusUnits,
            IReadOnlyList<BattleUnitId> hitIds,
            Context context,
            IRandomProvider random)
        {
            List<BattleUnitId> result = [.. RollAreaUnitIds(statusUnits.Area, targetUnit, hitIds, context, random)];

            foreach (BattleUnit unit in EnumerateSideUnits(context, targetUnit.Side))
            {
                if (!hitIds.Contains(unit.Id) &&
                    !result.Contains(unit.Id) &&
                    HasStatus(unit, statusUnits.Type) &&
                    random.Next(PercentMax) < statusUnits.ChancePercent)
                {
                    result.Add(unit.Id);
                }
            }

            return [.. result];
        }

        private static bool HasStatus(BattleUnit unit, UnitAttackType type)
        {
            return type switch
            {
                UnitAttackType.Damage => false,
                UnitAttackType.DrainLife => false,
                UnitAttackType.Paralyze => unit.HasStatusEffect<BattleParalyzeStatusEffect>(),
                UnitAttackType.Heal => false,
                UnitAttackType.Fear => unit.HasStatusEffect<BattleRetreatStatusEffect>(),
                UnitAttackType.IncreaseDamage => unit.HasStatusEffect<BattleIncreaseDamageStatusEffect>(),
                UnitAttackType.Petrify => unit.HasStatusEffect<BattlePetrifyStatusEffect>(),
                UnitAttackType.ReduceDamage => unit.HasStatusEffect<BattleReduceDamageStatusEffect>(),
                UnitAttackType.ReduceInitiative => unit.HasStatusEffect<BattleReduceInitiativeStatusEffect>(),
                UnitAttackType.Poison => unit.HasStatusEffect<BattlePoisonStatusEffect>(),
                UnitAttackType.Frostbite => unit.HasStatusEffect<BattleFrostbiteStatusEffect>(),
                UnitAttackType.Revive => false,
                UnitAttackType.DrainLifeOverflow => false,
                UnitAttackType.Cure => false,
                UnitAttackType.Summon => false,
                UnitAttackType.ReduceLevel => false,
                UnitAttackType.GiveAdditionalAttack => false,
                UnitAttackType.Doppelganger => false,
                UnitAttackType.TransformSelf => false,
                UnitAttackType.TransformEnemy => false,
                UnitAttackType.Blister => unit.HasStatusEffect<BattleBlisterStatusEffect>(),
                UnitAttackType.GiveProtection => false,
                UnitAttackType.ReduceArmor => unit.HasStatusEffect<BattleShatterArmorStatusEffect>()
            };
        }

        private static ImmutableArray<BattleUnitId> RollChancePickUnitIds(
            BattleUnit targetUnit,
            UnitAttackArea.ChancePick chancePick,
            IReadOnlyList<BattleUnitId> hitIds,
            Context context,
            IRandomProvider random)
        {
            ImmutableArray<BattleUnitId> areaIds = RollAreaUnitIds(chancePick.Area, targetUnit, hitIds, context, random);
            UnitStats stats = context.Engine.UnitStats.GetBattleUnitStats(context.State, context.Attacker.Id);
            int lostHitpoints = Math.Max(0, stats.MaxHitpoints - context.Attacker.Hitpoints);
            int chancePercent = chancePick.ChancePercent + (chancePick.WoundChancePercent * lostHitpoints * PercentMax / stats.MaxHitpoints);
            int count = chancePercent / PercentMax;
            int remainingPercent = chancePercent % PercentMax;

            if (remainingPercent > 0 && random.Next(PercentMax) < remainingPercent)
            {
                count++;
            }

            List<BattleUnitId> result = [.. areaIds];
            bool hasPool = true;

            for (int index = 0; index < count && hasPool; index++)
            {
                IReadOnlyList<BattleUnit> pool = GetChancePickPool(targetUnit.Side, [.. hitIds, .. result], context);

                if (pool.Count > 0)
                {
                    BattleUnit unit = pool[random.Next(pool.Count)];

                    result.Add(unit.Id);
                }
                else
                {
                    hasPool = false;
                }
            }

            return [.. result];
        }

        private static IReadOnlyList<BattleUnit> GetChancePickPool(BattleSide side, IReadOnlyList<BattleUnitId> hitIds, Context context)
        {
            List<BattleUnit> pool = [];

            for (int flank = 0; flank < GridPosition.FlankCount; flank++)
            {
                for (int line = 0; line < GridPosition.LineCount; line++)
                {
                    BattleUnit? unit = GetPositionUnit(side, new GridPosition(line, flank), context);

                    if (unit is not null && !hitIds.Contains(unit.Id))
                    {
                        pool.Add(unit);
                    }
                }
            }

            return pool;
        }

        private static IReadOnlyList<BattleUnit> GetLineUnits(BattleSide side, int line, Context context)
        {
            List<BattleUnit> units = [];

            for (int flank = 0; flank < GridPosition.FlankCount; flank++)
            {
                BattleUnit? unit = GetPositionUnit(side, new GridPosition(line, flank), context);

                if (unit is not null && !units.Contains(unit))
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        private static IReadOnlyList<BattleUnit> GetFlankUnits(BattleSide side, int flank, Context context)
        {
            List<BattleUnit> units = [];

            for (int line = 0; line < GridPosition.LineCount; line++)
            {
                BattleUnit? unit = GetPositionUnit(side, new GridPosition(line, flank), context);

                if (unit is not null && !units.Contains(unit))
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        private static BattleUnit? GetPositionUnit(BattleSide side, GridPosition position, Context context)
        {
            if (!UnitGrid<BattleUnit>.IsValidPosition(position))
            {
                return null;
            }

            UnitGrid<BattleUnit> grid = context.State.GetGrid(side);
            BattleUnit? unit = grid[position];

            if (unit is not null && CanTarget(unit, context.Attack))
            {
                return unit;
            }
            else
            {
                return null;
            }
        }

        private static bool IsLarge(BattleUnit unit, Context context)
        {
            UnitGrid<BattleUnit> grid = context.State.GetGrid(unit.Side);
            GridPosition position = context.State.GetUnitPosition(unit.Id);

            return grid.IsLargeAt(position);
        }

        private static bool IsReachable(Context context, BattleUnit unit)
        {
            UnitAttackTypeInfo attackTypeInfo = context.Attack.Type.GetInfo();

            if (attackTypeInfo.TargetType == UnitAttackTargetType.Enemy)
            {
                return ReachCalculator.IsTargetReachable(context.State, context.Engine, context.Attacker, unit, context.AttackStats.Reach);
            }
            else
            {
                return true;
            }
        }

        private static bool IsTargetSide(Context context, BattleSide side)
        {
            UnitAttackTypeInfo attackTypeInfo = context.Attack.Type.GetInfo();

            return attackTypeInfo.TargetType switch
            {
                UnitAttackTargetType.Enemy => side != context.Attacker.Side,
                UnitAttackTargetType.Ally => side == context.Attacker.Side,
                UnitAttackTargetType.Any => true,
                UnitAttackTargetType.Tile => side == context.Attacker.Side
            };
        }

        private static IEnumerable<BattleUnit> EnumerateSideUnits(Context context, BattleSide side)
        {
            foreach ((BattleUnit unit, _) in context.State.GetGrid(side).GetUnits())
            {
                if (CanTarget(unit, context.Attack))
                {
                    yield return unit;
                }
            }
        }

        private static bool CanTarget(BattleUnit unit, UnitAttackDefinition attack)
        {
            UnitAttackTypeInfo attackTypeInfo = attack.Type.GetInfo();

            if (attackTypeInfo.TargetsDead)
            {
                return unit is { IsAlive: false, IsRevived: false };
            }
            else
            {
                return unit.IsActive();
            }
        }
    }
}
