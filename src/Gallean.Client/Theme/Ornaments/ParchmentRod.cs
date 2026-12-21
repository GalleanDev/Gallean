using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Gallean.Client;

internal static class ParchmentRod
{
    private const double Scale = 2;
    private const double Top = -25;
    private const double Outset = 40;
    private const double EndOverlap = 3;
    private const double BandInset = 60;
    private const double BandSpacing = 168;

    private static readonly Rect LeftEnd = new(0, 0, 126, 98);
    private static readonly Rect RightEnd = new(128, 0, 126, 98);
    private static readonly Rect Band = new(256, 0, 51, 98);
    private static readonly Rect Shaft = new(362, 0, 246, 98);
    private static readonly Rect Ornament = new(0, 100, 268, 98);

    private static readonly Lazy<Bitmap> Texture = new(Load);

    public static void Draw(DrawingContext context, double width)
    {
        double endWidth = LeftEnd.Width / Scale;
        double left = endWidth - EndOverlap - Outset;
        double right = width - left;
        double firstBand = left + BandInset;
        double lastBand = right - BandInset;
        int spaces = Math.Max(1, (int)((lastBand - firstBand) / BandSpacing));
        double spacing = (lastBand - firstBand) / spaces;

        RenderOptions options = new()
        {
            BitmapInterpolationMode = BitmapInterpolationMode.HighQuality,
            EdgeMode = EdgeMode.Aliased
        };

        using (context.PushRenderOptions(options))
        {
            using (context.PushClip(new Rect(left, Top, right - left, Shaft.Height / Scale)))
            {
                for (double x = left; x < right; x += Shaft.Width / Scale)
                {
                    DrawPart(context, Shaft, x);
                }
            }

            for (int index = 0; index <= spaces; index++)
            {
                double x = firstBand + (index * spacing);

                DrawPart(context, Band, x - (Band.Width / Scale / 2.0));

                if (index < spaces)
                {
                    DrawPart(context, Ornament, x + (spacing / 2.0) - (Ornament.Width / Scale / 2.0));
                }
            }

            DrawPart(context, LeftEnd, -Outset);
            DrawPart(context, RightEnd, width + Outset - endWidth);
        }
    }

    private static void DrawPart(DrawingContext context, Rect part, double x)
    {
        context.DrawImage(Texture.Value, part, new Rect(x, Top, part.Width / Scale, part.Height / Scale));
    }

    private static Bitmap Load()
    {
        using Stream stream = AssetLoader.Open(new Uri("avares://Gallean.Client/Theme/Assets/ParchmentRod.webp"));

        return new Bitmap(stream);
    }
}
