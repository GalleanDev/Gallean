using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Gallean.Client;

internal sealed partial class TextureColumnVisual : Control
{
    static TextureColumnVisual()
    {
        AffectsRender<TextureColumnVisual>(TextureProperty);
    }

    [GeneratedStyledProperty]
    public partial IImage? Texture { get; set; }

    public override void Render(DrawingContext context)
    {
        if (Texture is not null && Bounds.Width > 0)
        {
            double scale = Texture.Size.Width / Bounds.Width;
            int rows = (int)Math.Max(1, Math.Round(Bounds.Height * scale / Texture.Size.Height));
            Size tile = new(Bounds.Width, Bounds.Height / rows);

            RenderOptions options = new()
            {
                BitmapInterpolationMode = BitmapInterpolationMode.HighQuality,
                EdgeMode = EdgeMode.Aliased
            };

            using (context.PushRenderOptions(options))
            {
                for (int row = 0; row < rows; row++)
                {
                    context.DrawImage(Texture, new Rect(Texture.Size), new Rect(new Point(0, row * tile.Height), tile));
                }
            }
        }
    }
}
