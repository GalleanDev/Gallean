using Avalonia.Media;
using Gallean.Engine.Tests;
using static Gallean.Client.WorldRenderState;

namespace Gallean.Client.Tests;

public sealed class WorldFogMaskTests
{
    [Test]
    public void AllNeighborhoodsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        // A 3x3 map covers all eight-neighbor combinations, plus edges and corners.
        for (int mask = 0; mask < 512; mask++)
        {
            List<FogTile> tiles = [];
            List<WorldPosition> explored = [];

            for (int cell = 0; cell < 9; cell++)
            {
                WorldPosition position = new(cell % 3, cell / 3);

                if ((mask & (1 << cell)) == 0)
                {
                    tiles.Add(new FogTile(position));
                }
                else
                {
                    explored.Add(position);
                }
            }

            byte[] expected = SamplePixels(map, tiles, explored);
            byte[] actual = WorldRenderContentProvider.FogMask.BuildPixels(tiles, map);

            Assert.That(actual, Is.EqualTo(expected), $"Mask {mask}");
        }
    }

    private static byte[] SamplePixels(WorldMap map, List<FogTile> tiles, List<WorldPosition> explored)
    {
        Color color = Theme.World.Tile.HiddenColor;
        int width = map.Width * 4;
        byte[] pixels = new byte[width * map.Height * 4 * 4];

        foreach (FogTile tile in tiles)
        {
            for (int y = tile.Position.Y * 4; y < (tile.Position.Y + 1) * 4; y++)
            {
                for (int x = tile.Position.X * 4; x < (tile.Position.X + 1) * 4; x++)
                {
                    double distance = double.MaxValue;

                    foreach (WorldPosition position in explored)
                    {
                        double dx = (x + 0.5) / 4 - 0.5 - position.X;
                        double dy = (y + 0.5) / 4 - 0.5 - position.Y;
                        distance = Math.Min(distance, Math.Sqrt(dx * dx + dy * dy));
                    }

                    double fade = Math.Clamp((distance - 0.7) / 0.6, 0, 1);
                    byte alpha = (byte)Math.Round(color.A * (fade * fade * (3 - 2 * fade)));
                    int index = (y * width + x) * 4;

                    pixels[index] = (byte)(color.B * alpha / 255);
                    pixels[index + 1] = (byte)(color.G * alpha / 255);
                    pixels[index + 2] = (byte)(color.R * alpha / 255);
                    pixels[index + 3] = alpha;
                }
            }
        }

        return pixels;
    }
}
