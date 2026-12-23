namespace Gallean.Engine;

internal static class AttackAreaCalculator
{
    public static IReadOnlyList<GridPosition> GetBlockPositions(UnitAttackArea.Block block, GridPosition targetPosition, GridPosition attackerPosition)
    {
        int[] flanks = [targetPosition.Flank, GetBlockFlank(block, targetPosition, attackerPosition)];
        List<GridPosition> positions = [];

        foreach (int flank in flanks)
        {
            for (int line = 0; line < GridPosition.LineCount; line++)
            {
                positions.Add(new GridPosition(line, flank));
            }
        }

        return positions;
    }

    public static IReadOnlyList<GridPosition> GetNearNeighborPositions(GridPosition targetPosition, GridPosition attackerPosition)
    {
        int[] flankOffsets = [-1, 1];
        List<GridPosition> positions = [];

        foreach (int flankOffset in flankOffsets)
        {
            GridPosition position = new(targetPosition.Line, targetPosition.Flank + flankOffset);

            if (UnitGrid<BattleUnit>.IsValidPosition(position) && Math.Abs(position.Flank - attackerPosition.Flank) <= 1)
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    public static IReadOnlyList<GridPosition> GetNearLinePositions(GridPosition targetPosition, GridPosition attackerPosition)
    {
        int[] offsets = [-1, 0, 1];

        List<GridPosition> positions = [];

        foreach (int offset in offsets)
        {
            GridPosition position = new(targetPosition.Line, attackerPosition.Flank + offset);

            if (UnitGrid<BattleUnit>.IsValidPosition(position))
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    public static IReadOnlyList<IReadOnlyList<GridPosition>> GetRandomPickPositions(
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

    public static int GetRandomPickCount(UnitAttackArea.RandomPick pick, int levelDifference)
    {
        if (pick.LevelsPerCount is null)
        {
            return pick.Count;
        }
        else
        {
            return pick.Count * (levelDifference / pick.LevelsPerCount.Value);
        }
    }

    private static int GetBlockFlank(UnitAttackArea.Block block, GridPosition targetPosition, GridPosition attackerPosition)
    {
        int centerFlank = GridPosition.FrontCenter.Flank;

        if (targetPosition.Flank != centerFlank)
        {
            return centerFlank;
        }
        else if (block.FollowsAttacker && attackerPosition.Flank < centerFlank)
        {
            return centerFlank - 1;
        }
        else
        {
            return centerFlank + 1;
        }
    }
}
