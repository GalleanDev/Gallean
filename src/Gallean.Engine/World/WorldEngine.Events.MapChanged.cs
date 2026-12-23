namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldMapChangedEvent ev, WorldState state)
    {
        int width = state.Map.Width;

        WorldMap map = state.Map.UpdateCells(cells =>
        {
            foreach (WorldPosition position in ev.Positions)
            {
                int index = position.Y * width + position.X;

                WorldMapCell cell = cells[index];

                cells[index] = cell with { Terrain = ev.Terrain ?? cell.Terrain, Feature = ev.Feature };
            }
        });

        WorldState updatedState = state with { Map = map };

        updatedState = UnitWorldModifierCalculator.UpdateUnitModifiers(updatedState, Context.Definitions, Context.Scenario, Context.Globals);
        updatedState = UnitGroupModifierCalculator.UpdateUnitModifiers(updatedState, Context.Definitions);

        return updatedState;
    }
}
