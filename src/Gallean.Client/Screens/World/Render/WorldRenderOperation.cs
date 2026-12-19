using System.Diagnostics;
using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed class WorldRenderOperation(
    Rect bounds,
    Matrix transform,
    WorldRenderState state,
    WorldRenderContent content,
    WorldRenderer renderer,
    IAssetProvider assets,
    TimeSpan loopTime,
    TimeSpan animationTime,
    TimeSpan terrainExpansionTime,
    float renderResolution,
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

        MacSpatial? fx = state.Animation is not WorldRenderState.BattleTransition ? MacSpatial.Begin(lease, renderResolution, sceneBounds) : null;
        renderer.Render(fx?.Canvas ?? canvas, content, state, assets, loopTime, animationTime, terrainExpansionTime, fx is null ? renderResolution : 1f, hitboxOverlay);
        fx?.Present(canvas);

        canvas.Restore();

        if (measure)
        {
            diagnostics.AddDraw(Stopwatch.GetElapsedTime(renderStartTimestamp));
        }
    }
}
