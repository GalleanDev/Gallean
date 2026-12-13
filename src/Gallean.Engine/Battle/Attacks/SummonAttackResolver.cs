using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

internal sealed class SummonAttackResolver : IBattleAttackResolver, IStaticInstance<SummonAttackResolver>
{
    public IReadOnlyList<BattleAttackTarget> GetTargets(
        BattleState state,
        BattleUnitId attackerId,
        BattleAttackTarget target,
        UnitAttackStats attackStats)
    {
        BattleAttackTileTarget? tileTarget = ResolveTargetTile(state, target);

        if (tileTarget is null || tileTarget.Side != state.GetUnit(attackerId).Side)
        {
            return [];
        }

        List<BattleAttackTarget> targets = [];

        foreach (GridPosition position in GetTargetPositions(state, attackerId, tileTarget.Position, attackStats.Reach))
        {
            targets.Add(new BattleAttackTileTarget(tileTarget.Side, position));
        }

        return targets;
    }

    public BattleAttackResult Resolve(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleAttackTarget target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        if (attack.SummonUnitIds.IsEmpty)
        {
            throw new InvalidOperationException("A summon attack must define a summon unit.");
        }

        BattleAttackTileTarget? tileTarget = ResolveTargetTile(state, target);
        if (tileTarget is null)
        {
            return BattleAttackResult.Fail(BattleCommandError.SummonTargetInvalid);
        }

        BattleUnit attacker = state.GetUnit(attackerId);

        if (tileTarget.Side != attacker.Side)
        {
            return BattleAttackResult.Fail(BattleCommandError.SummonTargetInvalid);
        }

        if (!SummonCalculator.CanSummon(attack, state, attacker.Side, tileTarget.Position, context.Definitions))
        {
            return BattleAttackResult.Fail(BattleCommandError.SummonTargetOccupied);
        }

        IReadOnlyList<GridPosition> positions = GetTargetPositions(state, attackerId, tileTarget.Position, attackStats.Reach);
        IReadOnlyList<BattleSummonPlacement> placements = SummonCalculator.GetSummonPlacements(
            attack,
            state,
            attacker.Side,
            positions,
            context.Definitions,
            context.Random);

        UnitDefinition attackerDefinition = context.Definitions.GetUnit(attacker.DefinitionId);
        UnitAttacks attackerAttacks = context.UnitStats.GetBattleUnitAttacks(state, attackerId);
        BattleUnitLevelInheritance levelInheritance;

        if (IsOwnAttack(attackerAttacks, attack))
        {
            levelInheritance = context.Globals.SummonLevelInheritance;
        }
        else
        {
            levelInheritance = context.Globals.ItemSummonLevelInheritance;
        }

        ImmutableArray<UnitModifierEffects> attackerEffects = UnitModifierCalculator.GetEffects(
            attacker.Modifiers,
            attackerDefinition,
            attacker.Level,
            attacker.Hitpoints,
            context.Definitions,
            context.Globals);
        int levelBonus = attackerEffects.Sum(modifierEffects => modifierEffects.SummonLevelBonus);
        int experiencePercent = attackerEffects.Sum(modifierEffects => modifierEffects.SummonExperiencePercent);

        List<BattleEvent> events = [];
        int nextUnitId = state.GetNextUnitId().Value;

        foreach (BattleSummonPlacement placement in placements)
        {
            UnitDefinition summonDefinition = context.Definitions.GetUnit(placement.UnitDefinitionId);
            int inheritedLevel = BattleUnitLevelInheritanceCalculator.GetLevel(
                levelInheritance,
                state,
                context,
                summonDefinition,
                attackerId,
                attacker.Level,
                experiencePercent);
            int level = Math.Max(summonDefinition.Level, inheritedLevel + levelBonus);
            UnitStats summonStats = UnitStatsCalculator.GetBaseStats(summonDefinition, level, context.Definitions, context.Globals);

            events.Add(new BattleUnitSummonedEvent(
                new BattleUnitId(nextUnitId),
                placement.UnitDefinitionId,
                attacker.Side,
                placement.Position,
                summonStats.MaxHitpoints,
                level,
                attackerId));

            nextUnitId++;
        }

        return new BattleAttackResult(events, DidHit: false, Error: null);

        static bool IsOwnAttack(UnitAttacks attacks, UnitAttackDefinition attack)
        {
            return attacks.Attack.Id == attack.Id ||
                   attacks.Attack.AlternativeAttackId == attack.Id ||
                   attacks.SecondaryAttack?.Id == attack.Id;
        }
    }

