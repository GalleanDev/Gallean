using System.Diagnostics;
using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed class BattleRenderOperation(
    Rect bounds,
    Matrix transform,
    BattleRenderState state,
    BattleRenderContent content,
    BattleAnimationState? animation,
    BattleWorldTransitionState? transition,
    BattleSideSwitchState? sideSwitch,
    IAssetProvider assets,
    BattleRenderer renderer,
    TimeSpan loopTime,
    TimeSpan sequenceTime,
    TimeSpan transitionTime,
    TimeSpan sideSwitchTime,
    float renderResolution,
    bool lightOverlay,
    bool hitboxOverlay,
    DiagnosticsRecorder diagnostics) : ICustomDrawOperation
{
    private readonly SKMatrix skiaTransform = transform.ToSKMatrix();

    public Rect Bounds => bounds;

    public bool HitTest(Point point)
    {
        return bounds.Contains(point);
    }

    public bool Equals(ICustomDrawOperation? other)
    {
        return ReferenceEquals(this, other);
    }

    public void Dispose()
    {
    }

    public void Render(ImmediateDrawingContext context)
    {
        using ISkiaSharpApiLease lease = context.GetSkiaApiLease();

        SKCanvas canvas = lease.SkCanvas;

        SKRect sceneBounds = canvas.TotalMatrix.MapRect(bounds.ToSKRect());
        canvas.Save();
        canvas.Concat(in skiaTransform);

        bool measure = diagnostics.IsEnabled;
        long renderStartTimestamp = measure ? Stopwatch.GetTimestamp() : 0;

        MacSpatial? fx = transition is null && sideSwitch is null ? MacSpatial.Begin(lease, renderResolution, sceneBounds) : null;
        renderer.Render(fx?.Canvas ?? canvas, content, state, animation, transition, sideSwitch, assets, loopTime, sequenceTime, transitionTime, sideSwitchTime, fx is null ? renderResolution : 1f, lightOverlay, hitboxOverlay);
        fx?.Present(canvas);

        canvas.Restore();

        if (measure)
        {
            diagnostics.AddDraw(Stopwatch.GetElapsedTime(renderStartTimestamp));
        }
    }
}
