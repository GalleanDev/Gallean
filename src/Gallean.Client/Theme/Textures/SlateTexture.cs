using Avalonia.Media.Imaging;

namespace Gallean.Client;

internal static class SlateTexture
{
    private const int TileSize = 512;
    private const int Seed = 6173;
    private const float GrainAmplitude = 18;
    private const float LightAlpha = 0.16f;
    private const float DarkAlpha = 0.34f;

    private static readonly NoiseOctave[] Octaves =
    [
        new(4, 4, 30),
        new(8, 8, 24),
        new(16, 16, 16),
        new(32, 32, 10),
        new(64, 64, 6),
        new(128, 128, 4)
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

                if (signal > 0)
                {
                    buffer.Set(index, new TexturePixel(150, 172, 196, signal * LightAlpha));
                }
                else
                {
                    buffer.Set(index, new TexturePixel(0, 2, 6, -signal * DarkAlpha));
                }
            }
        }

        return buffer.ToPremultipliedBitmap();
    }
}
