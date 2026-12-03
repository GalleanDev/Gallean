using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public sealed record WorldReorderInventoryCommand(WorldUnitGroup Group, ImmutableArray<WorldItemId> ItemIds) : IWorldCommand<Empty>
{
    public WorldCommandResult Execute(WorldState state, IEngineContext context)
    {
        return Group switch
        {
            WorldUnitGroup.Stack stackGroup => ExecuteForStack(state, stackGroup),
            WorldUnitGroup.Fortification fortificationGroup => ExecuteForFortification(state, fortificationGroup)
        };
    }

    private WorldCommandResult ExecuteForStack(WorldState state, WorldUnitGroup.Stack stackGroup)
    {
        if (!WorldCommandHelpers.TryGetCurrentPlayerStack(state, stackGroup.StackId, out WorldStack? stack))
        {
            return WorldCommandResult.Fail(WorldCommandError.StackNotFound);
        }

        return Reorder(stack.Inventory);
    }

    private WorldCommandResult ExecuteForFortification(WorldState state, WorldUnitGroup.Fortification fortificationGroup)
    {
        if (!WorldCommandHelpers.TryGetCurrentPlayerFortification(state, fortificationGroup.FortificationId, out WorldFortification? fortification))
        {
            return WorldCommandResult.Fail(WorldCommandError.GarrisonNotFound);
        }

        return Reorder(fortification.Inventory);
    }

    private WorldCommandResult Reorder(WorldInventory inventory)
    {
        if (ItemIds.Length != inventory.Items.Length)
        {
            return WorldCommandResult.Fail(WorldCommandError.ItemNotFound);
        }

        ImmutableArray<WorldItem>.Builder items = ImmutableArray.CreateBuilder<WorldItem>(ItemIds.Length);

        foreach (WorldItemId itemId in ItemIds)
        {
            if (!inventory.TryGetItem(itemId, out WorldItem? item))
            {
                return WorldCommandResult.Fail(WorldCommandError.ItemNotFound);
            }

            if (items.Contains(item))
            {
                return WorldCommandResult.Fail(WorldCommandError.ItemNotFound);
            }

            items.Add(item);
        }

        WorldInventory newInventory = new(items.MoveToImmutable());

        if (newInventory.Equals(inventory))
        {
            return WorldCommandResult.Success(Empty.Value, []);
        }
        else
        {
            return WorldCommandResult.Success(Empty.Value, [new WorldInventoryReorderedEvent(Group, newInventory)]);
        }
    }
}
