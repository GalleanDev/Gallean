using Avalonia.Media;
using static Gallean.Client.WorldRenderState;

namespace Gallean.Client;

internal sealed partial class WorldRenderComposer
{
    private static class MapGrid
    {
        public readonly record struct Input(WorldMap Map);

        public static MapGridOverlay Build(Input input)
        {
            WorldMap map = input.Map;
            Dictionary<Color, List<WorldPosition>> tilesByColor = [];
            List<MapGridArea> areas = [];

            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    WorldPosition position = new(x, y);
                    Color color = GetLineColor(map.GetCellAt(position).Terrain);

                    if (!tilesByColor.TryGetValue(color, out List<WorldPosition>? tiles))
                    {
                        tiles = [];
                        tilesByColor[color] = tiles;
                        areas.Add(new MapGridArea(color, tiles));
                    }

                    tiles.Add(position);
                }
            }

            return new MapGridOverlay(areas);
        }

        private static Color GetLineColor(WorldMapTerrain terrain)
        {
            return terrain switch
            {
                WorldMapTerrain.Dwarf => Theme.World.MapGrid.DarkLineColor,
                WorldMapTerrain.Human => Theme.World.MapGrid.LightLineColor,
                WorldMapTerrain.Undead => Theme.World.MapGrid.LightLineColor,
                WorldMapTerrain.Heretic => Theme.World.MapGrid.LightLineColor,
                WorldMapTerrain.Neutral => Theme.World.MapGrid.LightLineColor,
                WorldMapTerrain.Elf => Theme.World.MapGrid.LightLineColor,
                WorldMapTerrain.Water => Theme.World.MapGrid.LightLineColor
            };
        }
    }
}
