namespace Gallean.Client;

internal sealed record InventoryItemViewModel : IGroupDragSource, IDropTarget, IDetailsSource
{
    public InventoryItemViewModel(
        int index,
        WorldItemId itemId,
        int count,
        InventoryItemType type,
        AssetSpriteKey.ItemIcon? spriteKey,
        string name,
        string description,
        ItemDetailsViewModel details,
        InventoryViewModel inventory,
        bool isSelected = false)
    {
        Inventory = inventory;

        Index = index;
        ItemId = itemId;
        Count = count;
        Type = type;
        SpriteKey = spriteKey;
        Name = name;
        Description = description;
        Details = details;
        IsSelected = isSelected;
    }

    public InventoryViewModel Inventory { get; }
    public int Index { get; }
    public WorldItemId ItemId { get; }
    public int Count { get; }
    public InventoryItemType Type { get; }

    public InventorySlotReference Reference => new(Inventory, Index, 1);
    public InventorySlotReference GroupReference => new(Inventory, Index, Count);

    public AssetSpriteKey.ItemIcon? SpriteKey { get; }
    public string Name { get; }
    public string Description { get; }
    public ItemDetailsViewModel Details { get; }
    public bool IsSelected { get; }

    public DragPreview? DragPreview
    {
        get
        {
            if (SpriteKey is not null)
            {
                return new DragPreview(SpriteKey, DragPreviewType.Item);
            }
            else
            {
                return null;
            }
        }
    }

    IDragSourceReference IDragSource.DragReference => Reference;

    IDragSourceReference IGroupDragSource.GroupDragReference => GroupReference;

    IDragTargetReference IDropTarget.DropReference => Reference;

    object? IDetailsSource.DetailsContent => Details;

    public async Task InvokeAsync()
    {
        await Inventory.InvokeItemAsync(Reference);
    }

    public bool Equals(InventoryItemViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Inventory == other.Inventory &&
               Index == other.Index &&
               ItemId == other.ItemId &&
               Count == other.Count &&
               Type == other.Type &&
               SpriteKey == other.SpriteKey &&
               Name == other.Name &&
               Description == other.Description &&
               Details == other.Details &&
               IsSelected == other.IsSelected;
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(Inventory);
        hash.Add(Index);
        hash.Add(ItemId);
        hash.Add(Count);
        hash.Add(Type);
        hash.Add(SpriteKey);
        hash.Add(Name);
        hash.Add(Description);
        hash.Add(Details);
        hash.Add(IsSelected);

        return hash.ToHashCode();
    }
}
