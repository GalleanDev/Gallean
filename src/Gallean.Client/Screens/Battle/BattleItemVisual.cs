using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering;
using SkiaSharp;

namespace Gallean.Client;

internal sealed partial class BattleItemVisual : Control, ICustomHitTest
{
    private const int AlphaThreshold = 64;

    private AssetCache<Sprite>.Lease? lease;
    private Sprite? sprite;
    private Rect contentBounds;

    static BattleItemVisual()
    {
        AffectsRender<BattleItemVisual>(SpriteKeyProperty);
    }

    [GeneratedStyledProperty]
    public partial AssetSpriteKey? SpriteKey { get; set; }

    public Rect ContentDestination
    {
        get
        {
            if (sprite is not null && Bounds is { Width: > 0, Height: > 0 })
            {
                Rect destination = GetDestination(sprite);
                Vector scale = new(destination.Width / sprite.Metadata.Width, destination.Height / sprite.Metadata.Height);

                return new Rect(
                    destination.X + (contentBounds.X * scale.X),
                    destination.Y + (contentBounds.Y * scale.Y),
                    contentBounds.Width * scale.X,
                    contentBounds.Height * scale.Y);
            }
            else
            {
                return default;
            }
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == SpriteKeyProperty || e.Property == AssetScope.AssetsProperty)
        {
            RefreshSprite();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        RefreshSprite();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        lease?.Dispose();
        lease = null;
        sprite = null;
    }

    public bool HitTest(Point point)
    {
        Rect content = ContentDestination;

        return content.ContainsExclusive(point);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        IAssetProvider? assets = AssetScope.GetAssets(this);

        if (sprite is not null &&
            assets is not null &&
            SpriteKey is not null &&
            Bounds is { Width: > 0, Height: > 0 })
        {
            Rect destination = GetDestination(sprite);
            Rect source = new(0, 0, sprite.Metadata.Width, sprite.Metadata.Height);

            context.Custom(new SpriteRenderOperation(destination, source, assets, SpriteKey, RenderSamplingOptions.Linear));
        }
    }

    private Rect GetDestination(Sprite sprite)
    {
        Size spriteSize = new(sprite.Metadata.Width, sprite.Metadata.Height);
        Vector scale = Stretch.Uniform.CalculateScaling(Bounds.Size, spriteSize);
        Size scaledSize = spriteSize * scale;
        double left = (Bounds.Width - scaledSize.Width) / 2.0;
        double top = Bounds.Height - ((sprite.Metadata.OffsetY + contentBounds.Bottom) * scale.Y);

        return new Rect(left, top, scaledSize.Width, scaledSize.Height);
    }

    private void RefreshSprite()
    {
        lease?.Dispose();
        lease = null;
        sprite = null;

        IAssetProvider? assets = AssetScope.GetAssets(this);

        if (SpriteKey is not null && assets is not null)
        {
            lease = assets.GetOptionalSprite(SpriteKey);
            sprite = lease?.Value;
        }

        if (sprite is not null)
        {
            contentBounds = GetContentBounds(sprite);
        }
    }

    private static Rect GetContentBounds(Sprite sprite)
    {
        using SKPixmap pixels = sprite.Image.PeekPixels();
        ReadOnlySpan<byte> bytes = pixels.GetPixelSpan();
        int left = sprite.Metadata.PixelWidth;
        int top = sprite.Metadata.PixelHeight;
        int right = 0;
        int bottom = 0;

        for (int pixelRow = 0; pixelRow < sprite.Metadata.PixelHeight; pixelRow++)
        {
            for (int pixelColumn = 0; pixelColumn < sprite.Metadata.PixelWidth; pixelColumn++)
            {
                byte alpha = bytes[(pixelRow * pixels.RowBytes) + (pixelColumn * 4) + 3];

                if (alpha >= AlphaThreshold)
                {
                    left = Math.Min(left, pixelColumn);
                    top = Math.Min(top, pixelRow);
                    right = Math.Max(right, pixelColumn + 1);
                    bottom = pixelRow + 1;
                }
            }
        }

        double pixelScale = sprite.Metadata.PixelScale;

        return new Rect(
            Math.Min(left, right) / pixelScale,
            Math.Min(top, bottom) / pixelScale,
            Math.Max(0, right - left) / pixelScale,
            Math.Max(0, bottom - top) / pixelScale);
    }
}
