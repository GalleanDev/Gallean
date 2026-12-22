using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed partial class WorldRenderContentProvider
{
    public static class Backdrop
    {
        private const float NoisePeriod = 3840;
        private const int NoiseSize = 256;
        private const int NoiseSeed = 5281;

        private static readonly NoiseOctave[] NoiseOctaves =
        [
            new(6, 6, 90),
            new(12, 12, 45),
            new(24, 24, 22),
            new(48, 48, 11)
        ];

        private static readonly Lazy<SKImage> Noise = new(BuildNoise);

        public static WorldBackdropShaderProgram BuildProgram()
        {
            WorldBackdropShaderProgram program = new();

            using WorldBackdropShaderProgram.Editor editor = program.Edit();

            editor.SetNoise(Noise.Value.ToShader(SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, RenderSamplingOptions.Linear));
            editor.SetNoiseScale(NoiseSize / NoisePeriod);
            editor.SetFillColor(Theme.World.BackdropColor.ToSKColorF());
            editor.SetLightColor(Theme.World.BackdropLightColor.ToSKColorF());
            editor.SetShadowColor(Theme.World.BackdropShadowColor.ToSKColorF());

            return program;
        }

        public static SKShader BuildShader(WorldBackdropShaderProgram program, TimeSpan loopTime)
        {
            using WorldBackdropShaderProgram.Editor editor = program.Edit();

            editor.SetTime((float)loopTime.TotalSeconds);

            return editor.Build();
        }

        private static SKImage BuildNoise()
        {
            byte[] pixels = new byte[NoiseSize * NoiseSize * 4];

            for (int y = 0; y < NoiseSize; y++)
            {
                for (int x = 0; x < NoiseSize; x++)
                {
                    int offset = ((y * NoiseSize) + x) * 4;

                    pixels[offset] = BuildNoiseValue(x, y, NoiseSeed);
                    pixels[offset + 1] = BuildNoiseValue(x, y, NoiseSeed + 50);
                    pixels[offset + 2] = BuildNoiseValue(x, y, NoiseSeed + 100);
                    pixels[offset + 3] = byte.MaxValue;
                }
            }

            SKImageInfo info = new(NoiseSize, NoiseSize, SKColorType.Rgba8888, SKAlphaType.Opaque);
            SKImage image = SKImage.FromPixelCopy(info, pixels);
            SkiaMemoryPressure.TrackImage(image);

            return image;
        }

        private static byte BuildNoiseValue(int x, int y, int seed)
        {
            return TextureHelpers.ToByte((byte.MaxValue / 2.0f) + TextureNoise.Fractal(x, y, NoiseOctaves, NoiseSize, NoiseSize, seed));
        }
    }
}
