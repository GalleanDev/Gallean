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
        InventoryTransfer = new InventoryTransferViewModel(gameModel, this, this);
        DragDrop = new DragDropViewModel(gameModel, this);
        DropZones = [DismissDropZone];

        RefreshView();

        RegisterSnapshotGatedCommands(TransferAllCommand);
    }

    public ManagementScreenViewModel Screen { get; }

    public override bool FillsWindow => true;
    public override ResourceSetProjection ResourceProjection => ResourceSetProjection.Gold;

    public override string TabHeader
    {
        get
        {
            if (OtherLeader is not null)
            {
                return Tr("Exchange: {0}", OtherLeader.Title);
            }
            else
            {
                return Tr("Exchange");
            }
        }
    }

    public UnitGridViewModel StackGrid { get; }
    public UnitGridViewModel OtherStackGrid { get; }
    public InventoryTransferViewModel InventoryTransfer { get; }
    public DragDropViewModel DragDrop { get; }
    public DropZoneViewModel DismissDropZone { get; } = new();
    public IReadOnlyList<DropZoneViewModel> DropZones { get; }

    [ObservableProperty]
    public partial StackLeaderViewModel? Leader { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TabHeader))]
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
                TrSpans("Are you sure you want to dismiss {0:*}?", UnitNameResolver.Resolve(unit, GameModel.Definitions, GameModel.Texts)),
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

    private InventoryTransferDirection? BuildTransferHighlight(IDragSourceReference? dragged)
    {
        if (dragged is not InventorySlotReference source)
        {
            return null;
        }

        WorldItem? item = source.Inventory.GetItem(source.Index);
        InventoryTransferDirection? direction = InventoryTransfer.GetTransferDirection(source);

        if (item is not null && direction is not null)
        {
            WorldTransferInventoryItemCommand command = BuildTransferCommand(item.Id, direction.Value);
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

            if (!commandResult.Failed)
            {
                return direction;
            }
        }

        return null;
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
        InventoryTransfer.Update(stack.Inventory, otherStack.Inventory, WorldState.Players[ViewPlayerId].Resources, BuildTransferHighlight(dragged));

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
