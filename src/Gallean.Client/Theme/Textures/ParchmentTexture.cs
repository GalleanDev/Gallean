using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;

namespace Gallean.Client;

internal static class ParchmentTexture
{
    private const int Scale = 2;
    private const int SurfaceSize = 1024;
    private const float EdgeOverlayWidth = 24;
    private const float EdgeOverlayOpacity = 0.7f;

    private static readonly NoiseOctave[] EdgeOverlayOctaves =
    [
        new(40, 40, 0.5f),
        new(80, 80, 0.3f)
    ];

    private static readonly Lazy<SKColor[]> Surface = new(LoadSurface);

    public static unsafe WriteableBitmap Create(Size size)
    {
        int width = (int)Math.Ceiling(size.Width * Scale);
        int height = (int)Math.Ceiling(size.Height * Scale);
        int seed = StableHash.Combine(width, height);

        float[] left = CreateEdge(height, 10, 2, seed + 10);
        float[] top = CreateEdge(width, 5, 1, seed + 20);
        float[] right = CreateEdge(height, 10, 2, seed + 30);
        float[] bottom = CreateEdge(width, 26, 7, seed + 40);

        SKColor[] surface = Surface.Value;
        WriteableBitmap bitmap = new(
            new PixelSize(width, height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Premul);

        using ILockedFramebuffer buffer = bitmap.Lock();

        byte* rows = (byte*)buffer.Address;
        int rowBytes = buffer.RowBytes;

        Parallel.For(0, height, y =>
        {
            SKColor* row = (SKColor*)(rows + (y * rowBytes));

            for (int x = 0; x < width; x++)
            {
                SKColor color = surface[((y % SurfaceSize) * SurfaceSize) + (x % SurfaceSize)];

                float distanceX = Math.Min(x - left[y], width - x - right[y]);
                float distanceY = Math.Min(y - top[x], height - y - bottom[x]);
                float distance = Math.Min(distanceX, distanceY) / Scale;

                if (distance < 2 * EdgeOverlayWidth)
                {
                    float overlayWidth = EdgeOverlayWidth * (1 + TextureNoise.Fractal(x, y, EdgeOverlayOctaves, SurfaceSize, SurfaceSize, seed));
                    float overlay = Math.Clamp(1 - (distance / overlayWidth), 0, 1);
                    float alpha = Math.Clamp((distance * Scale) + 0.5f, 0, 1);

                    TexturePixel pixel = new(color.Red, color.Green, color.Blue, 1);
                    pixel = pixel.Over(Theme.Parchment.EdgeOverlayColor, overlay * overlay * EdgeOverlayOpacity);

                    color = new SKColor(
                        TextureHelpers.ToByte(pixel.Red * alpha),
                        TextureHelpers.ToByte(pixel.Green * alpha),
                        TextureHelpers.ToByte(pixel.Blue * alpha),
                        TextureHelpers.ToByte(alpha * 255));
                }

                row[x] = color;
            }
        });

        return bitmap;
    }

    private static float[] CreateEdge(int length, float inset, float depth, int seed)
    {
        NoiseOctave[] octaves =
        [
            new(1 + (length / 320), 1, depth * Scale),
            new(1 + (length / 60), 1, depth * Scale),
            new(1 + (length / 20), 1, depth * Scale / 2.0f),
            new(1 + (length / 8), 1, depth * Scale / 2.0f)
        ];

        float[] result = new float[length];

        for (int index = 0; index < length; index++)
        {
            result[index] = (inset * Scale) + TextureNoise.Fractal(index, 0, octaves, length, 1, seed);
        }

        return result;
    }

    private static SKColor[] LoadSurface()
    {
        using Stream stream = AssetLoader.Open(new Uri("avares://Gallean.Client/Theme/Assets/Parchment.webp"));
        using SKBitmap bitmap = SKBitmap.Decode(stream);

        return bitmap.Pixels;
    }
}
