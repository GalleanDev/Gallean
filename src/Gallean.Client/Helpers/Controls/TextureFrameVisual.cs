using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Gallean.Client;

internal sealed partial class TextureFrameVisual : Control
{
    private const double Scale = 2;

    static TextureFrameVisual()
    {
        AffectsRender<TextureFrameVisual>(
            TextureProperty,
            FrameThicknessProperty);
    }

    [GeneratedStyledProperty]
    public partial IImage? Texture { get; set; }

    [GeneratedStyledProperty]
    public partial Thickness FrameThickness { get; set; }

    public override void Render(DrawingContext context)
    {
        if (Texture is not null)
        {
            Rect[] sources = Split(Texture.Size, FrameThickness * Scale);
            Rect[] targets = Split(Bounds.Size, FrameThickness);

            RenderOptions options = new()
            {
                BitmapInterpolationMode = BitmapInterpolationMode.HighQuality,
                EdgeMode = EdgeMode.Aliased
            };

            using (context.PushRenderOptions(options))
            {
                for (int index = 0; index < sources.Length; index++)
                {
                    DrawTiles(context, Texture, sources[index], targets[index]);
                }
            }
        }
    }

    private static Rect[] Split(Size size, Thickness thickness)
    {
        Rect inner = new Rect(size).Deflate(thickness);

        return
        [
            new Rect(0, 0, inner.Left, inner.Top),
            new Rect(inner.Left, 0, inner.Width, inner.Top),
            new Rect(inner.Right, 0, thickness.Right, inner.Top),
            new Rect(0, inner.Top, inner.Left, inner.Height),
            new Rect(inner.Right, inner.Top, thickness.Right, inner.Height),
            new Rect(0, inner.Bottom, inner.Left, thickness.Bottom),
            new Rect(inner.Left, inner.Bottom, inner.Width, thickness.Bottom),
            new Rect(inner.Right, inner.Bottom, thickness.Right, thickness.Bottom)
        ];
    }

    private static void DrawTiles(
        DrawingContext context,
        IImage texture,
        Rect source,
        Rect target)
    {
        int columns = (int)Math.Max(1, Math.Round(target.Width * Scale / source.Width));
        int rows = (int)Math.Max(1, Math.Round(target.Height * Scale / source.Height));
        Size tile = new(target.Width / columns, target.Height / rows);

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                Point position = target.Position + new Point(column * tile.Width, row * tile.Height);

                context.DrawImage(texture, source, new Rect(position, tile));
            }
        }
    }
}
