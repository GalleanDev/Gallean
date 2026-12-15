namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldItemsDroppedEvent ev, WorldState state)
    {
        WorldStack stack = state.Stacks[ev.StackId];
        WorldInventory remaining = stack.Inventory;

        foreach (WorldItem item in ev.Items.Items)
        {
            remaining = remaining.Remove(item);
        }

        WorldBag updatedBag;

        if (state.Bags.TryGetValue(ev.BagId, out WorldBag? bag))
        {
            updatedBag = bag with { Inventory = bag.Inventory.AddRange(ev.Items.Items) };
        }
        else
        {
            updatedBag = new WorldBag(
                ev.BagId,
                ev.Position,
                new WorldObjectVariant(0),
                ev.Items,
                Context.Globals.AiDefaultPriority);
        }

        return state with
        {
            Stacks = state.Stacks.SetItem(ev.StackId, stack with { Inventory = remaining }),
            Bags = state.Bags.SetItem(ev.BagId, updatedBag)
        };
    }
}
