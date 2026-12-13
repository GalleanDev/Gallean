using SkiaSharp;

namespace Gallean.Client;

internal sealed partial class WorldRenderContentProvider
{
    private static class MapGrid
    {
        private const int TextureScale = 4;
        private const float LineWidth = 1.0f;
        private const float ShadowOffset = 1.0f;

        private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

        public static SKShader BuildShader()
        {
            SKImageInfo info = new(WorldTransform.TileWidth * TextureScale, WorldTransform.TileHeight * TextureScale, SKColorType.Bgra8888, SKAlphaType.Premul);
            using SKSurface surface = SKSurface.Create(info);
            SKCanvas canvas = surface.Canvas;
            using SKPath outline = BuildOutline();
            using SKPaint shadowPaint = SkiaHelpers.MakeAntialiasStrokePaint(Theme.World.MapGrid.ShadowColor, LineWidth);
            using SKPaint linePaint = SkiaHelpers.MakeAntialiasStrokePaint(Theme.World.MapGrid.LineColor, LineWidth);

            canvas.Clear(SKColors.Transparent);
            canvas.Scale(TextureScale);

            canvas.Save();
            canvas.Translate(0, ShadowOffset);
            canvas.DrawPath(outline, shadowPaint);
            canvas.Restore();

            canvas.DrawPath(outline, linePaint);

            using SKImage image = surface.CreateRasterImage();
            SKMatrix transform = SKMatrix.CreateScale(1.0f / TextureScale, 1.0f / TextureScale);

            return image.ToShader(SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, Sampling, transform);
        }

        private static SKPath BuildOutline()
        {
            using SKPathBuilder builder = new();

            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    float left = x * WorldTransform.TileWidth;
                    float top = y * WorldTransform.TileHeight;
                    SKPoint west = new(left, top + WorldTransform.TileHalfHeight);
                    SKPoint north = new(left + WorldTransform.TileHalfWidth, top);
                    SKPoint east = new(left + WorldTransform.TileWidth, top + WorldTransform.TileHalfHeight);
                    SKPoint south = new(left + WorldTransform.TileHalfWidth, top + WorldTransform.TileHeight);

                    AddEdge(builder, west, north);
                    AddEdge(builder, north, east);
                    AddEdge(builder, east, south);
                    AddEdge(builder, south, west);
                }
            }

            return builder.Detach();
        }

        private static void AddEdge(SKPathBuilder builder, SKPoint start, SKPoint end)
        {
            builder.MoveTo(start);
            builder.LineTo(end);
        }
    }
}
