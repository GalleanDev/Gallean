using Avalonia;
using Avalonia.Media;
using Avalonia.Skia;
using SkiaSharp;
using static Gallean.Client.WorldRenderContent;
using static Gallean.Client.WorldRenderState;

namespace Gallean.Client;

internal sealed partial class WorldRenderContentProvider
{
    private const int SamplesPerTile = 4;

    private static class Fog
    {
        private const int MapEdgeBand = 8;

        public static FogContent Build(IReadOnlyList<FogTile> fogTiles, WorldMap map)
        {
            if (fogTiles.Count > 0)
            {
                List<WorldPosition> positions = [];

                foreach (FogTile tile in fogTiles)
                {
                    positions.Add(tile.Position);
                }

                List<WorldPosition> mapEdgePositions = GetMapEdgePositions(fogTiles, map);
                SKVertices? mapEdgeMesh = null;

                if (mapEdgePositions.Count > 0)
                {
                    mapEdgeMesh = BuildMesh(mapEdgePositions);
                }

                return new FogContent(new FogLayer(BuildMesh(positions), mapEdgeMesh, BuildShader(fogTiles, map)));
            }
            else
            {
                return new FogContent(null);
            }
        }

        private static List<WorldPosition> GetMapEdgePositions(IReadOnlyList<FogTile> fogTiles, WorldMap map)
        {
            HashSet<WorldPosition> unexplored = [];

            foreach (FogTile tile in fogTiles)
            {
                unexplored.Add(tile.Position);
            }

            List<WorldPosition> positions = [];

            for (int y = -MapEdgeBand; y < map.Height + MapEdgeBand; y++)
            {
                for (int x = -MapEdgeBand; x < map.Width + MapEdgeBand; x++)
                {
                    WorldPosition position = new(x, y);
                    WorldPosition nearest = new(Math.Clamp(x, 0, map.Width - 1), Math.Clamp(y, 0, map.Height - 1));

                    if (position != nearest && unexplored.Contains(nearest))
                    {
                        positions.Add(position);
                    }
                }
            }

            return positions;
        }

        private static SKVertices BuildMesh(IReadOnlyList<WorldPosition> fogPositions)
        {
            Dictionary<(int X, int Y), ushort> corners = [];
            List<SKPoint> positions = [];
            List<ushort> indexes = [];

            foreach (WorldPosition fogPosition in fogPositions)
            {
                ushort top = Corner(fogPosition.X, fogPosition.Y);
                ushort right = Corner(fogPosition.X + 1, fogPosition.Y);
                ushort bottom = Corner(fogPosition.X + 1, fogPosition.Y + 1);
                ushort left = Corner(fogPosition.X, fogPosition.Y + 1);

                indexes.AddRange([top, right, bottom, top, bottom, left]);
            }

            return SKVertices.CreateCopy(SKVertexMode.Triangles, [.. positions], null, null, [.. indexes]);

            ushort Corner(int x, int y)
            {
                if (!corners.TryGetValue((x, y), out ushort index))
                {
                    Point point = WorldTransform.ToWorldPoint(x - 0.5, y - 0.5);
                    index = (ushort)positions.Count;
                    positions.Add(point.ToSKPoint());
                    corners[(x, y)] = index;
                }

                return index;
            }
        }

        private static SKShader BuildShader(IReadOnlyList<FogTile> fogTiles, WorldMap map)
        {
            using SKImage mask = BuildMask(fogTiles, map);

            float halfWidth = (float)WorldTransform.TileHalfWidth / SamplesPerTile;
            float halfHeight = (float)WorldTransform.TileHalfHeight / SamplesPerTile;

            SKMatrix matrix = new(
                halfWidth, -halfWidth, 0,
                halfHeight, halfHeight, -WorldTransform.TileHalfHeight,
                0, 0, 1);

            return mask.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, RenderSamplingOptions.Linear, matrix);
        }

        private static SKImage BuildMask(IReadOnlyList<FogTile> fogTiles, WorldMap map)
        {
            byte[] pixels = FogMask.BuildPixels(fogTiles, map);
            int width = map.Width * SamplesPerTile;
            int height = map.Height * SamplesPerTile;
            SKImageInfo info = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);

