using Avalonia.Media;
using Avalonia.Skia;
using SkiaSharp;
using static Gallean.Client.WorldRenderContent;
using static Gallean.Client.WorldRenderState;

namespace Gallean.Client;

internal sealed partial class WorldRenderContentProvider
{
    private sealed record MapGridContent(IReadOnlyList<MapGridLayer> Layers);

    private static class MapGrid
    {
        private const int TextureScale = 4;
        private const float LineWidth = 1.0f;

        private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

        public static MapGridContent Build(MapGridOverlay? overlay, SKShader mask)
        {
            List<MapGridLayer> layers = [];

            if (overlay is not null)
            {
                foreach (MapGridArea area in overlay.Areas)
                {
                    using SKColorFilter tint = SKColorFilter.CreateBlendMode(area.Color.ToSKColor(), SKBlendMode.SrcIn);

                    layers.Add(new MapGridLayer(BuildTileMesh(area.Tiles, 0), mask.WithColorFilter(tint)));
                }
            }

            return new MapGridContent(layers);
        }

        public static SKShader BuildMask()
        {
            SKImageInfo info = new(WorldTransform.TileWidth * TextureScale, WorldTransform.TileHeight * TextureScale, SKColorType.Bgra8888, SKAlphaType.Premul);
            using SKSurface surface = SKSurface.Create(info);
            SKCanvas canvas = surface.Canvas;
            using SKPath outline = BuildOutline();
            using SKPaint linePaint = SkiaHelpers.MakeAntialiasStrokePaint(Colors.White, LineWidth);

            canvas.Clear(SKColors.Transparent);
            canvas.Scale(TextureScale);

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
