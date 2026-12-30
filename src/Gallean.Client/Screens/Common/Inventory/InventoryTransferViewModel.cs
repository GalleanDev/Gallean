using System.Collections.Immutable;

namespace Gallean.Client;

internal sealed class InventoryTransferViewModel(
    GameModel gameModel,
    IInventoryTransferProvider provider,
    IInventoryProvider inventoryProvider)
{
    public InventoryViewModel Inventory { get; } = new(gameModel, inventoryProvider);
    public InventoryViewModel OtherInventory { get; } = new(gameModel, inventoryProvider);

    public InventoryTransferDirection? GetTransferDirection(InventorySlotReference source)
    {
        if (source.Inventory == Inventory)
        {
            return InventoryTransferDirection.ToOther;
        }
        else if (source.Inventory == OtherInventory)
        {
            return InventoryTransferDirection.FromOther;
        }
        else
        {
            return null;
        }
    }

    public async Task DropItemAsync(InventorySlotReference source, InventoryReference target)
    {
        if (target.Inventory != source.Inventory)
        {
            await TransferItemAsync(source);
        }
    }

    public async Task DropItemAsync(InventorySlotReference source, InventorySlotReference target)
    {
        if (target.Inventory != source.Inventory)
        {
            await TransferItemAsync(source);
        }
        else
        {
            await source.Inventory.SwapItemsAsync(source, target);
        }
    }

    public async Task TransferItemAsync(InventorySlotReference source)
    {
        ImmutableArray<WorldItem> items = source.Inventory.GetItems(source.Index, source.Count);
        InventoryTransferDirection? direction = GetTransferDirection(source);

        if (items.Length > 0 && direction is not null)
        {
            foreach (WorldItem item in items)
            {
                if (!await provider.TransferItemAsync(item.Id, direction.Value))
                {
                    break;
                }
            }

            provider.OnItemTransferred();
        }
    }

    public void Update(
        WorldInventory inventory,
        WorldInventory otherInventory,
        WorldResourceSet resources,
        InventoryTransferDirection? highlight)
    {
        Update(
            inventory,
            otherInventory,
            resources,
            isInventoryHighlighted: highlight == InventoryTransferDirection.FromOther,
            isOtherInventoryHighlighted: highlight == InventoryTransferDirection.ToOther);
    }

    public void Update(
        WorldInventory inventory,
        WorldInventory otherInventory,
        WorldResourceSet resources,
        bool isInventoryHighlighted,
        bool isOtherInventoryHighlighted)
    {
        Inventory.Update(inventory, resources, isInventoryHighlighted);
        OtherInventory.Update(otherInventory, resources, isOtherInventoryHighlighted);
    }
}
