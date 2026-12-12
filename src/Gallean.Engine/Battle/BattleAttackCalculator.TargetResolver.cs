namespace Gallean.Engine;

internal static partial class BattleAttackCalculator
{
    private static class TargetResolver
    {
        public sealed record Context(BattleState State, BattleUnit Attacker, UnitAttackDefinition Attack);

        public static TargetInfo Resolve(BattleAttackTarget target, Context context)
        {
            return target switch
            {
                BattleAttackUnitTarget unitTarget => ResolveUnit(unitTarget, context),
                BattleAttackTileTarget tileTarget => ResolveTile(tileTarget, context)
            };
        }

        private static TargetInfo ResolveUnit(BattleAttackUnitTarget target, Context context)
        {
            BattleUnit targetUnit = context.State.GetUnit(target.UnitId);

            if (!IsTargetSide(context, targetUnit.Side))
            {
                return new TargetInfo([], BattleCommandError.TargetIncorrect);
            }

            return context.Attack.Reach.Area switch
            {
                UnitAttackArea.All => ResolveAllUnits(target, targetUnit, context),
                UnitAttackArea.Pattern pattern => ResolvePatternUnits(target, targetUnit, pattern, context)
            };
        }

        private static TargetInfo ResolveAllUnits(BattleAttackUnitTarget target, BattleUnit targetUnit, Context context)
        {
            List<BattleAttackTarget> targets = [.. EnumerateSideTargets(context, targetUnit.Side)];

            if (!targets.Contains(target))
            {
                return new TargetInfo([], BattleCommandError.TargetIncorrect);
            }

            return new TargetInfo(targets, null);
        }

        private static TargetInfo ResolvePatternUnits(
            BattleAttackUnitTarget target,
            BattleUnit targetUnit,
            UnitAttackArea.Pattern pattern,
            Context context)
        {
            UnitAttackTypeInfo attackTypeInfo = context.Attack.Type.GetInfo();

            if (attackTypeInfo.TargetType == UnitAttackTargetType.Enemy)
            {
                if (!ReachCalculator.IsTargetReachable(context.State, context.Attacker, targetUnit, context.Attack))
                {
                    return new TargetInfo([], BattleCommandError.TargetNotReachable);
                }
            }

            List<BattleAttackTarget> targets = [target];

            foreach (BattleAttackTarget cellTarget in EnumeratePatternTargets(context, targetUnit, pattern))
            {
                if (!targets.Contains(cellTarget))
                {
                    targets.Add(cellTarget);
                }
            }

            return new TargetInfo(targets, null);
        }

        private static IEnumerable<BattleAttackTarget> EnumeratePatternTargets(Context context, BattleUnit targetUnit, UnitAttackArea.Pattern pattern)
        {
            UnitGrid<BattleUnit> grid = context.State.GetGrid(targetUnit.Side);
            GridPosition targetPosition = context.State.GetUnitPosition(targetUnit.Id);

            foreach (UnitAttackAreaCell cell in pattern.Cells)
            {
                GridPosition position = new(targetPosition.Line + cell.LineOffset, targetPosition.Flank + cell.FlankOffset);

                if (UnitGrid<BattleUnit>.IsValidPosition(position))
                {
                    BattleUnit? unit = grid[position];

                    if (unit is not null && CanTarget(unit, context.Attack))
                    {
                        yield return new BattleAttackUnitTarget(unit.Id);
                    }
                }
            }
        }

        private static TargetInfo ResolveTile(BattleAttackTileTarget target, Context context)
        {
            if (context.Attack.Reach.Area is not UnitAttackArea.All)
            {
                return new TargetInfo([], BattleCommandError.AttackRequiresUnitTarget);
            }

            if (!IsTargetSide(context, target.Side))
            {
                return new TargetInfo([], BattleCommandError.TargetIncorrect);
            }

            List<BattleAttackTarget> targets = [.. EnumerateSideTargets(context, target.Side)];

            if (targets.Count <= 0)
            {
                return new TargetInfo([], BattleCommandError.TargetIncorrect);
            }

            return new TargetInfo(targets, null);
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

        private static IEnumerable<BattleAttackTarget> EnumerateSideTargets(Context context, BattleSide side)
        {
            foreach ((BattleUnit unit, _) in context.State.GetGrid(side).GetUnits())
            {
                if (CanTarget(unit, context.Attack))
                {
                    yield return new BattleAttackUnitTarget(unit.Id);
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
