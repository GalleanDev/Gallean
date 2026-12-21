using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Gallean.Client;

internal static class IronTexture
{
    private const int TileSize = 256;
    private const int Seed = 9127;
    private const int HighlightSeed = 9187;
    private const float GrainAmplitude = 18;
    private const float HighlightThreshold = 0.94f;
    private const float LightAlpha = 0.16f;
    private const float DarkAlpha = 0.32f;
    private const float HighlightAlpha = 0.22f;

    private static readonly NoiseOctave[] Octaves =
    [
        new(8, 8, 30),
        new(16, 16, 26),
        new(32, 32, 22),
        new(64, 64, 14),
        new(128, 128, 8)
    ];

    private static readonly Lazy<WriteableBitmap> Texture = new(Create);

    public static WriteableBitmap Bitmap => Texture.Value;

    private static WriteableBitmap Create()
    {
        TextureBuffer buffer = new(TileSize, TileSize);

        for (int y = 0; y < TileSize; y++)
        {
            for (int x = 0; x < TileSize; x++)
            {
                int index = (y * TileSize) + x;
                float cloud = TextureNoise.Fractal(x, y, Octaves, TileSize, TileSize, Seed);
                float grain = TextureNoise.Grain(x, y, Seed + 50, GrainAmplitude);
                float signal = Math.Clamp((cloud + grain) / 100, -1, 1);
                float highlight = TextureNoise.Grain(x, y, HighlightSeed, 1);
                TexturePixel pixel;

                if (signal > 0)
                {
                    pixel = new TexturePixel(206, 204, 196, signal * LightAlpha);
                }
                else
                {
                    pixel = new TexturePixel(0, 0, 0, -signal * DarkAlpha);
                }

                if (highlight > HighlightThreshold)
                {
                    pixel = pixel.Over(Color.FromRgb(214, 212, 204), HighlightAlpha);
                }

                buffer.Set(index, pixel);
            }
        }

        return buffer.ToPremultipliedBitmap();
    }
}
