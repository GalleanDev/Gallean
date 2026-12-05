using Avalonia.Media;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed class WorldHighlightShaderPrecompileVisual : AbstractShaderPrecompileVisual
{
    protected override Action<ImmediateDrawingContext> BuildPrecompile()
    {
        return Precompile;
    }

    private static void Precompile(ImmediateDrawingContext context)
    {
        using ISkiaSharpApiLease lease = context.GetSkiaApiLease();

        SKCanvas canvas = lease.SkCanvas;
        WorldHighlightShaderProgram program = new();
        SKRect area = SKRect.Create((float)Extent, (float)Extent);

        SKImageInfo info = new((int)Extent, (int)Extent, SKImageInfo.PlatformColorType, SKAlphaType.Premul);
        GRRecordingContext? recordingContext = canvas.Context;

        using SKSurface surface = recordingContext is not null ? SKSurface.Create(recordingContext, true, info) : SKSurface.Create(info);
        using SKPaint bodyPaint = SkiaHelpers.MakeImagePaint();

        surface.Canvas.DrawRect(area, bodyPaint);

        using SKImage image = surface.Snapshot();
        using SKImageFilter blurFilter = SKImageFilter.CreateBlur(2.0f, 2.0f);
        using SKPaint blurPaint = new() { ImageFilter = blurFilter };

        surface.Canvas.DrawImage(image, 0, 0, RenderSamplingOptions.Linear, blurPaint);

        using SKShader body = image.ToShader(SKShaderTileMode.Decal, SKShaderTileMode.Decal, RenderSamplingOptions.Linear);
        using WorldHighlightShaderProgram.Editor editor = program.Edit();

        editor.SetBody(body);
        editor.SetBodyBlur(body);

        using SKShader shader = editor.Build();
        using SKPaint paint = new() { Shader = shader };

        canvas.DrawRect(area, paint);
    }
}
