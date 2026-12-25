using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed class AnimationFrameRenderOperation(
    Rect destination,
    Rect source,
    IAssetProvider assets,
    AssetAnimationKey key,
    int frameIndex) : ICustomDrawOperation
{
    public Rect Bounds => destination;

    public bool HitTest(Point point)
    {
        return false;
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
        using AssetCache<Animation>.Lease? animation = assets.GetOptionalAnimation(key);

        if (animation is not null)
        {
            using ISkiaSharpApiLease lease = context.GetSkiaApiLease();

            Sprite frame = animation.Value.FrameByIndex(frameIndex, looping: true);
            Rect pixelSource = ToPixelSpace(source, frame);
            SKRect destinationRect = destination.ToSKRect();
            SKRect sourceRect = pixelSource.ToSKRect();

            using SKPaint? paint = CreateOpacityPaint(lease.CurrentOpacity);

            lease.SkCanvas.DrawImage(frame.Image, sourceRect, destinationRect, RenderSamplingOptions.Linear, paint);
        }
    }

    private static Rect ToPixelSpace(Rect logicalSource, Sprite sprite)
    {
        double scaleX = sprite.Image.Width / (double)sprite.Metadata.Width;
        double scaleY = sprite.Image.Height / (double)sprite.Metadata.Height;

        return new Rect(
            logicalSource.X * scaleX,
            logicalSource.Y * scaleY,
            logicalSource.Width * scaleX,
            logicalSource.Height * scaleY);
    }

    private static SKPaint? CreateOpacityPaint(double opacity)
    {
        if (opacity < 1)
        {
            byte alpha = (byte)Math.Clamp(Math.Round(opacity * byte.MaxValue), byte.MinValue, byte.MaxValue);

            return new SKPaint { Color = new SKColor(byte.MaxValue, byte.MaxValue, byte.MaxValue, alpha) };
        }
        else
        {
            return null;
        }
    }
}
