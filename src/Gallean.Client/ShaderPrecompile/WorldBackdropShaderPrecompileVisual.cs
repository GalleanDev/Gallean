using Avalonia.Media;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed class WorldBackdropShaderPrecompileVisual : AbstractShaderPrecompileVisual
{
    protected override Action<ImmediateDrawingContext> BuildPrecompile()
    {
        return Precompile;
    }

    private static void Precompile(ImmediateDrawingContext context)
    {
        using ISkiaSharpApiLease lease = context.GetSkiaApiLease();

        SKCanvas canvas = lease.SkCanvas;
        WorldBackdropShaderProgram program = WorldRenderContentProvider.Backdrop.BuildProgram();
        SKRect area = SKRect.Create((float)Extent, (float)Extent);

        using SKShader shader = WorldRenderContentProvider.Backdrop.BuildShader(program, TimeSpan.Zero);
        using SKPaint paint = SkiaHelpers.MakeImagePaint();
        paint.Shader = shader;
        paint.IsDither = true;

        canvas.DrawRect(area, paint);
    }
}
