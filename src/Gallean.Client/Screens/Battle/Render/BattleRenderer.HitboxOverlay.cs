using Avalonia.Skia;
using SkiaSharp;
using static Gallean.Client.BattleRenderState;

namespace Gallean.Client;

internal sealed partial class BattleRenderer
{
    private static void DrawHitboxOverlay(SKCanvas canvas, BattleRenderState state)
    {
        using SKPaint fillPaint = SkiaHelpers.MakeFillPaint(Theme.DevTools.HitboxFillColor);
        using SKPaint strokePaint = SkiaHelpers.MakeStrokePaint(Theme.DevTools.HitboxStrokeColor, 1);

        foreach (HitTarget target in state.HitTargets)
        {
            SKRect bodyBounds = target.BodyBounds.ToSKRect();
            SKRect markerBounds = target.MarkerBounds.ToSKRect();

            canvas.DrawRect(bodyBounds, fillPaint);
            canvas.DrawRect(bodyBounds, strokePaint);
            canvas.DrawOval(markerBounds, fillPaint);
            canvas.DrawOval(markerBounds, strokePaint);
        }
    }
}
