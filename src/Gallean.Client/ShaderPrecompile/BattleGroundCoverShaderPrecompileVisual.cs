using Avalonia.Media;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed class BattleGroundCoverShaderPrecompileVisual : AbstractShaderPrecompileVisual
{
    private const int PixelSize = 2;

    protected override Action<ImmediateDrawingContext> BuildPrecompile()
    {
        return Precompile;
    }

    private static void Precompile(ImmediateDrawingContext context)
    {
        using ISkiaSharpApiLease lease = context.GetSkiaApiLease();

        SKCanvas canvas = lease.SkCanvas;
        BattleGroundCoverShaderProgram program = new();
        SKRect area = SKRect.Create((float)Extent, (float)Extent);
        SKImageInfo info = new(PixelSize, PixelSize, SKColorType.Bgra8888, SKAlphaType.Premul);
        byte[] pixels = new byte[info.BytesSize];
        Array.Fill(pixels, byte.MaxValue);

        using SKImage image = SKImage.FromPixelCopy(info, pixels);
        using SKShader clamped = image.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, RenderSamplingOptions.Linear);
        using BattleGroundCoverShaderProgram.Editor editor = program.Edit();

        editor.SetBackground(clamped);
        editor.SetNormals(clamped);
        editor.SetGround(clamped);
        editor.SetSource(clamped);

        using SKShader shader = editor.Build();
        using SKPaint paint = new() { Shader = shader };

        canvas.DrawRect(area, paint);
    }
}
