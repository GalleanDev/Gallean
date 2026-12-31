using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class ExchangeTabViewModel
    : ManagementTabViewModel, IUnitGridSelectionProvider, IInventoryTransferProvider, IInventoryProvider, IDragDropProvider, IDragDropHost
{
    private readonly WorldStackId stackId;
    private readonly UnitGridSelectionViewModel unitSelection;
    private WorldStack? stack;
    private WorldGetStackInfoCommand.Result stackInfo = new([], OccupiedLeadership: 0, TotalLeadership: 0);
    private readonly WorldStackId otherStackId;
    private WorldStack? otherStack;
    private WorldGetStackInfoCommand.Result otherStackInfo = new([], OccupiedLeadership: 0, TotalLeadership: 0);

    public ExchangeTabViewModel(GameModel gameModel, GameViewModel gameViewModel, ManagementScreenViewModel screen, WorldStackId stackId, WorldStackId otherStackId)
        : base(gameModel, gameViewModel)
    {
        Screen = screen;
        this.stackId = stackId;
        this.otherStackId = otherStackId;

        unitSelection = new UnitGridSelectionViewModel(gameModel, this);
        StackGrid = new UnitGridViewModel(gameModel, unitSelection, isFacingLeft: false);
        OtherStackGrid = new UnitGridViewModel(gameModel, unitSelection, isFacingLeft: true);
        Equipment = new LeaderEquipmentViewModel(gameModel);
        OtherEquipment = new LeaderEquipmentViewModel(gameModel);
        InventoryTransfer = new InventoryTransferViewModel(gameModel, this, this);
        DragDrop = new DragDropViewModel(gameModel, this);
        DropZones = [DismissDropZone];

        RefreshView();

        RegisterSnapshotGatedCommands(TransferAllCommand);
    }

    public ManagementScreenViewModel Screen { get; }

    public override bool FillsWindow => true;
    public override bool HasNavGutter => true;
    public override ResourceSetProjection ResourceProjection => ResourceSetProjection.Gold;

    public override string TabHeader => Tr("Exchange");

    public UnitGridViewModel StackGrid { get; }
    public UnitGridViewModel OtherStackGrid { get; }
    public LeaderEquipmentViewModel Equipment { get; }
    public LeaderEquipmentViewModel OtherEquipment { get; }
    public InventoryTransferViewModel InventoryTransfer { get; }
    public DragDropViewModel DragDrop { get; }
    public DropZoneViewModel DismissDropZone { get; } = new();
    public IReadOnlyList<DropZoneViewModel> DropZones { get; }

    [ObservableProperty]
    public partial bool IsEquipmentVisible { get; private set; }

    [ObservableProperty]
    public partial StackLeaderViewModel? Leader { get; private set; }

    [ObservableProperty]
    public partial StackLeaderViewModel? OtherLeader { get; private set; }

    [ObservableProperty]
    public partial string StackGridTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string StackLeadership { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string OtherStackGridTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string OtherStackLeadership { get; private set; } = string.Empty;

    void IInventoryTransferProvider.OnItemTransferred()
    {
        RefreshView();
    }

    async Task<bool> IInventoryTransferProvider.TransferItemAsync(WorldItemId itemId, InventoryTransferDirection direction)
    {
        return await TryDispatchWorldActionAsync(BuildTransferCommand(itemId, direction));
    }

    async Task IInventoryProvider.ReorderItemsAsync(InventoryViewModel inventory, ImmutableArray<WorldItemId> itemIds)
    {
        WorldUnitGroup? group = ResolveInventoryGroup(inventory);

        if (group is not null)
        {
            await TryDispatchWorldActionAsync(new WorldReorderInventoryCommand(group, itemIds));
        }
    }

    async Task IDragDropProvider.DropAsync(IDragSourceReference source, IDragTargetReference target)
    {
        switch (source, target)
        {
            case (UnitGridSlotReference sourceSlot, UnitGridSlotReference targetSlot):
                await unitSelection.DropUnitAsync(sourceSlot, targetSlot);
                break;

            case (InventorySlotReference sourceSlot, InventoryReference targetInventory):
                await InventoryTransfer.DropItemAsync(sourceSlot, targetInventory);
                break;

            case (InventorySlotReference sourceSlot, InventorySlotReference targetSlot):
                await InventoryTransfer.DropItemAsync(sourceSlot, targetSlot);
                break;

            case (InventorySlotReference sourceSlot, UnitGridSlotReference targetSlot):
                await UseItemAsync(sourceSlot, targetSlot);
                break;

            case (IItemDragSourceReference itemSource, LeaderEquipmentSlotReference targetSlot) when !itemSource.Equals(targetSlot):
                await EquipItemAsync(itemSource, targetSlot);
                break;

            case (LeaderEquipmentSlotReference sourceSlot, InventoryReference targetInventory):
                await UnequipItemAsync(sourceSlot, targetInventory.Inventory);
                break;

            case (LeaderEquipmentSlotReference sourceSlot, InventorySlotReference targetSlot):
                await UnequipItemAsync(sourceSlot, targetSlot.Inventory);
                break;

            case (UnitGridSlotReference sourceSlot, DropZoneReference zone) when zone.Zone == DismissDropZone:
                ConfirmDisband(sourceSlot);
                break;
        }
    }

    void IDragDropProvider.OnDragChanged()
    {
        RefreshView();
    }

    void IUnitGridSelectionProvider.OnUnitSelectionChanged()
    {
        RefreshView();
    }

    void IUnitGridSelectionProvider.OnUnitMoved()
    {
        RefreshView();
    }

    async Task<bool> IUnitGridSelectionProvider.MoveUnitAsync(UnitGridSlotReference source, UnitGridSlotReference target)
    {
        WorldStack? sourceStack = ResolveStack(source.Grid);
        WorldUnit? unit = sourceStack?.Units[source.Position];

        if (unit is not null)
        {
            return await TryDispatchWorldActionAsync(BuildMove(unit, source, target));
        }
        else
        {
            return false;
        }
    }

    private void ConfirmDisband(UnitGridSlotReference slot)
    {
        WorldStack? slotStack = ResolveStack(slot.Grid);
        WorldUnit? unit = slotStack?.Units[slot.Position];

        if (slotStack is not null && unit is not null)
        {
            WorldDisbandUnitCommand command = new(new WorldUnitGroup.Stack(slotStack.Id), unit.Id);

            Game.OpenScreen(new ConfirmPromptViewModel(
                TrSpans("Dismiss unit"),
                TrSpans("Are you sure you want to dismiss {0:b}?", UnitNameResolver.Resolve(unit, GameModel.Definitions, GameModel.Texts)),
                Tr("Dismiss"),
                ConfirmPromptType.Danger,
                () => DisbandConfirmedAsync(command)));
        }
    }

    private bool CanDisband(UnitGridSlotReference slot)
    {
        WorldStack? slotStack = ResolveStack(slot.Grid);
        WorldUnit? unit = slotStack?.Units[slot.Position];

        if (unit is not null)
        {
            WorldUnitActionInfo? unitInfo = FindStackUnit(ResolveStackInfo(slot.Grid), unit.Id);

            return unitInfo is not null && unitInfo.DisbandError is null;
        }
        else
        {
            return false;
        }
    }

    private async Task UseItemAsync(InventorySlotReference sourceSlot, UnitGridSlotReference targetSlot)
    {
        WorldUseItemCommand? command = BuildUseItemCommand(sourceSlot, targetSlot);
        WorldItem? item = sourceSlot.Inventory.GetItem(sourceSlot.Index);

        if (command is not null && item is not null)
        {
            if (await TryDispatchWorldActionAsync(command))
            {
                ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

                Game.PlaySound(ItemSoundResolver.ResolveWorld(definition.Category, GameModel.ModId));
            }

            RefreshView();
        }
    }

    private async Task EquipItemAsync(IItemDragSourceReference source, LeaderEquipmentSlotReference target)
    {
        WorldStack? sourceStack = ResolveStack(source);
        WorldStack? targetStack = ResolveStack(target.Equipment);
        WorldItem? item = GetItemAt(source);

        if (sourceStack is null || targetStack is null || item is null)
        {
            return;
        }

        if (sourceStack.Id == targetStack.Id)
        {
            await TryDispatchWorldActionAsync(new WorldEquipItemCommand(targetStack.Id, item.Id, target.Slot));
        }
        else
        {
            await TransferAndEquipItemAsync(source, sourceStack, targetStack, item, target.Slot);
        }

        RefreshView();
    }

    private async Task TransferAndEquipItemAsync(
        IItemDragSourceReference source,
        WorldStack sourceStack,
        WorldStack targetStack,
        WorldItem item,
        LeaderEquipmentSlot targetSlot)
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetEquipmentInfoCommand.Result> infoResult =
            GameModel.World.DryRunCommand(new WorldGetEquipmentInfoCommand(targetStack.Id, item.DefinitionId));

        if (infoResult.Failed)
        {
            Game.ShowError(WorldCommandErrorFormatter.Format(infoResult.Error.Value));
        }
        else if (!infoResult.Data.Slots.Contains(targetSlot))
        {
            Game.ShowError(WorldCommandErrorFormatter.Format(WorldCommandError.ItemSlotMismatch));
        }
        else if (await TryTransferItemAsync(source, sourceStack, targetStack, item))
        {
            await TryDispatchWorldActionAsync(new WorldEquipItemCommand(targetStack.Id, item.Id, targetSlot));
        }
    }

    private async Task UnequipItemAsync(LeaderEquipmentSlotReference source, InventoryViewModel target)
    {
        WorldStack? sourceStack = ResolveStack(source.Equipment);
        WorldStack? targetStack = ResolveStack(target);
        WorldItem? item = GetItemAt(source);

        if (sourceStack is null || targetStack is null || item is null)
        {
            return;
        }

        if (sourceStack.Id == targetStack.Id)
        {
            await TryDispatchWorldActionAsync(new WorldUnequipItemCommand(sourceStack.Id, source.Slot));
        }
        else
        {
            await TryTransferItemAsync(source, sourceStack, targetStack, item);
        }

        RefreshView();
    }

    private async Task<bool> TryTransferItemAsync(IItemDragSourceReference source, WorldStack sourceStack, WorldStack targetStack, WorldItem item)
    {
        if (source is LeaderEquipmentSlotReference equipmentSlot &&
            !await TryDispatchWorldActionAsync(new WorldUnequipItemCommand(sourceStack.Id, equipmentSlot.Slot)))
        {
            return false;
        }

        return await TryDispatchWorldActionAsync(BuildTransferCommand(sourceStack, targetStack, item));
    }

    private async Task DisbandConfirmedAsync(WorldDisbandUnitCommand command)
    {
        if (await TryDispatchWorldActionAsync(command))
        {
            unitSelection.ClearSelection();
        }

        RefreshView();
    }

    [RelayCommand(CanExecute = nameof(CanTransferAll))]
    private async Task TransferAllAsync(InventoryTransferDirection direction)
    {
        await TryDispatchWorldActionAsync(BuildTransferAllCommand(direction));
    }

    private bool CanTransferAll(InventoryTransferDirection direction)
    {
        WorldCommandResult commandResult = GameModel.World.DryRunCommand(BuildTransferAllCommand(direction));

        return !commandResult.Failed;
    }

    [RelayCommand]
    private void ToggleEquipment()
    {
        IsEquipmentVisible = !IsEquipmentVisible;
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

    private IWorldCommand<Empty> BuildMove(WorldUnit unit, UnitGridSlotReference source, UnitGridSlotReference target)
    {
        bool sourceIsStack = source.Grid == StackGrid;
        bool targetIsStack = target.Grid == StackGrid;

        if (sourceIsStack == targetIsStack)
        {
            WorldStackId repositionStackId;

            if (sourceIsStack)
            {
                repositionStackId = stackId;
            }
            else
            {
                repositionStackId = otherStackId;
            }

            return new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(repositionStackId), unit.Id, target.Position);
        }
        else
        {
            WorldUnitGroup stackTarget = new WorldUnitGroup.Stack(stackId);
            WorldUnitGroup otherStackTarget = new WorldUnitGroup.Stack(otherStackId);

            if (sourceIsStack)
            {
                return new WorldTransferUnitCommand(stackTarget, otherStackTarget, unit.Id, target.Position);
            }
            else
            {
                return new WorldTransferUnitCommand(otherStackTarget, stackTarget, unit.Id, target.Position);
            }
        }
    }

    private WorldUnitGroup? ResolveInventoryGroup(InventoryViewModel inventory)
    {
        if (inventory == InventoryTransfer.Inventory)
        {
            return new WorldUnitGroup.Stack(stackId);
        }
        else if (inventory == InventoryTransfer.OtherInventory)
        {
            return new WorldUnitGroup.Stack(otherStackId);
        }
        else
        {
            return null;
        }
    }

    private WorldTransferInventoryItemCommand BuildTransferCommand(WorldItemId itemId, InventoryTransferDirection direction)
    {
        WorldUnitGroup stackTarget = new WorldUnitGroup.Stack(stackId);
        WorldUnitGroup otherStackTarget = new WorldUnitGroup.Stack(otherStackId);

        return direction switch
        {
            InventoryTransferDirection.ToOther => new WorldTransferInventoryItemCommand(stackTarget, otherStackTarget, itemId),
            InventoryTransferDirection.FromOther => new WorldTransferInventoryItemCommand(otherStackTarget, stackTarget, itemId)
        };
    }

    private static WorldTransferInventoryItemCommand BuildTransferCommand(WorldStack sourceStack, WorldStack targetStack, WorldItem item)
    {
        return new WorldTransferInventoryItemCommand(
            new WorldUnitGroup.Stack(sourceStack.Id),
            new WorldUnitGroup.Stack(targetStack.Id),
            item.Id);
    }

    private WorldTransferInventoryCommand BuildTransferAllCommand(InventoryTransferDirection direction)
    {
        WorldUnitGroup stackTarget = new WorldUnitGroup.Stack(stackId);
        WorldUnitGroup otherStackTarget = new WorldUnitGroup.Stack(otherStackId);

        return direction switch
        {
            InventoryTransferDirection.ToOther => new WorldTransferInventoryCommand(stackTarget, otherStackTarget),
            InventoryTransferDirection.FromOther => new WorldTransferInventoryCommand(otherStackTarget, stackTarget)
        };
    }

    private IReadOnlySet<GridPosition> BuildUnitHighlight(UnitGridViewModel grid, IDragSourceReference? dragged)
    {
        return dragged switch
        {
            UnitGridSlotReference source => BuildMoveHighlight(grid, source),
            InventorySlotReference source => BuildUseItemHighlight(grid, source),
            _ => new HashSet<GridPosition>()
        };
    }

    private IReadOnlySet<GridPosition> BuildMoveHighlight(UnitGridViewModel grid, UnitGridSlotReference source)
    {
        HashSet<GridPosition> positions = [];
        WorldStack? sourceStack = ResolveStack(source.Grid);
        WorldUnit? unit = sourceStack?.Units[source.Position];

        if (unit is null)
        {
            return positions;
        }

        foreach (GridPosition position in GridPosition.All)
        {
            UnitGridSlotReference target = new(grid, position);
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(BuildMove(unit, source, target));

            if (target != source && !commandResult.Failed)
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    private IReadOnlySet<GridPosition> BuildUseItemHighlight(UnitGridViewModel grid, InventorySlotReference source)
    {
        HashSet<GridPosition> positions = [];
        WorldStack? unitStack = ResolveStack(grid);

        if (unitStack is null)
        {
            return positions;
        }

        foreach ((WorldUnit _, GridPosition position) in unitStack.Units.GetUnits())
        {
            UnitGridSlotReference target = new(grid, position);
            WorldUseItemCommand? command = BuildUseItemCommand(source, target);

            if (command is not null)
            {
                WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

                if (!commandResult.Failed)
                {
                    positions.Add(position);
                }
            }
        }

        return positions;
    }

    private WorldUseItemCommand? BuildUseItemCommand(InventorySlotReference source, UnitGridSlotReference target)
    {
        WorldStack? itemStack = ResolveStack(source.Inventory);
        WorldStack? unitStack = ResolveStack(target.Grid);
        WorldItem? item = source.Inventory.GetItem(source.Index);
        WorldUnit? unit = unitStack?.Units[target.Position];

        if (itemStack is not null && unitStack is not null && item is not null && unit is not null)
        {
            WorldUnitGroup itemGroup = new WorldUnitGroup.Stack(itemStack.Id);
            WorldUnitGroup unitGroup = new WorldUnitGroup.Stack(unitStack.Id);

            return new WorldUseItemCommand(itemGroup, item.Id, new WorldItemTarget.Unit(unitGroup, unit.Id));
        }
        else
        {
            return null;
        }
    }

    private IReadOnlySet<LeaderEquipmentSlot> BuildEquipmentHighlight(LeaderEquipmentViewModel equipment, IDragSourceReference? dragged)
    {
        if (dragged is not IItemDragSourceReference source)
        {
            return new HashSet<LeaderEquipmentSlot>();
        }

        WorldStack? sourceStack = ResolveStack(source);
        WorldStack? targetStack = ResolveStack(equipment);
        WorldItem? item = GetItemAt(source);

        if (sourceStack is null || targetStack is null || item is null)
        {
            return new HashSet<LeaderEquipmentSlot>();
        }

        if (sourceStack.Id == targetStack.Id)
        {
            return GetOwnEquipmentSlots(targetStack, item);
        }
        else
        {
            return GetOtherEquipmentSlots(source, sourceStack, targetStack, item);
        }
    }

    private HashSet<LeaderEquipmentSlot> GetOwnEquipmentSlots(WorldStack ownStack, WorldItem item)
    {
        HashSet<LeaderEquipmentSlot> result = [];

        foreach (LeaderEquipmentSlot slot in Enum.GetValues<LeaderEquipmentSlot>())
        {
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(new WorldEquipItemCommand(ownStack.Id, item.Id, slot));

            if (!commandResult.Failed)
            {
                result.Add(slot);
            }
        }

        return result;
    }

    private HashSet<LeaderEquipmentSlot> GetOtherEquipmentSlots(
        IItemDragSourceReference source,
        WorldStack sourceStack,
        WorldStack targetStack,
        WorldItem item)
    {
        if (CanDropItem(source, sourceStack, targetStack, item))
        {
            ICommandResult<WorldCommandError, WorldEvent, WorldGetEquipmentInfoCommand.Result> infoResult =
                GameModel.World.DryRunCommand(new WorldGetEquipmentInfoCommand(targetStack.Id, item.DefinitionId));

            if (!infoResult.Failed)
            {
                return [.. infoResult.Data.Slots];
            }
        }

        return [];
    }

    private bool CanDropItem(IDragSourceReference? dragged, InventoryViewModel target)
    {
        if (dragged is not IItemDragSourceReference source)
        {
            return false;
        }

        WorldStack? sourceStack = ResolveStack(source);
        WorldStack? targetStack = ResolveStack(target);
        WorldItem? item = GetItemAt(source);

        if (sourceStack is null || targetStack is null || item is null)
        {
            return false;
        }

        return CanDropItem(source, sourceStack, targetStack, item);
    }

    private bool CanDropItem(IItemDragSourceReference source, WorldStack sourceStack, WorldStack targetStack, WorldItem item)
    {
        if (source is LeaderEquipmentSlotReference equipmentSlot)
        {
            return CanUnequipItem(equipmentSlot, sourceStack, targetStack, item);
        }
        else
        {
            return CanTransferItem(sourceStack, targetStack, item);
        }
    }

    private bool CanTransferItem(WorldStack sourceStack, WorldStack targetStack, WorldItem item)
    {
        if (sourceStack.Id != targetStack.Id)
        {
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(BuildTransferCommand(sourceStack, targetStack, item));

            return !commandResult.Failed;
        }
        else
        {
            return false;
        }
    }

    private bool CanUnequipItem(LeaderEquipmentSlotReference source, WorldStack sourceStack, WorldStack targetStack, WorldItem item)
    {
        WorldCommandResult unequipResult = GameModel.World.DryRunCommand(new WorldUnequipItemCommand(sourceStack.Id, source.Slot));

        if (unequipResult.Failed)
        {
            return false;
        }

        if (sourceStack.Id != targetStack.Id)
        {
            WorldCommandResult transferResult = GameModel.World.DryRunCommand(BuildTransferCommand(sourceStack, targetStack, item));

            return transferResult.Error is WorldCommandError.ItemNotFound;
        }
        else
        {
            return true;
        }
    }

    private void RefreshView()
    {
        stack = ResolveOwnedStack(stackId);
        otherStack = ResolveOwnedStack(otherStackId);

        if (stack is null || otherStack is null || !stack.Position.IsAdjacentTo(otherStack.Position))
        {
            Screen.Close();

            return;
        }

        stackInfo = ResolveStackInfo(stack);
        otherStackInfo = ResolveStackInfo(otherStack);

        IDragSourceReference? dragged = DragDrop.Dragged;

        StackGrid.Update(stack.Units, showsPurchaseHints: false, BuildUnitHighlight(StackGrid, dragged));
        OtherStackGrid.Update(otherStack.Units, showsPurchaseHints: false, BuildUnitHighlight(OtherStackGrid, dragged));

        WorldResourceSet resources = WorldState.Players[ViewPlayerId].Resources;

        Equipment.Update(stack, resources, BuildEquipmentHighlight(Equipment, dragged));
        OtherEquipment.Update(otherStack, resources, BuildEquipmentHighlight(OtherEquipment, dragged));
        InventoryTransfer.Inventory.Update(stack.Inventory, resources, CanDropItem(dragged, InventoryTransfer.Inventory));
        InventoryTransfer.OtherInventory.Update(otherStack.Inventory, resources, CanDropItem(dragged, InventoryTransfer.OtherInventory));

        TransferAllCommand.NotifyCanExecuteChanged();

        StackLeaderViewModel leader = StackLeaderViewModel.Create(
            Screen, stack, stackInfo, WorldState.Players[stack.OwnerId], GameModel.Definitions, GameModel.Texts, GameModel.Stats);
        StackLeaderViewModel otherLeader = StackLeaderViewModel.Create(
            Screen, otherStack, otherStackInfo, WorldState.Players[otherStack.OwnerId], GameModel.Definitions, GameModel.Texts, GameModel.Stats);

        Leader = leader;
        OtherLeader = otherLeader;
        StackGridTitle = Tr("{0}'s party", leader.Title);
        OtherStackGridTitle = Tr("{0}'s party", otherLeader.Title);
        StackLeadership = FormatStackLeadership(stackInfo);
        OtherStackLeadership = FormatStackLeadership(otherStackInfo);

        UpdateDismissDropZone(dragged);
    }

    private void UpdateDismissDropZone(IDragSourceReference? dragged)
    {
        WorldUnit? unit = null;

        if (dragged is UnitGridSlotReference source && CanDisband(source))
        {
            WorldStack? sourceStack = ResolveStack(source.Grid);

            unit = sourceStack?.Units[source.Position];
        }

        if (unit is not null)
        {
            DismissDropZone.Show(Tr("Dismiss {0}", UnitNameResolver.Resolve(unit, GameModel.Definitions, GameModel.Texts)));
        }
        else
        {
            DismissDropZone.Hide();
        }
    }

    private WorldStack? ResolveStack(UnitGridViewModel grid)
    {
        if (grid == StackGrid)
        {
            return stack;
        }
        else
        {
            return otherStack;
        }
    }

    private WorldStack? ResolveStack(InventoryViewModel inventory)
    {
        if (inventory == InventoryTransfer.Inventory)
        {
            return stack;
        }
        else
        {
            return otherStack;
        }
    }

    private WorldStack? ResolveStack(LeaderEquipmentViewModel equipment)
    {
        if (equipment == Equipment)
        {
            return stack;
        }
        else
        {
            return otherStack;
        }
    }

    private WorldStack? ResolveStack(IItemDragSourceReference source)
    {
        return source switch
        {
            InventorySlotReference inventorySlot => ResolveStack(inventorySlot.Inventory),
            LeaderEquipmentSlotReference equipmentSlot => ResolveStack(equipmentSlot.Equipment),
            _ => null
        };
    }

    private WorldItem? GetItemAt(IItemDragSourceReference source)
    {
        return source switch
        {
            InventorySlotReference inventorySlot => inventorySlot.Inventory.GetItem(inventorySlot.Index),
            LeaderEquipmentSlotReference equipmentSlot => ResolveStack(equipmentSlot.Equipment)?.Equipment[equipmentSlot.Slot],
            _ => null
        };
    }

    private WorldGetStackInfoCommand.Result ResolveStackInfo(UnitGridViewModel grid)
    {
        if (grid == StackGrid)
        {
            return stackInfo;
        }
        else
        {
            return otherStackInfo;
        }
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

    private WorldStack? ResolveOwnedStack(WorldStackId id)
    {
        if (WorldState.Stacks.TryGetValue(id, out WorldStack? resolved) && resolved.OwnerId == ViewPlayerId)
        {
            return resolved;
        }
        else
        {
            return null;
        }
    }
}
