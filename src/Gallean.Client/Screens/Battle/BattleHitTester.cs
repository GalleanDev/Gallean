using Avalonia;
using static Gallean.Client.BattleRenderState;

namespace Gallean.Client;

internal static class BattleHitTester
{
    public static BattleGridTile? HitTest(IReadOnlyList<HitTarget> targets, Point logical)
    {
        HitTarget? marker = null;
        HitTarget? body = null;
        double bodyArea = 0;

        foreach (HitTarget target in targets)
        {
            Vector offset = logical - target.MarkerBounds.Center;
            double x = offset.X / (target.MarkerBounds.Width / 2.0);
            double y = offset.Y / (target.MarkerBounds.Height / 2.0);

            if ((x * x) + (y * y) <= 1)
            {
                marker = target;
            }

            if (target.BodyBounds.Contains(logical))
            {
                double area = target.BodyBounds.Width * target.BodyBounds.Height;

                if (body is null || area <= bodyArea)
                {
                    body = target;
                    bodyArea = area;
                }
            }
        }

        HitTarget? hit = marker ?? body;

        return hit?.Tile;
    }
}
