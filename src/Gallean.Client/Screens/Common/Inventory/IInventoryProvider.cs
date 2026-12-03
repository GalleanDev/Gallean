using System.Collections.Immutable;

namespace Gallean.Client;

internal interface IInventoryProvider
{
    Task ReorderItemsAsync(InventoryViewModel inventory, ImmutableArray<WorldItemId> itemIds);

    async Task InvokeItemAsync(InventorySlotReference source)
    {
    }
}
