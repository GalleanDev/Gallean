using System.Collections.Immutable;

namespace Gallean.Engine;

internal static partial class ReachCalculator
{
    public static bool IsTargetReachable(
        BattleState state,
        IEngineContext context,
        BattleUnit attacker,
        BattleUnit target,
        UnitAttackReach reach)
    {
        bool inRange = reach.Range switch
        {
            UnitAttackRange.Any => true,
            UnitAttackRange.Adjacent => IsTargetAdjacent(state, attacker, target),
            UnitAttackRange.Uncovered => IsUncovered(state, target),
            UnitAttackRange.AdjacentUncovered => IsTargetAdjacentUncovered(state, attacker, target),
            UnitAttackRange.AdjacentFromAnyLine => IsInNearestLine(state, target) && IsTargetOnNearestFlank(state, attacker, target, DepthType.NearestLine),
            UnitAttackRange.NearFlank => IsTargetOnNearestFlank(state, attacker, target, DepthType.Any),
            UnitAttackRange.AnyFromFrontLine => IsInNearestLine(state, attacker),
            UnitAttackRange.NearestLineOrAny => IsInNearestLine(state, attacker) || IsInNearestLine(state, target),
            UnitAttackRange.AdjacentAndUncovered => IsTargetAdjacent(state, attacker, target) || IsTargetAdjacentUncovered(state, attacker, target),
            UnitAttackRange.AdjacentPastSlowerLine => IsTargetAdjacent(state, attacker, target) || IsTargetPastSlowerLine(state, context, attacker, target),
            UnitAttackRange.AdjacentAndBehind => IsTargetAdjacent(state, attacker, target) || IsTargetBehindAdjacent(state, attacker, target),
            UnitAttackRange.None => false
        };

        return inRange && !IsIntimidated(state, context, attacker);
    }

    private static bool IsIntimidated(BattleState state, IEngineContext context, BattleUnit attacker)
    {
        GridPosition position = state.GetUnitPosition(attacker.Id);
        GridPosition oppositePosition = GridPosition.AtFrontLine(position.Flank);
        UnitGrid<BattleUnit> oppositeGrid = state.GetGrid(attacker.Side.GetOpposite());
        BattleUnit? opposite = oppositeGrid[oppositePosition];

        if (opposite is not null &&
            opposite.IsActive() &&
            oppositeGrid.IsLargeAt(oppositePosition) &&
            CanBeIntimidated(attacker, context))
        {
            UnitGrid<BattleUnit> grid = state.GetGrid(attacker.Side);

            return !grid.IsLargeAt(position) || !CanBeIntimidated(opposite, context);
        }
        else
        {
            return false;
        }
    }

    private static bool CanBeIntimidated(BattleUnit unit, IEngineContext context)
    {
        UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);

        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(
            unit.Modifiers,
            definition,
            unit.Level,
            unit.Hitpoints,
            context.Definitions,
            context.Globals);

