using Avalonia;

namespace Gallean.Client;

internal static class WorldHitTester
{
    public static WorldPosition? HitTest(IReadOnlyList<WorldRenderContent.HitTarget> targets, Point world)
    {
        WorldPosition? nearestPosition = null;
        double nearestDistance = double.PositiveInfinity;

        foreach (WorldRenderContent.HitTarget target in targets)
        {
            if (Contains(target, world))
            {
                double distance = Point.Distance(target.Bounds.Center, world);

                if (distance <= nearestDistance)
                {
                    nearestPosition = target.Position;
                    nearestDistance = distance;
                }
            }
        }

        return nearestPosition;
    }

    private static bool Contains(WorldRenderContent.HitTarget target, Point world)
    {
        int column = (int)Math.Floor(world.X - target.Bounds.X);
        int row = (int)Math.Floor(world.Y - target.Bounds.Y);

        return column >= 0 &&
               row >= 0 &&
               column < target.Mask.Width &&
               row < target.Mask.Height &&
               target.Mask.Get(column, row);
    }
}