    private static IReadOnlyList<GridPosition> GetTargetPositions(
        BattleState state,
        BattleUnitId attackerId,
        GridPosition targetPosition,
        UnitAttackReach reach)
    {
        BattleUnit attacker = state.GetUnit(attackerId);
        GridPosition attackerPosition = state.GetUnitPosition(attackerId);
        IReadOnlyList<GridPosition> summonPositions = SummonCalculator.GetSummonPositions(state, attacker.Side);

        return reach.Area switch
        {
            UnitAttackArea.All => summonPositions,
            UnitAttackArea.Pattern pattern => GetPatternPositions(targetPosition, pattern, summonPositions),
            UnitAttackArea.Block block => GetAreaPositions(targetPosition, AttackAreaCalculator.GetBlockPositions(block, targetPosition, attackerPosition), summonPositions),
            UnitAttackArea.NearNeighbor => GetNearNeighborPositions(targetPosition, attackerPosition, summonPositions),
            UnitAttackArea.NearLine => GetAreaPositions(targetPosition, AttackAreaCalculator.GetNearLinePositions(targetPosition, attackerPosition), summonPositions),
            UnitAttackArea.AllReachable => [targetPosition],
            UnitAttackArea.NearestLineOrAll => [targetPosition],
            UnitAttackArea.NearPierce => [targetPosition],
            UnitAttackArea.Pierce => [targetPosition],
            UnitAttackArea.RandomPick => [targetPosition],
            UnitAttackArea.SlowerUnits => [targetPosition],
            UnitAttackArea.WhenWounded => [targetPosition],
            UnitAttackArea.StatusUnits => [targetPosition],
            UnitAttackArea.ChancePick => [targetPosition]
        };
    }

    private static IReadOnlyList<GridPosition> GetPatternPositions(
        GridPosition targetPosition,
        UnitAttackArea.Pattern pattern,
        IReadOnlyList<GridPosition> summonPositions)
    {
        List<GridPosition> positions = [];

        foreach (UnitAttackAreaOffset offset in pattern.Offsets)
        {
            positions.Add(new GridPosition(targetPosition.Line + offset.Line, targetPosition.Flank + offset.Flank));
        }

        return GetAreaPositions(targetPosition, positions, summonPositions);
    }

    private static IReadOnlyList<GridPosition> GetNearNeighborPositions(
        GridPosition targetPosition,
        GridPosition attackerPosition,
        IReadOnlyList<GridPosition> summonPositions)
    {
        IReadOnlyList<GridPosition> neighborPositions = AttackAreaCalculator.GetNearNeighborPositions(targetPosition, attackerPosition);

        return GetAreaPositions(targetPosition, [.. neighborPositions.Where(summonPositions.Contains).Take(1)], summonPositions);
    }

    private static IReadOnlyList<GridPosition> GetAreaPositions(
        GridPosition targetPosition,
        IReadOnlyList<GridPosition> areaPositions,
        IReadOnlyList<GridPosition> summonPositions)
    {
        List<GridPosition> positions = [targetPosition];

        foreach (GridPosition position in areaPositions)
        {
            if (summonPositions.Contains(position) && !positions.Contains(position))
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    private static BattleAttackTileTarget? ResolveTargetTile(BattleState state, BattleAttackTarget target)
    {
        BattleAttackTileTarget? tileTarget = target.GetTileTarget();

        if (tileTarget is not null)
        {
            return tileTarget;
        }

        BattleUnitId? targetUnitId = target.GetUnitId();

        if (targetUnitId is null)
        {
            return null;
        }

        BattleUnit targetUnit = state.GetUnit(targetUnitId.Value);
        GridPosition position = state.GetUnitPosition(targetUnit.Id);

        return new BattleAttackTileTarget(targetUnit.Side, position);
    }
}
