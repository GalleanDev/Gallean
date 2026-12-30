using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class StackTabViewModel
    : ManagementTabViewModel, IUnitGridSelectionProvider, IInventoryTransferProvider, IInventoryProvider, IDragDropProvider, IDragDropHost
{
    public enum UnitActionType
    {
        Dismiss,
        LockType
    }

    private readonly WorldStackId stackId;
    private readonly UnitGridSelectionViewModel unitSelection;
    private WorldStack? currentStack;
    private WorldGetStackInfoCommand.Result stackInfo = new([], OccupiedLeadership: 0, TotalLeadership: 0);
    private ImmutableArray<WorldItemId> bagItemIds = [];

    public StackTabViewModel(
        GameModel gameModel,
        GameViewModel gameViewModel,
        ManagementScreenViewModel screen,
        WorldStackId stackId)
        : base(gameModel, gameViewModel)
    {
        Screen = screen;
        this.stackId = stackId;

        unitSelection = new UnitGridSelectionViewModel(gameModel, this);
        UnitGrid = new UnitGridViewModel(gameModel, unitSelection, isFacingLeft: false);
        Equipment = new LeaderEquipmentViewModel(gameModel);
        InventoryTransfer = new InventoryTransferViewModel(gameModel, this, this);
        DragDrop = new DragDropViewModel(gameModel, this);
        DropZones = [SpellDropZone, DismissDropZone];

        RegisterSnapshotGatedCommands(OpenSpellItemsCommand, DropBagCommand);

        RefreshView();
    }

    public ManagementScreenViewModel Screen { get; }

    public override string TabHeader => Tr("Party");
    public override bool FillsWindow => true;
    public override bool HasNavGutter => true;
    public override ResourceSetProjection ResourceProjection => ResourceSetProjection.All;

    public UnitGridViewModel UnitGrid { get; }
    public LeaderEquipmentViewModel Equipment { get; }
    public InventoryTransferViewModel InventoryTransfer { get; }
    public DragDropViewModel DragDrop { get; }
    public DropZoneViewModel GroundDropZone { get; } = new();
    public DropZoneViewModel SpellDropZone { get; } = new();
    public DropZoneViewModel DismissDropZone { get; } = new();
    public IReadOnlyList<DropZoneViewModel> DropZones { get; }
    public event Action<UnitGridSlotReference>? FocusSlotRequested;

    [ObservableProperty]
    public partial bool IsBagVisible { get; private set; }

    [ObservableProperty]
    public partial StackLeaderViewModel? Leader { get; private set; }

    [ObservableProperty]
    public partial string StackGridTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string StackLeadership { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial UnitActionType? TargetedAction { get; private set; }

    [ObservableProperty]
    public partial WorldItemId? TargetedItemId { get; private set; }

    [ObservableProperty]
    public partial WorldItemId? GiftItemId { get; private set; }

    [ObservableProperty]
    public partial string? TargetingPromptText { get; private set; }

    public bool IsTargeting => TargetedAction is not null || TargetedItemId is not null || GiftItemId is not null;

    partial void OnTargetedActionChanged(UnitActionType? value) => OnPropertyChanged(nameof(IsTargeting));

    partial void OnTargetedItemIdChanged(WorldItemId? value) => OnPropertyChanged(nameof(IsTargeting));

    partial void OnGiftItemIdChanged(WorldItemId? value) => OnPropertyChanged(nameof(IsTargeting));

    async Task IInventoryProvider.InvokeItemAsync(InventorySlotReference source)
    {
        if (currentStack is not null)
        {
            await InvokeItemAsync(currentStack, source);
        }
    }

    async Task IInventoryProvider.ReorderItemsAsync(InventoryViewModel inventory, ImmutableArray<WorldItemId> itemIds)
    {
        if (inventory == InventoryTransfer.OtherInventory)
        {
            bagItemIds = itemIds;
        }
        else if (currentStack is not null)
        {
            await TryDispatchWorldActionAsync(new WorldReorderInventoryCommand(new WorldUnitGroup.Stack(currentStack.Id), [.. itemIds, .. bagItemIds]));
        }
    }

    async Task<bool> IInventoryTransferProvider.TransferItemAsync(WorldItemId itemId, InventoryTransferDirection direction)
    {
        bagItemIds = direction switch
        {
            InventoryTransferDirection.ToOther => bagItemIds.Add(itemId),
            InventoryTransferDirection.FromOther => bagItemIds.Remove(itemId)
        };

        return true;
    }

    void IInventoryTransferProvider.OnItemTransferred()
    {
        RefreshView();
    }

    async Task IDragDropProvider.DropAsync(IDragSourceReference source, IDragTargetReference target)
    {
        if (currentStack is null)
        {
            return;
        }

        switch (source, target)
        {
            case (UnitGridSlotReference sourceSlot, UnitGridSlotReference targetSlot):
                await unitSelection.DropUnitAsync(sourceSlot, targetSlot);
                break;

            case (UnitGridSlotReference sourceSlot, DropZoneReference zone) when zone.Zone == DismissDropZone:
                await DisbandAsync(currentStack, sourceSlot.Position);
                break;

            case (IItemDragSourceReference itemSource, _):
                await DropItemAsync(currentStack, itemSource, target);
                break;
        }
    }

    void IDragDropProvider.OnDragChanged()
    {
        RefreshView();
    }

    private async Task InvokeItemAsync(WorldStack stack, InventorySlotReference sourceSlot)
    {
        WorldItem? item = sourceSlot.Inventory.GetItem(sourceSlot.Index);

        if (item is not null)
        {
            ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

            if (definition.Effect is SpellItemEffect)
            {
                await UseSpellItemAsync(stack, item);

                RefreshView();
            }
        }
    }

    private async Task DropItemAsync(WorldStack stack, IItemDragSourceReference source, IDragTargetReference target)
    {
        WorldItem? item = GetItemAt(stack, source);

        if (item is null)
        {
            return;
        }

        switch (source, target)
        {
            case (_, LeaderEquipmentSlotReference targetSlot) when !source.Equals(targetSlot):
                await TryDispatchWorldActionAsync(new WorldEquipItemCommand(stack.Id, item.Id, targetSlot.Slot));
                break;

            case (_, UnitGridSlotReference targetSlot):
                await UseItemOnUnitAsync(stack, item, targetSlot.Position);
                break;

            case (LeaderEquipmentSlotReference sourceSlot, InventoryReference targetInventory) when targetInventory.Inventory == InventoryTransfer.Inventory:
                await TryDispatchWorldActionAsync(new WorldUnequipItemCommand(stack.Id, sourceSlot.Slot));
                break;

            case (LeaderEquipmentSlotReference sourceSlot, InventorySlotReference targetSlot) when targetSlot.Inventory == InventoryTransfer.Inventory:
                await TryDispatchWorldActionAsync(new WorldUnequipItemCommand(stack.Id, sourceSlot.Slot));
                break;

            case (LeaderEquipmentSlotReference sourceSlot, InventoryReference targetInventory) when targetInventory.Inventory == InventoryTransfer.OtherInventory:
                await UnequipItemToBagAsync(stack, sourceSlot, item);
                break;

            case (LeaderEquipmentSlotReference sourceSlot, InventorySlotReference targetSlot) when targetSlot.Inventory == InventoryTransfer.OtherInventory:
                await UnequipItemToBagAsync(stack, sourceSlot, item);
                break;

            case (InventorySlotReference sourceSlot, InventoryReference targetInventory):
                await InventoryTransfer.DropItemAsync(sourceSlot, targetInventory);
                break;

            case (InventorySlotReference sourceSlot, InventorySlotReference targetSlot):
                await InventoryTransfer.DropItemAsync(sourceSlot, targetSlot);
                break;

            case (InventorySlotReference sourceSlot, DropZoneReference zone) when zone.Zone == GroundDropZone:
                await InventoryTransfer.TransferItemAsync(sourceSlot);
                break;

            case (_, DropZoneReference zone) when zone.Zone == SpellDropZone:
                await UseSpellItemAsync(stack, item);
                break;
        }

        RefreshView();
    }

    private async Task UnequipItemToBagAsync(WorldStack stack, LeaderEquipmentSlotReference source, WorldItem item)
    {
        if (await TryDispatchWorldActionAsync(new WorldUnequipItemCommand(stack.Id, source.Slot)))
        {
            bagItemIds = bagItemIds.Add(item.Id);
        }
    }

    public async Task EquipItemAsync(InventorySlotReference source)
    {
        if (currentStack is null)
        {
            return;
        }

        WorldItem? item = source.Inventory.GetItem(source.Index);

        if (item is null)
        {
            return;
        }

        List<LeaderEquipmentSlot> emptySlots = [];
        List<LeaderEquipmentSlot> occupiedSlots = [];

        foreach (LeaderEquipmentSlot slot in Enum.GetValues<LeaderEquipmentSlot>())
        {
            WorldEquipItemCommand command = new(currentStack.Id, item.Id, slot);
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

            if (commandResult.Error is not WorldCommandError.ItemSlotMismatch)
            {
                if (currentStack.Equipment[slot] is null)
                {
                    emptySlots.Add(slot);
                }
                else
                {
                    occupiedSlots.Add(slot);
                }
            }
        }

        List<LeaderEquipmentSlot> slots = [.. emptySlots, .. occupiedSlots];

        if (slots.Count > 0)
        {
            WorldEquipItemCommand command = new(currentStack.Id, item.Id, slots[0]);
            await TryDispatchWorldActionAsync(command);
            RefreshView();
        }
    }

    public async Task UnequipItemAsync(LeaderEquipmentSlotReference source)
    {
        if (currentStack?.Equipment[source.Slot] != null)
        {
            await TryDispatchWorldActionAsync(new WorldUnequipItemCommand(currentStack.Id, source.Slot));
            RefreshView();
        }
    }

    private async Task UseItemOnUnitAsync(WorldStack stack, WorldItem item, GridPosition position)
    {
        WorldUnit? unit = stack.Units[position];

        if (unit is not null)
        {
            await UseItemAsync(stack.Id, item, new WorldItemTarget.Unit(new WorldUnitGroup.Stack(stack.Id), unit.Id));
        }
    }

    private async Task UseItemAsync(WorldStackId stackId, WorldItem item, WorldItemTarget target)
    {
        if (await TryDispatchWorldActionAsync(new WorldUseItemCommand(new WorldUnitGroup.Stack(stackId), item.Id, target)))
        {
            ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

            Game.PlaySound(ItemSoundResolver.ResolveWorld(definition.Category, GameModel.ModId));
        }
    }

    internal void BeginUseItem(WorldItemId itemId)
    {
        if (currentStack is null)
        {
            return;
        }

        TargetedAction = null;
        TargetedItemId = itemId;
        RefreshView();
    }

    internal void SelectInventoryItem(WorldItemId itemId)
    {
        if (currentStack is null)
        {
            return;
        }

        if (TargetedItemId == itemId || GiftItemId == itemId)
        {
            CancelTargeting();
            return;
        }

        TargetedAction = null;
        TargetedItemId = null;
        GiftItemId = null;
        unitSelection.ClearSelection();

        bool useOnUnit = CanUseItemOnUnit(itemId);
        bool giveToLeader = Enum.GetValues<LeaderEquipmentSlot>().Any(slot => CanEquipItemInSlot(itemId, slot));

        if (!useOnUnit && !giveToLeader)
        {
            RefreshView();
            return;
        }

        GiftItemId = giveToLeader ? itemId : null;

        if (useOnUnit)
        {
            BeginUseItem(itemId);
            return;
        }

        RefreshView();
    }

    internal bool CanGiveSelectedItem(LeaderEquipmentSlot slot)
    {
        return GiftItemId is { } itemId &&
               currentStack is { } stack &&
               FindStackItem(stack, itemId) is { } item &&
               !GameModel.World.DryRunCommand(new WorldEquipItemCommand(stack.Id, item.Id, slot)).Failed;
    }

    internal async Task GiveSelectedItemAsync(LeaderEquipmentSlot slot)
    {
        if (GiftItemId is not { } itemId || !CanGiveSelectedItem(slot))
        {
            return;
        }

        GiftItemId = null;
        TargetedItemId = null;
        await EquipItemInSlotAsync(itemId, slot);
    }

    internal bool CanUseItemOnUnit(WorldItemId itemId)
    {
        return !IsTargeting &&
               currentStack is { } stack &&
               FindStackItem(stack, itemId) is { } item &&
               BuildUseItemHighlight(stack, item).Count > 0;
    }

    internal bool CanEquipItemInSlot(WorldItemId itemId, LeaderEquipmentSlot slot)
    {
        return !IsTargeting &&
               currentStack is { } stack &&
               FindStackItem(stack, itemId) is { } item &&
               !GameModel.World.DryRunCommand(new WorldEquipItemCommand(stack.Id, item.Id, slot)).Failed;
    }

    internal async Task EquipItemInSlotAsync(WorldItemId itemId, LeaderEquipmentSlot slot)
    {
        if (currentStack is not { } stack ||
            FindStackItem(stack, itemId) is not { } item)
        {
            return;
        }

        await TryDispatchWorldActionAsync(new WorldEquipItemCommand(stack.Id, item.Id, slot));
        RefreshView();
    }

    private static WorldItem? FindStackItem(WorldStack stack, WorldItemId itemId)
    {
        return stack.Inventory.Items.FirstOrDefault(item => item.Id == itemId);
    }

    private bool CanDropOnGround(WorldStack stack)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldFortification? fortification = plan.GetFortificationAt(stack.Position);

        return Game.RootScreen is WorldScreenViewModel && fortification is null;
    }

    private ImmutableArray<WorldItem> ResolveBagItems(WorldStack stack)
    {
        ImmutableArray<WorldItem>.Builder items = ImmutableArray.CreateBuilder<WorldItem>();

        if (CanDropOnGround(stack))
        {
            foreach (WorldItemId itemId in bagItemIds)
            {
                foreach (WorldItem item in stack.Inventory.Items)
                {
                    if (item.Id == itemId)
                    {
                        items.Add(item);
                    }
                }
            }
        }

        return items.ToImmutable();
    }

    private async Task UseSpellItemAsync(WorldStack stack, WorldItem item)
    {
        WorldUseItemCommand command = new(new WorldUnitGroup.Stack(stack.Id), item.Id, Target: null);
        WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

        if (commandResult.Error is WorldCommandError.SpellTargetInvalid)
        {
            if (Game.RootScreen is WorldScreenViewModel world)
            {
                Screen.Close();
                world.SelectAction(new WorldCursorAction.UseItem(stack.Id, item.Id));
            }
        }
        else if (await TryDispatchWorldActionAsync(command))
        {
            ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

            Game.PlaySound(ItemSoundResolver.ResolveWorld(definition.Category, GameModel.ModId));
            Screen.Close();
        }
    }

    private static WorldItem? GetItemAt(WorldStack stack, IItemDragSourceReference source)
    {
        return source switch
        {
            InventorySlotReference inventorySlot =>
                inventorySlot.Inventory.GetItem(inventorySlot.Index),
            LeaderEquipmentSlotReference equipmentSlot =>
                stack.Equipment[equipmentSlot.Slot],
            _ => null
        };
    }

    async Task<bool> IUnitGridSelectionProvider.MoveUnitAsync(UnitGridSlotReference source, UnitGridSlotReference target)
    {
        if (currentStack is null)
        {
            return false;
        }

        WorldUnit? unit = currentStack.Units[source.Position];

        if (unit is null)
        {
            return false;
        }

        WorldRepositionUnitCommand command = new(new WorldUnitGroup.Stack(currentStack.Id), unit.Id, target.Position);
        return await TryDispatchWorldActionAsync(command);
    }

    async Task<bool> IUnitGridSelectionProvider.TryInvokeUnitSlotAsync(UnitGridSlotReference target)
    {
        if (TargetedAction is not null)
        {
            if (currentStack is not null)
            {
                await ApplyTargetedActionAsync(TargetedAction.Value, currentStack, target.Position);
            }

            return true;
        }

        if (TargetedItemId is { } itemId)
        {
            if (currentStack is not null &&
                FindStackItem(currentStack, itemId) is { } item &&
                BuildUseItemHighlight(currentStack, item).Contains(target.Position))
            {
                await UseItemOnUnitAsync(currentStack, item, target.Position);
                TargetedItemId = null;
                GiftItemId = null;
                RefreshView();
            }

            return true;
        }

        if (GiftItemId is not null)
        {
            return true;
        }

        if (unitSelection.Selected is { } source)
        {
            if (source == target)
            {
                ClearSelection();
            }
            else
            {
                await MoveSelectedUnitAsync(source, target);
            }

            return true;
        }

        return false;
    }

    async Task IUnitGridSelectionProvider.InvokeEmptySlotAsync(UnitGridSlotReference target)
    {
        if (TargetedAction is not null || TargetedItemId is not null)
        {
            CancelTargeting();
        }
        else if (unitSelection.Selected is { } source)
        {
            await MoveSelectedUnitAsync(source, target);
        }
    }

    private async Task MoveSelectedUnitAsync(UnitGridSlotReference source, UnitGridSlotReference target)
    {
        WorldUnitId? movedUnitId = currentStack?.Units[source.Position]?.Id;

        if (await ((IUnitGridSelectionProvider)this).MoveUnitAsync(source, target))
        {
            unitSelection.ClearSelection();
            RefreshView();

            UnitGridSlotReference focusTarget = FindUnitSlot(movedUnitId) ?? target;
            FocusSlotRequested?.Invoke(focusTarget);
        }
    }

    private UnitGridSlotReference? FindUnitSlot(WorldUnitId? unitId)
    {
        if (unitId is null)
        {
            return null;
        }

        foreach (UnitGridSlotViewModel slot in UnitGrid.Slots)
        {
            if (slot.IsVisible && slot.UnitId == unitId)
            {
                return slot.Reference;
            }
        }

        return null;
    }

    internal UnitGridSlotReference? GetInitialFocusSlot()
    {
        if (currentStack is null)
        {
            return null;
        }

        foreach ((WorldUnit unit, GridPosition _) in currentStack.Units.GetUnits())
        {
            if (GameModel.Definitions.GetUnit(unit.DefinitionId).Leadership is > 0 &&
                UnitGrid.Slots.FirstOrDefault(slot => slot.UnitId == unit.Id && slot.IsVisible) is { } leaderSlot)
            {
                return leaderSlot.Reference;
            }
        }

        return UnitGrid.Slots.FirstOrDefault(slot => slot.UnitId is not null && slot.IsVisible)?.Reference;
    }

    internal bool CanExecuteUnitMenuAction(UnitActionType type, UnitGridSlotReference target, WorldUnitId unitId)
    {
        return TargetedAction is null &&
               currentStack?.Units[target.Position] is { } unit &&
               unit.Id == unitId &&
               IsActionTarget(type, unit);
    }

    internal async Task<bool> TryExecuteUnitMenuActionAsync(UnitActionType type, UnitGridSlotReference target, WorldUnitId unitId)
    {
        if (!CanExecuteUnitMenuAction(type, target, unitId) || currentStack is null)
        {
            return false;
        }

        await ApplyTargetedActionAsync(type, currentStack, target.Position);
        return true;
    }

    void IUnitGridSelectionProvider.OnUnitSelectionChanged()
    {
        RefreshView();
    }

    void IUnitGridSelectionProvider.OnUnitMoved()
    {
        RefreshView();
    }

    private void RefreshView()
    {
        if (!WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack) || stack.OwnerId != ViewPlayerId)
        {
            Screen.Close();

            return;
        }

        ShowStack(stack);
    }

    private void ShowStack(WorldStack stack)
    {
        currentStack = stack;
        stackInfo = ResolveStackInfo(stack);

        IDragSourceReference? dragged = DragDrop.Dragged;

        UnitGrid.Update(stack.Units, showsPurchaseHints: false, highlight: BuildUnitHighlight(stack, dragged));

        if (TargetedAction is not null)
        {
            TargetingPromptText = FormatTargetingPrompt(TargetedAction.Value);
        }
        else if (TargetedItemId is { } itemId)
        {
            string? usePrompt = FormatItemTargetingPrompt(stack, itemId);
            string? giftPrompt = GiftItemId == itemId ? FormatGiftPrompt(stack, itemId) : null;
            TargetingPromptText = usePrompt is null ? giftPrompt
                : giftPrompt is null ? usePrompt
                : $"{usePrompt}\n{giftPrompt}";
        }
        else if (GiftItemId is { } giftId)
        {
            TargetingPromptText = FormatGiftPrompt(stack, giftId);
        }
        else
        {
            TargetingPromptText = null;
        }

        ImmutableArray<WorldItem> bagItems = ResolveBagItems(stack);

        bagItemIds = [.. bagItems.Select(item => item.Id)];
        IsBagVisible = !bagItems.IsEmpty;

        InventoryTransfer.Update(
            new WorldInventory(stack.Inventory.Items.RemoveRange(bagItems)),
            new WorldInventory(bagItems),
            WorldState.Players[ViewPlayerId].Resources,
            BuildTransferHighlight(stack, dragged),
            GiftItemId ?? TargetedItemId);

        StackLeaderViewModel leader = StackLeaderViewModel.Create(
            Screen, stack, stackInfo, WorldState.Players[stack.OwnerId], GameModel.Definitions, GameModel.Texts, GameModel.Stats);

        Leader = leader;
        StackGridTitle = Tr("{0}'s party", leader.Title);
        StackLeadership = FormatStackLeadership(stackInfo);

        Equipment.Update(stack, WorldState.Players[ViewPlayerId].Resources, BuildEquipmentHighlight(stack, dragged));

        UpdateDropZones(stack, dragged);
        UpdateDismissDropZone(stack, dragged);

        OpenSpellItemsCommand.NotifyCanExecuteChanged();
        DropBagCommand.NotifyCanExecuteChanged();
    }

    private WorldGetStackInfoCommand.Result ResolveStackInfo(WorldStack stack)
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetStackInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetStackInfoCommand(stack.Id));

        if (commandResult.Failed)
        {
            return new WorldGetStackInfoCommand.Result([], OccupiedLeadership: 0, TotalLeadership: 0);
        }
        else
        {
            return commandResult.Data;
        }
    }

    private static string FormatStackLeadership(WorldGetStackInfoCommand.Result info)
    {
        return $"{info.OccupiedLeadership} / {info.TotalLeadership}";
    }

    private static WorldUnitActionInfo? FindStackUnit(WorldGetStackInfoCommand.Result info, WorldUnitId unitId)
    {
        foreach (WorldUnitActionInfo unit in info.Units)
        {
            if (unit.UnitId == unitId)
            {
                return unit;
            }
        }

        return null;
    }

    private IReadOnlySet<GridPosition> BuildUnitHighlight(WorldStack stack, IDragSourceReference? dragged)
    {
        return dragged switch
        {
            UnitGridSlotReference source => BuildMoveHighlight(stack, source),
            IItemDragSourceReference source => BuildUseItemHighlight(stack, GetItemAt(stack, source)),
            null when TargetedAction is not null => BuildTargetHighlight(stack, TargetedAction.Value),
            null when TargetedItemId is { } itemId => BuildUseItemHighlight(stack, FindStackItem(stack, itemId)),
            null when unitSelection.Selected is { } selected => BuildMoveHighlight(stack, selected),
            _ => new HashSet<GridPosition>()
        };
    }

    private IReadOnlySet<GridPosition> BuildMoveHighlight(WorldStack stack, UnitGridSlotReference source)
    {
        HashSet<GridPosition> positions = [];
        WorldUnit? unit = stack.Units[source.Position];

        if (unit is null)
        {
            return positions;
        }

        foreach (GridPosition position in GridPosition.All)
        {
            WorldRepositionUnitCommand command = new(new WorldUnitGroup.Stack(stack.Id), unit.Id, position);
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

            if (position != source.Position && !commandResult.Failed)
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    private IReadOnlySet<GridPosition> BuildTargetHighlight(WorldStack stack, UnitActionType type)
    {
        HashSet<GridPosition> positions = [];

        foreach ((WorldUnit unit, GridPosition position) in stack.Units.GetUnits())
        {
            if (IsActionTarget(type, unit))
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    private IReadOnlySet<GridPosition> BuildUseItemHighlight(WorldStack stack, WorldItem? item)
    {
        HashSet<GridPosition> positions = [];

        if (item is null)
        {
            return positions;
        }

        foreach ((WorldUnit unit, GridPosition position) in stack.Units.GetUnits())
        {
            WorldUseItemCommand command = new(new WorldUnitGroup.Stack(stack.Id), item.Id, new WorldItemTarget.Unit(new WorldUnitGroup.Stack(stack.Id), unit.Id));
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

            if (!commandResult.Failed)
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    private IReadOnlySet<LeaderEquipmentSlot> BuildEquipmentHighlight(WorldStack stack, IDragSourceReference? dragged)
    {
        HashSet<LeaderEquipmentSlot> slots = [];

        WorldItem? item = dragged is IItemDragSourceReference source
            ? GetItemAt(stack, source)
            : GiftItemId is { } giftId
                ? FindStackItem(stack, giftId)
                : null;

        if (item is null)
        {
            return slots;
        }

        foreach (LeaderEquipmentSlot slot in Enum.GetValues<LeaderEquipmentSlot>())
        {
            WorldEquipItemCommand command = new(stack.Id, item.Id, slot);
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

            if (!commandResult.Failed)
            {
                slots.Add(slot);
            }
        }

        return slots;
    }

    private InventoryTransferDirection? BuildTransferHighlight(WorldStack stack, IDragSourceReference? dragged)
    {
        if (dragged is LeaderEquipmentSlotReference equipmentSlot)
        {
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(new WorldUnequipItemCommand(stack.Id, equipmentSlot.Slot));

            if (!commandResult.Failed)
            {
                return InventoryTransferDirection.FromOther;
            }
        }
        else if (dragged is InventorySlotReference inventorySlot && IsBagVisible)
        {
            return InventoryTransfer.GetTransferDirection(inventorySlot);
        }

        return null;
    }

    private void UpdateDismissDropZone(WorldStack stack, IDragSourceReference? dragged)
    {
        WorldUnit? unit = null;

        if (dragged is UnitGridSlotReference source)
        {
            unit = stack.Units[source.Position];
        }

        if (unit is not null && IsActionTarget(UnitActionType.Dismiss, unit))
        {
            DismissDropZone.Show(Tr("Dismiss {0}", UnitNameResolver.Resolve(unit, GameModel.Definitions, GameModel.Texts)));
        }
        else
        {
            DismissDropZone.Hide();
        }
    }

    private void UpdateDropZones(WorldStack stack, IDragSourceReference? dragged)
    {
        WorldItem? item = null;

        if (dragged is IItemDragSourceReference source)
        {
            item = GetItemAt(stack, source);
        }

        if (item is null)
        {
            GroundDropZone.Hide();
            SpellDropZone.Hide();

            return;
        }

        ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);
        string name = GameModel.Texts.GetGlobalText(definition.NameTextId).Text;

        if (dragged is InventorySlotReference sourceSlot && !IsBagVisible && CanDropOnGround(stack))
        {
            ImmutableArray<WorldItem> items = sourceSlot.Inventory.GetItems(sourceSlot.Index, sourceSlot.Count);

            if (items.Length > 1)
            {
                GroundDropZone.Show(Tr("Drop {0} ({1})", name, items.Length));
            }
            else
            {
                GroundDropZone.Show(Tr("Drop {0}", name));
            }
        }
        else
        {
            GroundDropZone.Hide();
        }

        if (definition.Effect is SpellItemEffect && CanUseItem(stack, item))
        {
            SpellDropZone.Show(Tr("Use {0}", name));
        }
        else
        {
            SpellDropZone.Hide();
        }
    }

    private bool CanUseItem(WorldStack stack, WorldItem item)
    {
        WorldUseItemCommand command = new(new WorldUnitGroup.Stack(stack.Id), item.Id, null);
        WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

        return commandResult.Error is not (WorldCommandError.MissingLeaderAbility or WorldCommandError.LeaderDead);
    }

    [RelayCommand]
    private void Dismiss()
    {
        BeginTargeting(UnitActionType.Dismiss);
    }

    [RelayCommand]
    private void LockType()
    {
        BeginTargeting(UnitActionType.LockType);
    }

    private void BeginTargeting(UnitActionType type)
    {
        if (HasActionTarget(type))
        {
            TargetedAction = type;
            RefreshView();
        }
        else
        {
            IconMoniker icon = type switch
            {
                UnitActionType.Dismiss => IconMoniker.Delete,
                UnitActionType.LockType => IconMoniker.Locked
            };

            string caption = type switch
            {
                UnitActionType.Dismiss => Tr("No units can be dismissed"),
                UnitActionType.LockType => Tr("No units can have their type locked")
            };

            string? details = null;

            foreach (WorldUnitActionInfo unit in stackInfo.Units)
            {
                WorldCommandError? unitError = GetActionError(type, unit);

                if (unitError is WorldCommandError.LeaderDead)
                {
                    details = WorldCommandErrorFormatter.Format(unitError.Value);

                    break;
                }
            }

            Game.ShowInfo(icon, caption, details);
        }
    }

    public override bool TryCancel()
    {
        if (IsTargeting)
        {
            CancelTargeting();

            return true;
        }
        else if (unitSelection.Selected is not null)
        {
            ClearSelection();

            return true;
        }
        else
        {
            return false;
        }
    }

    [RelayCommand]
    private void CancelTargeting()
    {
        TargetedAction = null;
        TargetedItemId = null;
        GiftItemId = null;
        RefreshView();
    }

    protected override void OnSelectionChanged(bool isSelected)
    {
        if (!isSelected && (IsTargeting || unitSelection.Selected is not null))
        {
            TargetedAction = null;
            TargetedItemId = null;
            GiftItemId = null;
            unitSelection.ClearSelection();
            RefreshView();
        }
    }

    private static string FormatTargetingPrompt(UnitActionType type)
    {
        return type switch
        {
            UnitActionType.Dismiss => Tr("Select a unit to dismiss it."),
            UnitActionType.LockType => Tr("Select a unit to lock its type.")
        };
    }

    private string? FormatItemTargetingPrompt(WorldStack stack, WorldItemId itemId)
    {
        if (FindStackItem(stack, itemId) is not { } item)
        {
            return null;
        }

        ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);
        string name = GameModel.Texts.GetGlobalText(definition.NameTextId).Text;

        return Tr("Select a unit to use {0} on.", name);
    }

    private string? FormatGiftPrompt(WorldStack stack, WorldItemId itemId)
    {
        if (FindStackItem(stack, itemId) is not { } item)
        {
            return null;
        }

        ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);
        string name = GameModel.Texts.GetGlobalText(definition.NameTextId).Text;

        return Tr("Hand to leader: {0}", name);
    }

    private bool HasActionTarget(UnitActionType type)
    {
        foreach (WorldUnitActionInfo unit in stackInfo.Units)
        {
            if (GetActionError(type, unit) is null)
            {
                return true;
            }
        }

        return false;
    }

    private static WorldCommandError? GetActionError(UnitActionType type, WorldUnitActionInfo unit)
    {
        return type switch
        {
            UnitActionType.Dismiss => unit.DisbandError,
            UnitActionType.LockType => unit.LockTypeError
        };
    }

    private async Task ApplyTargetedActionAsync(UnitActionType type, WorldStack stack, GridPosition position)
    {
        Task action = type switch
        {
            UnitActionType.Dismiss => DisbandAsync(stack, position),
            UnitActionType.LockType => LockTypeAsync(stack, position)
        };

        await action;
    }

    private bool IsActionTarget(UnitActionType type, WorldUnit unit)
    {
        WorldUnitActionInfo? unitInfo = FindStackUnit(stackInfo, unit.Id);

        return unitInfo is not null && GetActionError(type, unitInfo) is null;
    }

    private async Task LockTypeAsync(WorldStack stack, GridPosition position)
    {
        WorldUnit? unit = stack.Units[position];

        if (unit is not null)
        {
            WorldLockUnitTypeCommand command = new(new WorldUnitGroup.Stack(stack.Id), unit.Id);

            if (IsActionTarget(UnitActionType.LockType, unit))
            {
                Game.OpenScreen(new ConfirmPromptViewModel(
                    TrSpans("Lock unit type"),
                    TrSpans("Lock the type of {0:b}? It will never upgrade to another type and will gain levels instead. This cannot be undone.", UnitNameResolver.Resolve(unit, GameModel.Definitions, GameModel.Texts)),
                    Tr("Lock"),
                    ConfirmPromptType.Danger,
                    () => DispatchLockTypeAsync(command)));
            }
            else
            {
                await DispatchLockTypeAsync(command);
            }
        }
    }

    private async Task DispatchLockTypeAsync(WorldLockUnitTypeCommand command)
    {
        await TryDispatchWorldActionAsync(command);
        RefreshView();
    }

    private async Task DisbandAsync(WorldStack stack, GridPosition position)
    {
        WorldUnit? unit = stack.Units[position];

        if (unit is not null)
        {
            WorldDisbandUnitCommand command = new(new WorldUnitGroup.Stack(stack.Id), unit.Id);

            if (IsActionTarget(UnitActionType.Dismiss, unit))
            {
                Game.OpenScreen(new ConfirmPromptViewModel(
                    TrSpans("Dismiss unit"),
                    TrSpans("Are you sure you want to dismiss {0:b}?", UnitNameResolver.Resolve(unit, GameModel.Definitions, GameModel.Texts)),
                    Tr("Dismiss"),
                    ConfirmPromptType.Danger,
                    () => DispatchDisbandAsync(command)));
            }
            else
            {
                await DispatchDisbandAsync(command);
            }
        }
    }

    private async Task DispatchDisbandAsync(WorldDisbandUnitCommand command)
    {
        if (await TryDispatchWorldActionAsync(command))
        {
            unitSelection.ClearSelection();
        }

        RefreshView();
    }

    [RelayCommand(CanExecute = nameof(CanOpenSpellItems))]
    private void OpenSpellItems()
    {
        if (currentStack is not null)
        {
            WorldStack stack = currentStack;

            Game.OpenScreen(new SpellItemsViewModel(GameModel, Game, stack.Id, item => UseSpellItemAsync(stack, item)));
        }
    }

    private bool CanOpenSpellItems()
    {
        return currentStack is not null && HasSpellItems(currentStack);
    }

    private bool HasSpellItems(WorldStack stack)
    {
        foreach (WorldItem item in stack.Equipment.Items.Values.Concat(stack.Inventory.Items))
        {
            ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

            if (definition.Effect is SpellItemEffect)
            {
                return true;
            }
        }

        return false;
    }

    [RelayCommand(CanExecute = nameof(CanDropBag))]
    private void DropBag()
    {
        if (currentStack is not null && Game.RootScreen is WorldScreenViewModel world)
        {
            WorldCursorAction.DropItems action = new(currentStack.Id, bagItemIds);

            Screen.Close();
            world.SelectAction(action);
        }
    }

    private bool CanDropBag()
    {
        return IsBagVisible;
    }

    [RelayCommand]
    private void ClearSelection()
    {
        unitSelection.ClearSelection();
        RefreshView();
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        RefreshView();
    }
}
