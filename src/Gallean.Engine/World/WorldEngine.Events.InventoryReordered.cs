namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldInventoryReorderedEvent ev, WorldState state)
    {
        return WorldUnitGroupCalculator.WithInventory(state, ev.Group, ev.Inventory);
    }
}
