using System.Buffers;
using Gallean.Common;

namespace Gallean.Engine;

internal static class PathMapCalculator
{
    public static WorldPathMap? Calculate(
        WorldMap map,
        WorldPosition start,
        ImmutableBitmap? fogOfWar,
        ImmutableBitmap blockedCells,
        ImmutableBitmap terminalCells,
        ImmutableBitmap? interceptingCells,
        bool avoidBattles,
        Func<WorldPosition, WorldPosition, int> stepCost)
    {
        if (blockedCells.Get(start.X, start.Y))
        {
            return null;
        }

        Span<WorldPosition> neighbors = stackalloc WorldPosition[8];

        int cellCount = map.Width * map.Height;
        int startIndex = GetIndex(map, start);

        int[] predecessors = new int[cellCount];
        Array.Fill(predecessors, -1);

        int[] distanceScore = new int[cellCount];
        Array.Fill(distanceScore, int.MaxValue);
        distanceScore[startIndex] = 0;

        int[] interceptionScore = ArrayPool<int>.Shared.Rent(cellCount);
        Array.Fill(interceptionScore, int.MaxValue, 0, cellCount);
        interceptionScore[startIndex] = 0;

        int[] diagonalScore = ArrayPool<int>.Shared.Rent(cellCount);
        Array.Fill(diagonalScore, int.MaxValue, 0, cellCount);
        diagonalScore[startIndex] = 0;

        bool[] closedSet = ArrayPool<bool>.Shared.Rent(cellCount);
        Array.Clear(closedSet, 0, cellCount);

        PriorityQueue<WorldPosition, long> openSet = new();
        openSet.Enqueue(start, GetPriority(0, startIndex));

        while (openSet.Count > 0)
        {
            WorldPosition current = openSet.Dequeue();
            int currentIndex = GetIndex(map, current);

            if (closedSet[currentIndex])
            {
                continue;
            }

            closedSet[currentIndex] = true;

            WorldPosition? interceptingCell = FindInterceptingCell(map, current, start, interceptingCells);
            int neighborCount;

            if (interceptingCell is null || !avoidBattles)
            {
                neighborCount = GetNeighbors(map, current, fogOfWar, blockedCells, neighbors);
            }
            else
            {
                neighborCount = AddNeighbor(map, interceptingCell.Value, fogOfWar, blockedCells, neighbors, 0);
            }

            for (int i = 0; i < neighborCount; i++)
            {
                WorldPosition neighbor = neighbors[i];
                int neighborIndex = GetIndex(map, neighbor);

                if (closedSet[neighborIndex])
                {
                    continue;
                }

                int moveCost = stepCost(current, neighbor);
                if (moveCost >= int.MaxValue)
                {
                    continue;
                }

                int tentativeDistance = distanceScore[currentIndex] + moveCost;
                int tentativeInterceptions = interceptionScore[currentIndex] + (interceptingCell is null ? 0 : 1);
                int tentativeDiagonals = diagonalScore[currentIndex] + (IsDiagonal(current, neighbor) ? 1 : 0);
                (int, int, int) tentativeScore = (tentativeDistance, tentativeInterceptions, tentativeDiagonals);
                (int, int, int) neighborScore = (distanceScore[neighborIndex], interceptionScore[neighborIndex], diagonalScore[neighborIndex]);

                if (tentativeScore.CompareTo(neighborScore) >= 0)
                {
                    continue;
                }

                predecessors[neighborIndex] = currentIndex;
                distanceScore[neighborIndex] = tentativeDistance;
                interceptionScore[neighborIndex] = tentativeInterceptions;
                diagonalScore[neighborIndex] = tentativeDiagonals;

                if (!terminalCells.Get(neighbor.X, neighbor.Y))
                {
                    openSet.Enqueue(neighbor, GetPriority(tentativeDistance, neighborIndex));
                }
            }
        }

        ArrayPool<int>.Shared.Return(interceptionScore);
        ArrayPool<int>.Shared.Return(diagonalScore);
        ArrayPool<bool>.Shared.Return(closedSet);

        return new WorldPathMap(map, start, distanceScore, predecessors);
    }

    private static WorldPosition? FindInterceptingCell(
        WorldMap map,
        WorldPosition position,
        WorldPosition start,
        ImmutableBitmap? interceptingCells)
    {
        if (interceptingCells is null || position == start)
        {
            return null;
        }

        foreach (WorldPosition adjacentPosition in position.GetAdjacentPositions())
        {
            if (map.IsValidPosition(adjacentPosition) && interceptingCells.Get(adjacentPosition.X, adjacentPosition.Y))
            {
                return adjacentPosition;
            }
        }

        return null;
    }

    private static int GetNeighbors(
        WorldMap map,
        WorldPosition position,
        ImmutableBitmap? fogOfWar,
        ImmutableBitmap blockedCells,
        Span<WorldPosition> neighbors)
    {
        int count = 0;

        count = AddNeighbor(map, position with { Y = position.Y - 1 }, fogOfWar, blockedCells, neighbors, count);
        count = AddNeighbor(map, position with { Y = position.Y + 1 }, fogOfWar, blockedCells, neighbors, count);
        count = AddNeighbor(map, position with { X = position.X - 1 }, fogOfWar, blockedCells, neighbors, count);
        count = AddNeighbor(map, position with { X = position.X + 1 }, fogOfWar, blockedCells, neighbors, count);
        count = AddNeighbor(map, new WorldPosition(position.X - 1, position.Y - 1), fogOfWar, blockedCells, neighbors, count);
        count = AddNeighbor(map, new WorldPosition(position.X + 1, position.Y - 1), fogOfWar, blockedCells, neighbors, count);
        count = AddNeighbor(map, new WorldPosition(position.X - 1, position.Y + 1), fogOfWar, blockedCells, neighbors, count);
        count = AddNeighbor(map, new WorldPosition(position.X + 1, position.Y + 1), fogOfWar, blockedCells, neighbors, count);

        return count;
    }

    private static int AddNeighbor(
        WorldMap map,
        WorldPosition candidate,
        ImmutableBitmap? fogOfWar,
        ImmutableBitmap blockedCells,
        Span<WorldPosition> neighbors,
        int count)
    {
        if (!map.IsValidPosition(candidate))
        {
            return count;
        }

        if (fogOfWar is not null && !fogOfWar.Get(candidate.X, candidate.Y))
        {
            return count;
        }

        if (blockedCells.Get(candidate.X, candidate.Y))
        {
            return count;
        }

        neighbors[count] = candidate;

        return count + 1;
    }

    private static long GetPriority(int cost, int index)
    {
        return cost * (1L << 32) + index;
    }

    private static bool IsDiagonal(WorldPosition from, WorldPosition to)
    {
        return from.X != to.X && from.Y != to.Y;
    }

    private static int GetIndex(WorldMap map, WorldPosition position)
    {
        return position.Y * map.Width + position.X;
    }
}
