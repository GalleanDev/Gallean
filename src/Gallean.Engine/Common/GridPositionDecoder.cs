using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class GridPositionDecoder
{
    private static readonly ImmutableArray<GridPosition> positions =
    [
        GridPosition.FrontTop,
        GridPosition.BackTop,
        GridPosition.FrontCenter,
        GridPosition.BackCenter,
        GridPosition.FrontBottom,
        GridPosition.BackBottom
    ];

    public static GridPosition Decode(int position)
    {
        return positions[position];
    }
}