            SKImage image = SKImage.FromPixelCopy(info, pixels);
            SkiaMemoryPressure.TrackImage(image);

            return image;
        }
    }

    internal static class FogMask
    {
        private const double ClearRadius = 0.7;
        private const double FadeDistance = 0.6;

        private const int TileRowBytes = SamplesPerTile * 4;
        private const int TileBytes = SamplesPerTile * TileRowBytes;

        // Only the eight neighbors can be explored around a hidden tile.
        private static readonly (int X, int Y)[] Neighbors =
        [
            (-1, -1), (0, -1), (1, -1),
            (-1, 0), (1, 0),
            (-1, 1), (0, 1), (1, 1)
        ];

        private static readonly byte[] TilePatterns = BuildPatterns();

        public static byte[] BuildPixels(IReadOnlyList<FogTile> fogTiles, WorldMap map)
        {
            bool[] explored = new bool[map.Width * map.Height];
            Array.Fill(explored, true);

            foreach (FogTile tile in fogTiles)
            {
                explored[(tile.Position.Y * map.Width) + tile.Position.X] = false;
            }

            int width = map.Width * SamplesPerTile;
            int height = map.Height * SamplesPerTile;
            byte[] pixels = new byte[width * height * 4];

            foreach (FogTile tile in fogTiles)
            {
                WriteTile(pixels, map, explored, tile.Position);
            }

            return pixels;
        }

        private static void WriteTile(byte[] pixels, WorldMap map, bool[] explored, WorldPosition position)
        {
            int mask = 0;

            for (int i = 0; i < Neighbors.Length; i++)
            {
                (int dx, int dy) = Neighbors[i];
                WorldPosition neighbor = new(position.X + dx, position.Y + dy);

                if (map.IsValidPosition(neighbor) && explored[(neighbor.Y * map.Width) + neighbor.X])
                {
                    mask |= 1 << i;
                }
            }

            int target = ((position.Y * SamplesPerTile * map.Width) + position.X) * TileRowBytes;
            int source = mask * TileBytes;

            for (int row = 0; row < SamplesPerTile; row++)
            {
                TilePatterns.AsSpan(source, TileRowBytes).CopyTo(pixels.AsSpan(target, TileRowBytes));
                target += map.Width * TileRowBytes;
                source += TileRowBytes;
            }
        }

        private static byte[] BuildPatterns()
        {
            int count = 1 << Neighbors.Length;
            byte[] patterns = new byte[count * TileBytes];
            Color color = Theme.World.Tile.HiddenColor;

            for (int mask = 0; mask < count; mask++)
            {
                WritePattern(patterns, mask, color);
            }

            return patterns;
        }

        private static void WritePattern(byte[] pixels, int mask, Color color)
        {
            for (int sampleY = 0; sampleY < SamplesPerTile; sampleY++)
            {
                double y = ((sampleY + 0.5) / SamplesPerTile) - 0.5;

                for (int sampleX = 0; sampleX < SamplesPerTile; sampleX++)
                {
                    double x = ((sampleX + 0.5) / SamplesPerTile) - 0.5;

                    byte alpha = (byte)Math.Round(color.A * GetOpacity(mask, x, y));
                    int offset = (mask * TileBytes) + (sampleY * TileRowBytes) + (sampleX * 4);

                    pixels[offset + 0] = (byte)(color.B * alpha / 255);
                    pixels[offset + 1] = (byte)(color.G * alpha / 255);
                    pixels[offset + 2] = (byte)(color.R * alpha / 255);
                    pixels[offset + 3] = alpha;
                }
            }
        }

        private static double GetOpacity(int mask, double x, double y)
        {
            double distance = double.MaxValue;

            for (int i = 0; i < Neighbors.Length; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    double deltaX = x - Neighbors[i].X;
                    double deltaY = y - Neighbors[i].Y;

                    distance = Math.Min(distance, Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY)));
                }
            }

            double fade = Math.Clamp((distance - ClearRadius) / FadeDistance, 0, 1);

            return fade * fade * (3 - (2 * fade));
        }
    }
}
