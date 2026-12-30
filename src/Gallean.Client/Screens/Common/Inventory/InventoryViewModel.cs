using System.Collections.Immutable;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class InventoryViewModel(GameModel gameModel, IInventoryProvider provider) : ObservableObject, IDropTarget
{
    private readonly ImmutableArray<InventoryFilterViewModel> allFilters =
    [
        new(gameModel, InventoryFilterType.All),
        new(gameModel, InventoryFilterType.Artifact),
        new(gameModel, InventoryFilterType.Tome),
        new(gameModel, InventoryFilterType.Banner),
        new(gameModel, InventoryFilterType.Boots),
        new(gameModel, InventoryFilterType.Potion),
        new(gameModel, InventoryFilterType.BattleItem),
        new(gameModel, InventoryFilterType.SpellItem),
        new(gameModel, InventoryFilterType.Valuable),
        new(gameModel, InventoryFilterType.Special)
    ];

    private ImmutableArray<ItemGroup> slots = [];
    private ImmutableArray<(InventoryFilterType Type, InventoryItemViewModel Item)> allItems = [];

    public ObservableCollection<InventoryItemViewModel> Items { get; } = [];

    public ObservableCollection<InventoryFilterViewModel> Filters { get; } = [];

    public ImmutableArray<InventoryFilterViewModel> AllFilters => allFilters;

    public IDragTargetReference DropReference => new InventoryReference(this);

    [ObservableProperty]
    public partial bool IsHighlighted { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedFilter))]
    public partial InventoryFilterType Filter { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SelectFilterCommand))]
    public partial ImmutableHashSet<InventoryFilterType> AvailableFilters { get; private set; } = [InventoryFilterType.All];

    public InventoryFilterViewModel SelectedFilter
    {
        get => GetFilter(Filter);
        set
        {
            if (value is not null)
            {
                SelectFilter(value.Type);
            }
        }
    }

    public WorldItem? GetItem(int index)
    {
        if (index < slots.Length)
        {
            return slots[index].Items[^1];
        }
        else
        {
            return null;
        }
    }

    public ImmutableArray<WorldItem> GetItems(int index, int count)
    {
        if (index < slots.Length)
        {
            ImmutableArray<WorldItem> items = slots[index].Items;

            return items[^Math.Min(count, items.Length)..];
        }
        else
        {
            return [];
        }
    }

    public async Task InvokeItemAsync(InventorySlotReference source)
    {
        await provider.InvokeItemAsync(source);
    }

    public async Task SwapItemsAsync(InventorySlotReference source, InventorySlotReference target)
    {
        if (source.Index != target.Index && source.Index < slots.Length && target.Index < slots.Length)
        {
            ImmutableArray<ItemGroup> newSlots = slots;

            newSlots = newSlots.SetItem(source.Index, slots[target.Index]);
            newSlots = newSlots.SetItem(target.Index, slots[source.Index]);

            List<WorldItemId> itemIds = [];

            foreach (ItemGroup slot in newSlots)
            {
                foreach (WorldItem item in slot.Items)
                {
                    itemIds.Add(item.Id);
                }
            }

            await provider.ReorderItemsAsync(this, [.. itemIds]);
        }
    }

    public void Update(WorldInventory newInventory, WorldResourceSet resources, bool isHighlighted, WorldItemId? selectedItemId = null)
    {
        IsHighlighted = isHighlighted;

        slots = ItemGroup.Build(newInventory.Items);

        List<(InventoryFilterType Type, InventoryItemViewModel Item)> newItems = [];

        for (int slotIndex = 0; slotIndex < slots.Length; slotIndex++)
        {
            ItemGroup slot = slots[slotIndex];
            WorldItem item = slot.Items[^1];
            ItemDefinition definition = gameModel.Definitions.GetItem(item.DefinitionId);

            ItemDetailsViewModel details = ItemDetailsViewModel.Create(
                item.DefinitionId,
                item.Charges,
                resources,
                gameModel.Definitions,
                gameModel.Texts);

            InventoryItemViewModel itemViewModel = new(
                slotIndex,
                item.Id,
                slot.Items.Length,
                InventoryItemTypeResolver.Resolve(definition.Category),
                ItemIconResolver.Resolve(gameModel.Definitions, item.DefinitionId),
                ItemFormatter.FormatName(gameModel.Definitions, gameModel.Texts, item.DefinitionId, item.Charges),
                ItemFormatter.FormatDescription(gameModel.Definitions, gameModel.Texts, item.DefinitionId),
                details,
                this,
                item.Id == selectedItemId);

            newItems.Add((InventoryFilterTypeResolver.Resolve(definition.Category), itemViewModel));
        }

        allItems = [.. newItems];

        CountItems();

        if (SelectedFilter.Count == 0)
        {
            Filter = InventoryFilterType.All;
        }

        ShowItems();
    }

    [RelayCommand(CanExecute = nameof(CanSelectFilter))]
    private void SelectFilter(InventoryFilterType type)
    {
        Filter = type;
        ShowItems();
    }

    internal void SelectAdjacentFilter(int direction)
    {
        if (Filters.Count <= 1 || direction == 0)
        {
            return;
        }

        int index = 0;

        for (int filterIndex = 0; filterIndex < Filters.Count; filterIndex++)
        {
            if (Filters[filterIndex].Type == Filter)
            {
                index = filterIndex;
                break;
            }
        }

        int next = (index + direction % Filters.Count + Filters.Count) % Filters.Count;
        SelectFilter(Filters[next].Type);
    }

    private bool CanSelectFilter(InventoryFilterType type)
    {
        return AvailableFilters.Contains(type);
    }

    private static bool Matches(InventoryFilterType filter, InventoryFilterType type)
    {
        return filter == InventoryFilterType.All || type == filter;
    }

    private InventoryFilterViewModel GetFilter(InventoryFilterType type)
    {
        foreach (InventoryFilterViewModel filter in allFilters)
        {
            if (filter.Type == type)
            {
                return filter;
            }
        }

        throw new InvalidOperationException($"Inventory filter {type} is missing.");
    }

    private void CountItems()
    {
        foreach (InventoryFilterViewModel filter in allFilters)
        {
            int count = 0;

            foreach ((InventoryFilterType type, InventoryItemViewModel item) in allItems)
            {
                if (Matches(filter.Type, type))
                {
                    count += item.Count;
                }
            }

            filter.Count = count;
        }
    }

    private void ShowItems()
    {
        List<InventoryFilterViewModel> newFilters = [];
        ImmutableHashSet<InventoryFilterType>.Builder availableFilters = ImmutableHashSet.CreateBuilder<InventoryFilterType>();

        foreach (InventoryFilterViewModel filter in allFilters)
        {
            if (filter.Type == InventoryFilterType.All || filter.Count > 0)
            {
                newFilters.Add(filter);
                availableFilters.Add(filter.Type);
            }
        }

        foreach (InventoryFilterViewModel filter in newFilters)
        {
            filter.IsHotkeyVisible = newFilters.Count > 1;
        }

        List<InventoryItemViewModel> newItems = [];

        foreach ((InventoryFilterType type, InventoryItemViewModel item) in allItems)
        {
            if (Matches(Filter, type))
            {
                newItems.Add(item);
            }
        }

        AvailableFilters = availableFilters.ToImmutable();

        Synchronize(Filters, newFilters, filter => (int)filter.Type);
        Synchronize(Items, newItems, item => item.Index);
    }

    private static void Synchronize<TItem>(ObservableCollection<TItem> items, List<TItem> newItems, Func<TItem, int> keyFunc)
        where TItem : class
    {
        int itemIndex = 0;

        foreach (CollectionJoin.Item<TItem> item in CollectionJoin.Make(items, newItems, keyFunc))
        {
            if (item.Right is null)
            {
                items.RemoveAt(itemIndex);
            }
            else if (item.Left is null)
            {
                items.Insert(itemIndex, item.Right);
                itemIndex++;
            }
            else if (!Equals(item.Left, item.Right))
            {
                items[itemIndex] = item.Right;
                itemIndex++;
            }
            else
            {
                itemIndex++;
            }
        }
    }
}