        return effects.Any(modifierEffects => modifierEffects.CanBeIntimidated);
    }

    public static bool IsInNearestLine(BattleState state, BattleUnit unit)
    {
        GridPosition position = state.GetUnitPosition(unit.Id);

        if (position.IsBackLine)
        {
            UnitGrid<BattleUnit> grid = state.GetGrid(unit.Side);

            return IsGridFrontLineEmpty(grid);
        }
        else
        {
            return true;
        }
    }

    private static bool IsTargetAdjacent(BattleState state, BattleUnit attacker, BattleUnit target)
    {
        return IsInNearestLine(state, attacker) &&
               IsInNearestLine(state, target) &&
               IsTargetOnNearestFlank(state, attacker, target, DepthType.NearestLine);
    }

    private static bool IsTargetAdjacentUncovered(BattleState state, BattleUnit attacker, BattleUnit target)
    {
        return IsInNearestLine(state, attacker) &&
               IsUncovered(state, target) &&
               IsTargetOnNearestFlank(state, attacker, target, DepthType.Uncovered);
    }

    private static bool IsTargetPastSlowerLine(BattleState state, IEngineContext context, BattleUnit attacker, BattleUnit target)
    {
        return IsInNearestLine(state, attacker) &&
               IsAttackerFasterThanFrontLine(state, context, attacker, target.Side) &&
               IsTargetOnNearestFlank(state, attacker, target, DepthType.Any);
    }

    private static bool IsTargetBehindAdjacent(BattleState state, BattleUnit attacker, BattleUnit target)
    {
        GridPosition position = state.GetUnitPosition(target.Id);

        if (position.IsBackLine)
        {
            UnitGrid<BattleUnit> grid = state.GetGrid(target.Side);
            BattleUnit? front = grid[GridPosition.AtFrontLine(position.Flank)];

            return front is not null && front.IsActive() && IsTargetAdjacent(state, attacker, front);
        }
        else
        {
            return false;
        }
    }

    private static bool IsAttackerFasterThanFrontLine(BattleState state, IEngineContext context, BattleUnit attacker, BattleSide side)
    {
        UnitGrid<BattleUnit> grid = state.GetGrid(side);
        UnitStats attackerStats = context.UnitStats.GetBattleUnitStats(state, attacker.Id);

        for (int flank = 0; flank < GridPosition.FlankCount; flank++)
        {
            BattleUnit? unit = grid[GridPosition.AtFrontLine(flank)];

            if (unit is not null && unit.IsActive())
            {
                UnitStats unitStats = context.UnitStats.GetBattleUnitStats(state, unit.Id);

                if (attackerStats.Initiative <= unitStats.Initiative)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool IsTargetOnNearestFlank(BattleState state, BattleUnit attacker, BattleUnit target, DepthType depth)
    {
        GridPosition attackerPosition = state.GetUnitPosition(attacker.Id);
        GridPosition targetPosition = state.GetUnitPosition(target.Id);

        return IsWithinOneFlank(attackerPosition, targetPosition) || !HasUnitWithinOneFlank(state, attackerPosition, target.Side, depth);
    }

    private static bool HasUnitWithinOneFlank(BattleState state, GridPosition attackerPosition, BattleSide side, DepthType depth)
    {
        UnitGrid<BattleUnit> grid = state.GetGrid(side);

        foreach ((BattleUnit unit, GridPosition position) in grid.GetUnits())
        {
            if (unit.IsActive() && IsWithinOneFlank(attackerPosition, position) && IsWithinDepth(state, unit, depth))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWithinOneFlank(GridPosition attackerPosition, GridPosition position)
    {
        return Math.Abs(attackerPosition.Flank - position.Flank) <= 1;
    }

    private static bool IsWithinDepth(BattleState state, BattleUnit unit, DepthType depth)
    {
        return depth switch
        {
            DepthType.Any => true,
            DepthType.Uncovered => IsUncovered(state, unit),
            DepthType.NearestLine => IsInNearestLine(state, unit)
        };
    }

    private static bool IsUncovered(BattleState state, BattleUnit unit)
    {
        GridPosition position = state.GetUnitPosition(unit.Id);

        if (position.IsBackLine)
        {
            UnitGrid<BattleUnit> grid = state.GetGrid(unit.Side);
            BattleUnit? cover = grid[GridPosition.AtFrontLine(position.Flank)];

            return cover is null || !cover.IsActive();
        }
        else
        {
            return true;
        }
    }

    private static bool IsGridFrontLineEmpty(UnitGrid<BattleUnit> grid)
    {
        for (int flank = 0; flank < GridPosition.FlankCount; flank++)
        {
            GridPosition position = GridPosition.AtFrontLine(flank);
            BattleUnit? unit = grid[position];

            if (unit is not null && unit.IsActive())
            {
                return false;
            }
        }

        return true;
    }
}
