using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using SkiaSharp;

namespace Gallean.Client;

internal sealed partial class BattleItemVisual : Control
{
    private const int AlphaThreshold = 64;

    private AssetCache<Sprite>.Lease? lease;
    private Sprite? sprite;
    private double contentBottom;

    static BattleItemVisual()
    {
        AffectsRender<BattleItemVisual>(SpriteKeyProperty);
    }

    [GeneratedStyledProperty]
    public partial AssetSpriteKey? SpriteKey { get; set; }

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

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (sprite is not null && Bounds is { Width: > 0, Height: > 0 })
        {
            Size spriteSize = new(sprite.Metadata.Width, sprite.Metadata.Height);
            Vector scale = Stretch.Uniform.CalculateScaling(Bounds.Size, spriteSize);
            Size scaledSize = spriteSize * scale;
            double left = (Bounds.Width - scaledSize.Width) / 2.0;
            double top = Bounds.Height - (contentBottom * scale.Y);
            Rect destination = new(left, top, scaledSize.Width, scaledSize.Height);
            Rect source = new(0, 0, sprite.Image.Width, sprite.Image.Height);

            context.Custom(new SpriteRenderOperation(destination, source, sprite, RenderSamplingOptions.Linear));
        }
    }

    private void RefreshSprite()
    {
        lease?.Dispose();

        IAssetProvider? assets = AssetScope.GetAssets(this);

        if (SpriteKey is not null && assets is not null)
        {
            lease = assets.GetOptionalSprite(SpriteKey);
            sprite = lease?.Value;
        }
        else
        {
            lease = null;
            sprite = null;
        }

        if (sprite is not null)
        {
            contentBottom = GetContentBottom(sprite);
        }
    }

    private static double GetContentBottom(Sprite sprite)
    {
        using SKPixmap pixels = sprite.Image.PeekPixels();
        ReadOnlySpan<byte> bytes = pixels.GetPixelSpan();
        int contentRows = 0;

        for (int pixelRow = 0; pixelRow < sprite.Metadata.PixelHeight; pixelRow++)
        {
            for (int pixelColumn = 0; pixelColumn < sprite.Metadata.PixelWidth; pixelColumn++)
            {
                byte alpha = bytes[(pixelRow * pixels.RowBytes) + (pixelColumn * 4) + 3];

                if (alpha >= AlphaThreshold)
                {
                    contentRows = pixelRow + 1;
                }
            }
        }

        return sprite.Metadata.OffsetY + (contentRows / (double)sprite.Metadata.PixelScale);
    }
}
