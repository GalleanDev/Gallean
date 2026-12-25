using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed class SpriteRenderOperation(
    Rect destination,
    Rect source,
    IAssetProvider assets,
    AssetSpriteKey key,
    SKSamplingOptions sampling) : ICustomDrawOperation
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
        using AssetCache<Sprite>.Lease? sprite = assets.GetOptionalSprite(key);

        if (sprite is not null)
        {
            using ISkiaSharpApiLease lease = context.GetSkiaApiLease();

            Rect pixelSource = ToPixelSpace(source, sprite.Value);
            SKRect destinationRect = destination.ToSKRect();
            SKRect sourceRect = pixelSource.ToSKRect();

            using SKPaint? paint = CreateOpacityPaint(lease.CurrentOpacity);

            lease.SkCanvas.DrawImage(sprite.Value.Image, sourceRect, destinationRect, sampling, paint);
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
