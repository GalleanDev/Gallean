namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldInventoryTransferredEvent ev, WorldState state)
    {
        WorldInventory targetInventory = WorldUnitGroupCalculator.GetInventory(state, ev.Target);

        state = WorldUnitGroupCalculator.WithInventory(state, ev.Source, WorldInventory.Empty);
        state = WorldUnitGroupCalculator.WithInventory(state, ev.Target, targetInventory.AddRange(ev.Items.Items));

        return state;
    }
}
