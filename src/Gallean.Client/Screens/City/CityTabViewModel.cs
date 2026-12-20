using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class CityTabViewModel
    : ManagementTabViewModel, IUnitGridSelectionProvider, IInventoryTransferProvider, IInventoryProvider, IDragDropProvider, IDragDropHost
{
    public enum UnitActionType
    {
        Heal,
        Resurrect,
        Dismiss,
        LockType
    }

    private readonly WorldFortificationId fortificationId;
    private readonly UnitGridSelectionViewModel unitSelection;
    private WorldFortification? fortification;
    private WorldStack? visitingStack;
    private ImmutableArray<WorldFortificationId> cityIds = [];
    private WorldGetCityInfoCommand.Result cityInfo = new(Growth: null, HealError: null, ArmorBonus: 0, Regeneration: 0);
    private WorldGetStackInfoCommand.Result stackInfo = new([], OccupiedLeadership: 0, TotalLeadership: 0);
    private WorldGetGarrisonInfoCommand.Result garrisonInfo = new([], OccupiedCapacity: 0, TotalCapacity: 0);

    public CityTabViewModel(GameModel gameModel, GameViewModel gameViewModel, ManagementScreenViewModel screen, WorldFortificationId fortificationId)
        : base(gameModel, gameViewModel)
    {
        Screen = screen;
        this.fortificationId = fortificationId;
        IsCapital = WorldState.Fortifications.GetValueOrDefault(fortificationId) is WorldCapital;

        unitSelection = new UnitGridSelectionViewModel(gameModel, this);
        StackGrid = new UnitGridViewModel(gameModel, unitSelection, isFacingLeft: false);
        GarrisonGrid = new UnitGridViewModel(gameModel, unitSelection, isFacingLeft: true);
        InventoryTransfer = new InventoryTransferViewModel(gameModel, this, this);
        DragDrop = new DragDropViewModel(gameModel, this);
        DropZones = [SpellDropZone, DismissDropZone];
        LeaderBlankslate = new LeaderBlankslateViewModel(gameModel, gameViewModel, fortificationId, RequestFocusLeader, RequestLeaderHire);

        RefreshView();

        RegisterSnapshotGatedCommands(
            ExitStackCommand,
            OpenPreviousCityCommand,
            OpenNextCityCommand,
            UpgradeCommand,
            TransferAllCommand);
    }

    public event Action<UnitGridSlotReference>? FocusSlotRequested;

    internal event Action<LeaderPurchaseViewModel>? LeaderHireRequested;

    internal event Action<UnitPurchaseViewModel>? UnitPurchaseRequested;

    public override string TabHeader => IsCapital ? Tr("Capital") : Tr("City");
    public override bool FillsWindow => true;
    public override bool HasNavGutter => true;
    public override ResourceSetProjection ResourceProjection => IsCapital ? ResourceSetProjection.All : ResourceSetProjection.Gold;

    public bool IsCapital { get; }

    public ManagementScreenViewModel Screen { get; }
    public UnitGridViewModel StackGrid { get; }
    public UnitGridViewModel GarrisonGrid { get; }
    public InventoryTransferViewModel InventoryTransfer { get; }
    public DragDropViewModel DragDrop { get; }
    public DropZoneViewModel SpellDropZone { get; } = new();
    public DropZoneViewModel DismissDropZone { get; } = new();
    public IReadOnlyList<DropZoneViewModel> DropZones { get; }
    public LeaderBlankslateViewModel LeaderBlankslate { get; }

    [ObservableProperty]
    public partial string StackGridTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string StackLeadership { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string GarrisonCapacity { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasStack { get; private set; }

    [ObservableProperty]
    public partial StackLeaderViewModel? Leader { get; private set; }

    [ObservableProperty]
    public partial string CityTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial TextSpans CitySummary { get; private set; } = TextSpans.Empty;

    [ObservableProperty]
    public partial TextSpans GarrisonSummary { get; private set; } = TextSpans.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<StatRowViewModel> CityStats { get; private set; } = [];

    [ObservableProperty]
    public partial AssetSpriteKey? CityImageKey { get; private set; }

    [ObservableProperty]
    public partial CapitalSceneViewModel? CapitalScene { get; private set; }

    [ObservableProperty]
    public partial string UpgradeLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial ResourceSetViewModel? UpgradeCost { get; private set; }

    [ObservableProperty]
    public partial UnitActionType? TargetedAction { get; private set; }

    [ObservableProperty]
    public partial string? TargetingPromptText { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyDictionary<WorldUnitId, ResourceSetViewModel> TargetPrices { get; private set; } = new Dictionary<WorldUnitId, ResourceSetViewModel>();

    [ObservableProperty]
    public partial bool IsUiVisible { get; private set; } = true;

    [ObservableProperty]
    public partial bool IsHealActionAvailable { get; private set; }

    [ObservableProperty]
    public partial bool IsResurrectActionAvailable { get; private set; }

    [ObservableProperty]
    public partial bool IsDismissActionAvailable { get; private set; }

    [ObservableProperty]
    public partial bool IsLockTypeActionAvailable { get; private set; }

    internal bool CanExecuteUnitMenuAction(UnitActionType type, UnitGridSlotReference target, WorldUnitId unitId)
    {
        return TargetedAction is null &&
               FindUnit(target)?.Id == unitId &&
               CanExecuteActionOnSlot(type, target);
    }

    internal async Task<bool> TryExecuteUnitMenuActionAsync(UnitActionType type, UnitGridSlotReference target, WorldUnitId unitId)
    {
        if (!CanExecuteUnitMenuAction(type, target, unitId))
        {
            return false;
        }

        await ApplyTargetedActionAsync(type, target);
        return true;
    }

    void IInventoryTransferProvider.OnItemTransferred()
    {
        RefreshView();
    }

    async Task<bool> IInventoryTransferProvider.TransferItemAsync(WorldItemId itemId, InventoryTransferDirection direction)
    {
        WorldTransferInventoryItemCommand? command = BuildTransferCommand(itemId, direction);

        if (command is null)
        {
            return false;
        }

        return await TryDispatchWorldActionAsync(command);
    }

    async Task IInventoryProvider.ReorderItemsAsync(InventoryViewModel inventory, ImmutableArray<WorldItemId> itemIds)
    {
        WorldUnitGroup? group = ResolveInventoryGroup(inventory);

        if (group is not null)
        {
            await TryDispatchWorldActionAsync(new WorldReorderInventoryCommand(group, itemIds));
        }
    }

    async Task IInventoryProvider.InvokeItemAsync(InventorySlotReference source)
    {
        WorldItem? item = GetStackItem(source);

        if (item is not null)
        {
            ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

            if (definition.Effect is SpellItemEffect)
            {
                await UseSpellItemAsync(source);
            }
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

            case (InventorySlotReference sourceSlot, DropZoneReference zone) when zone.Zone == SpellDropZone:
                await UseSpellItemAsync(sourceSlot);
                break;

            case (UnitGridSlotReference sourceSlot, DropZoneReference zone) when zone.Zone == DismissDropZone:
                await DisbandAsync(sourceSlot);
                break;
        }
    }

    void IDragDropProvider.OnDragChanged()
    {
        RefreshView();
    }

    private WorldUnitGroup? ResolveInventoryGroup(InventoryViewModel inventory)
    {
        if (inventory == InventoryTransfer.Inventory && visitingStack is not null)
        {
            return new WorldUnitGroup.Stack(visitingStack.Id);
        }
        else if (inventory == InventoryTransfer.OtherInventory)
        {
            return new WorldUnitGroup.Fortification(fortificationId);
        }
        else
        {
            return null;
        }
    }

    private WorldTransferInventoryItemCommand? BuildTransferCommand(WorldItemId itemId, InventoryTransferDirection direction)
    {
        if (visitingStack is null)
        {
            return null;
        }

        WorldUnitGroup stackTarget = new WorldUnitGroup.Stack(visitingStack.Id);
        WorldUnitGroup fortificationTarget = new WorldUnitGroup.Fortification(fortificationId);

        return direction switch
        {
            InventoryTransferDirection.ToOther => new WorldTransferInventoryItemCommand(stackTarget, fortificationTarget, itemId),
            InventoryTransferDirection.FromOther => new WorldTransferInventoryItemCommand(fortificationTarget, stackTarget, itemId)
        };
    }

    private WorldTransferInventoryCommand? BuildTransferAllCommand(InventoryTransferDirection direction)
    {
        if (visitingStack is null)
        {
            return null;
        }

        WorldUnitGroup stackTarget = new WorldUnitGroup.Stack(visitingStack.Id);
        WorldUnitGroup fortificationTarget = new WorldUnitGroup.Fortification(fortificationId);

        return direction switch
        {
            InventoryTransferDirection.ToOther => new WorldTransferInventoryCommand(stackTarget, fortificationTarget),
            InventoryTransferDirection.FromOther => new WorldTransferInventoryCommand(fortificationTarget, stackTarget)
        };
    }

    private WorldItem? GetStackItem(InventorySlotReference slot)
    {
        if (slot.Inventory == InventoryTransfer.Inventory)
        {
            return slot.Inventory.GetItem(slot.Index);
        }
        else
        {
            return null;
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

    async Task IUnitGridSelectionProvider.InvokeEmptySlotAsync(UnitGridSlotReference target)
    {
        if (TargetedAction is not null)
        {
            CancelTargeting();
        }
        else if (unitSelection.Selected is { } source)
        {
            await MoveSelectedUnitAsync(source, target);
        }
        else if (GetGridType(target.Grid) == CityUnitGridType.Garrison && fortification is not null)
        {
            GridPosition purchasePosition = target.Position;
            UnitPurchaseViewModel purchase = new(
                GameModel,
                Game,
                fortificationId,
                purchasePosition,
                () => RequestFocusGarrisonUnitAt(purchasePosition));
            if (UnitPurchaseRequested is { } requested)
            {
                requested(purchase);
            }
            else
            {
                Game.OpenScreen(purchase);
            }
        }
    }

    private void RequestLeaderHire()
    {
        LeaderPurchaseViewModel purchase = new(GameModel, Game, fortificationId, RequestFocusLeader);
        if (LeaderHireRequested is { } requested)
        {
            requested(purchase);
        }
        else
        {
            Game.OpenScreen(purchase);
        }
    }

    private void RequestFocusGarrisonUnitAt(GridPosition position)
    {
        UnitGridSlotViewModel? slot =
            GarrisonGrid.Slots.FirstOrDefault(s => s.Position == position && s.UnitId is not null && s.IsVisible) ??
            GarrisonGrid.Slots.FirstOrDefault(s => s.Position.Flank == position.Flank && s.UnitId is not null && s.IsVisible);

        if (slot is not null)
        {
            FocusSlotRequested?.Invoke(slot.Reference);
        }
    }

    public UnitGridSlotReference? GetInitialFocusSlot()
    {
        if (FindLeaderSlot() is { } leaderSlot)
        {
            return leaderSlot;
        }

        if (fortification is not null)
        {
            foreach ((WorldUnit unit, GridPosition _) in fortification.Garrison.GetUnits())
            {
                if (GameModel.Definitions.GetUnit(unit.DefinitionId).Category == UnitCategory.Guardian &&
                    GarrisonGrid.Slots.FirstOrDefault(s => s.UnitId == unit.Id && s.IsVisible) is { } guardianSlot)
                {
                    return guardianSlot.Reference;
                }
            }

            if (GarrisonGrid.Slots.FirstOrDefault(s => s.UnitId is not null && s.IsVisible) is { } defenderSlot)
            {
                return defenderSlot.Reference;
            }
        }

        return null;
    }

    private void RequestFocusLeader()
    {
        if (FindLeaderSlot() is { } leaderSlot)
        {
            FocusSlotRequested?.Invoke(leaderSlot);
        }
    }

    private UnitGridSlotReference? FindLeaderSlot()
    {
        if (visitingStack is null)
        {
            return null;
        }

        foreach ((WorldUnit unit, GridPosition pos) in visitingStack.Units.GetUnits())
        {
            if (GameModel.Definitions.GetUnit(unit.DefinitionId).Leadership is > 0)
            {
                UnitGridSlotViewModel? found = StackGrid.Slots.FirstOrDefault(s => s.UnitId == unit.Id && s.IsVisible) ??
                                               StackGrid.Slots.FirstOrDefault(s => s.Position == pos && s.IsVisible);
                if (found is not null)
                {
                    return found.Reference;
                }
            }
        }

        return null;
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
        IWorldCommand<Empty>? moveCommand = BuildMoveCommand(source, target);

        if (moveCommand is not null)
        {
            return await TryDispatchWorldActionAsync(moveCommand);
        }
        else
        {
            return false;
        }
    }

    private CityUnitGridType GetGridType(UnitGridViewModel grid)
    {
        if (grid == StackGrid)
        {
            return CityUnitGridType.Stack;
        }
        else
        {
            return CityUnitGridType.Garrison;
        }
    }

    [RelayCommand(CanExecute = nameof(CanTransferAll))]
    private async Task TransferAllAsync(InventoryTransferDirection direction)
    {
        WorldTransferInventoryCommand? command = BuildTransferAllCommand(direction);

        if (command is not null)
        {
            await TryDispatchWorldActionAsync(command);
        }
    }

    private bool CanTransferAll(InventoryTransferDirection direction)
    {
        WorldTransferInventoryCommand? command = BuildTransferAllCommand(direction);

        if (command is not null)
        {
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

            return !commandResult.Failed;
        }
        else
        {
            return false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanExitStack))]
    private async Task ExitStackAsync()
    {
        if (visitingStack is not null)
        {
            WorldExitStackCommand command = new(visitingStack.Id);

            if (await TryDispatchWorldActionAsync(command))
            {
                Screen.Close();
            }
        }
    }

    private bool CanExitStack()
    {
        return visitingStack is not null;
    }

    [RelayCommand(CanExecute = nameof(CanOpenCity))]
    private void OpenPreviousCity()
    {
        int index = cityIds.IndexOf(fortificationId);

        OpenCity(cityIds[(index - 1).Mod(cityIds.Length)]);
    }

    [RelayCommand(CanExecute = nameof(CanOpenCity))]
    private void OpenNextCity()
    {
        int index = cityIds.IndexOf(fortificationId);

        OpenCity(cityIds[(index + 1).Mod(cityIds.Length)]);
    }

    private bool CanOpenCity()
    {
        return cityIds.Length > 1;
    }

    private void OpenCity(WorldFortificationId cityId)
    {
        WorldFortification city = WorldState.Fortifications[cityId];

        Game.ReplaceScreen(Screen, ManagementScreenViewModel.CreateForFortification(GameModel, Game, cityId));

        if (Game.RootScreen is WorldScreenViewModel world)
        {
            world.FocusCamera(city.Entrance, TimeSpan.Zero);
        }
    }

    [RelayCommand]
    private void ToggleUi()
    {
        IsUiVisible = !IsUiVisible;
    }

    [RelayCommand]
    private void Heal()
    {
        BeginTargeting(UnitActionType.Heal);
    }

    [RelayCommand]
    private void Resurrect()
    {
        BeginTargeting(UnitActionType.Resurrect);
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
        WorldCommandError? error = GetActionError(type, cityInfo);

        if (error is not null)
        {
            Game.ShowError(WorldCommandErrorFormatter.Format(error.Value));
        }
        else if (!HasActionTarget(type))
        {
            IconMoniker icon = type switch
            {
                UnitActionType.Heal => IconMoniker.Heal,
                UnitActionType.Resurrect => IconMoniker.Resurrect,
                UnitActionType.Dismiss => IconMoniker.Delete,
                UnitActionType.LockType => IconMoniker.Locked
            };

            string caption = type switch
            {
                UnitActionType.Heal => Tr("No units can be healed"),
                UnitActionType.Resurrect => Tr("No units can be resurrected"),
                UnitActionType.Dismiss => Tr("No units can be dismissed"),
                UnitActionType.LockType => Tr("No units can have their type locked")
            };

            string? reason = null;

            foreach (WorldUnitActionInfo unit in stackInfo.Units.Concat(garrisonInfo.Units))
            {
                WorldCommandError? unitError = GetActionError(type, unit);

                if (unitError is WorldCommandError.InsufficientResources or WorldCommandError.LeaderDead)
                {
                    reason = WorldCommandErrorFormatter.Format(unitError.Value);

                    break;
                }
            }

            if (reason is not null)
            {
                Game.ShowInfo(icon, reason, caption);
            }
            else
            {
                Game.ShowInfo(icon, caption, null);
            }
        }
        else
        {
            TargetedAction = type;
            RefreshView();

            if (FindFirstActionTargetSlot(type) is { } firstTarget)
            {
                FocusSlotRequested?.Invoke(firstTarget);
            }
        }
    }

    public override bool TryCancel()
    {
        if (TargetedAction is not null)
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
        RefreshView();
    }

    protected override void OnSelectionChanged(bool isSelected)
    {
        if (!isSelected && (TargetedAction is not null || unitSelection.Selected is not null))
        {
            TargetedAction = null;
            unitSelection.ClearSelection();
            RefreshView();
        }
    }

    private static string FormatTargetingPrompt(UnitActionType type)
    {
        return type switch
        {
            UnitActionType.Heal => Tr("Select a unit to heal it."),
            UnitActionType.Resurrect => Tr("Select a unit to resurrect it."),
            UnitActionType.Dismiss => Tr("Select a unit to dismiss it."),
            UnitActionType.LockType => Tr("Select a unit to lock its type.")
        };
    }

    private bool HasActionTarget(UnitActionType type)
    {
        foreach (WorldUnitActionInfo unit in stackInfo.Units.Concat(garrisonInfo.Units))
        {
            if (GetActionError(type, unit) is null)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsActionTarget(UnitActionType type, CityUnitGridType gridType, WorldUnitId unitId)
    {
        WorldUnitActionInfo? unitInfo = FindUnitInfo(gridType, unitId);

        return unitInfo is not null && GetActionError(type, unitInfo) is null;
    }

    private static WorldCommandError? GetActionError(UnitActionType type, WorldGetCityInfoCommand.Result city)
    {
        return type switch
        {
            UnitActionType.Heal => city.HealError,
            UnitActionType.Resurrect => city.HealError,
            UnitActionType.Dismiss => null,
            UnitActionType.LockType => null
        };
    }

    private static WorldCommandError? GetActionError(UnitActionType type, WorldUnitActionInfo unit)
    {
        return type switch
        {
            UnitActionType.Heal => unit.HealError,
            UnitActionType.Resurrect => unit.ResurrectError,
            UnitActionType.Dismiss => unit.DisbandError,
            UnitActionType.LockType => unit.LockTypeError
        };
    }

    private static WorldResourceSet? GetActionCost(UnitActionType type, WorldUnitActionInfo unit)
    {
        return type switch
        {
            UnitActionType.Heal => unit.HealCost,
            UnitActionType.Resurrect => unit.ResurrectCost,
            UnitActionType.Dismiss => null,
            UnitActionType.LockType => null
        };
    }

    async Task<bool> IUnitGridSelectionProvider.TryInvokeUnitSlotAsync(UnitGridSlotReference target)
    {
        if (TargetedAction is not null)
        {
            await ApplyTargetedActionAsync(TargetedAction.Value, target);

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

    private async Task MoveSelectedUnitAsync(UnitGridSlotReference source, UnitGridSlotReference target)
    {
        WorldUnitId? movedUnitId = FindUnit(source)?.Id;
        IWorldCommand<Empty>? moveCommand = BuildMoveCommand(source, target);

        if (moveCommand is not null && await TryDispatchWorldActionAsync(moveCommand))
        {
            unitSelection.ClearSelection();
            RefreshView();

            UnitGridSlotReference focusTarget = FindUnitSlot(target.Grid, movedUnitId) ?? target;
            FocusSlotRequested?.Invoke(focusTarget);
        }
    }

    private static UnitGridSlotReference? FindUnitSlot(UnitGridViewModel grid, WorldUnitId? unitId)
    {
        if (unitId is null)
        {
            return null;
        }

        foreach (UnitGridSlotViewModel slot in grid.Slots)
        {
            if (slot.IsVisible && slot.UnitId == unitId)
            {
                return slot.Reference;
            }
        }

        return null;
    }

    private UnitGridSlotReference? FindFirstActionTargetSlot(UnitActionType type)
    {
        foreach (UnitGridViewModel grid in (UnitGridViewModel[])[StackGrid, GarrisonGrid])
        {
            CityUnitGridType gridType = GetGridType(grid);

            foreach (UnitGridSlotViewModel slot in grid.Slots)
            {
                if (slot.IsVisible && slot.UnitId is { } unitId && IsActionTarget(type, gridType, unitId))
                {
                    return slot.Reference;
                }
            }
        }

        return null;
    }

    private async Task ApplyTargetedActionAsync(UnitActionType type, UnitGridSlotReference target)
    {
        CityUnitGridType gridType = GetGridType(target.Grid);
        WorldUnitGroup? group = ResolveGroup(gridType);
        WorldUnit? unit = FindUnit(target);

        if (group is not null && unit is not null)
        {
            Task action = type switch
            {
                UnitActionType.Heal => HealUnitAsync(group, unit),
                UnitActionType.Resurrect => ResurrectUnitAsync(group, unit),
                UnitActionType.Dismiss => DisbandAsync(gridType, group, unit),
                UnitActionType.LockType => LockTypeAsync(gridType, group, unit)
            };

            await action;
        }
    }

    private async Task HealUnitAsync(WorldUnitGroup group, WorldUnit unit)
    {
        if (await TryDispatchWorldActionAsync(new WorldHealUnitCommand(group, unit.Id)))
        {
            AssetSoundKey.BattleEffect.Potion soundKey = new(AssetSoundKey.BattleEffect.PotionType.Heal) { ModId = GameModel.ModId };

            Game.PlaySound(soundKey);
        }
    }

    private async Task ResurrectUnitAsync(WorldUnitGroup group, WorldUnit unit)
    {
        if (await TryDispatchWorldActionAsync(new WorldResurrectUnitCommand(group, unit.Id)))
        {
            AssetSoundKey.BattleEffect.Potion soundKey = new(AssetSoundKey.BattleEffect.PotionType.Revive) { ModId = GameModel.ModId };

            Game.PlaySound(soundKey);
        }
    }

    private async Task DisbandAsync(UnitGridSlotReference slot)
    {
        CityUnitGridType gridType = GetGridType(slot.Grid);
        WorldUnitGroup? group = ResolveGroup(gridType);
        WorldUnit? unit = FindUnit(slot);

        if (group is not null && unit is not null)
        {
            await DisbandAsync(gridType, group, unit);
        }
    }

    private async Task DisbandAsync(CityUnitGridType gridType, WorldUnitGroup group, WorldUnit unit)
    {
        WorldDisbandUnitCommand command = new(group, unit.Id);

        if (IsActionTarget(UnitActionType.Dismiss, gridType, unit.Id))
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

    private async Task DispatchDisbandAsync(WorldDisbandUnitCommand command)
    {
        if (await TryDispatchWorldActionAsync(command))
        {
            unitSelection.ClearSelection();
        }

        RefreshView();
    }

    private async Task LockTypeAsync(CityUnitGridType gridType, WorldUnitGroup group, WorldUnit unit)
    {
        WorldLockUnitTypeCommand command = new(group, unit.Id);

        if (IsActionTarget(UnitActionType.LockType, gridType, unit.Id))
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

    private async Task DispatchLockTypeAsync(WorldLockUnitTypeCommand command)
    {
        await TryDispatchWorldActionAsync(command);
        RefreshView();
    }

    private bool CanDisband(UnitGridSlotReference slot)
    {
        WorldUnit? unit = FindUnit(slot);

        if (unit is not null)
        {
            return IsActionTarget(UnitActionType.Dismiss, GetGridType(slot.Grid), unit.Id);
        }
        else
        {
            return false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUpgrade))]
    private void Upgrade()
    {
        if (fortification is WorldCity city)
        {
            WorldCityDefinition definition = GameModel.Definitions.GetCity(city.DefinitionId);

            Game.OpenScreen(new ConfirmPromptViewModel(
                TrSpans("Upgrade city to {0:*}", Tr("level {0}", definition.Level + 1)),
                TrSpans("This will increase garrison capacity, regeneration and armor bonus."),
                Tr("Upgrade"),
                UpgradeCost,
                ConfirmPromptType.Primary,
                async () =>
                {
                    if (await TryDispatchWorldActionAsync(new WorldUpgradeCityCommand(city.Id)))
                    {
                        Game.PlaySound(new AssetSoundKey.CityGrow { ModId = GameModel.ModId });
                    }

                    RefreshView();
                }));
        }
    }

    private bool CanUpgrade()
    {
        return cityInfo.Growth is not null && cityInfo.Growth.Error is null;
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

    private IReadOnlySet<GridPosition> BuildUnitHighlight(UnitGridViewModel grid, UnitGrid<WorldUnit> units, IDragSourceReference? reference)
    {
        return reference switch
        {
            UnitGridSlotReference source => BuildMoveHighlight(source, grid),
            InventorySlotReference source => BuildUseItemHighlight(source, grid, units),
            null when TargetedAction is not null => BuildTargetHighlight(TargetedAction.Value, grid, units),
            null when unitSelection.Selected is { } selected => BuildMoveHighlight(selected, grid),
            _ => new HashSet<GridPosition>()
        };
    }

    private IReadOnlySet<GridPosition> BuildTargetHighlight(UnitActionType type, UnitGridViewModel grid, UnitGrid<WorldUnit> units)
    {
        HashSet<GridPosition> positions = [];
        CityUnitGridType gridType = GetGridType(grid);

        foreach ((WorldUnit unit, GridPosition position) in units.GetUnits())
        {
            if (IsActionTarget(type, gridType, unit.Id))
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    private IReadOnlyDictionary<WorldUnitId, ResourceSetViewModel> BuildTargetPrices(IDragSourceReference? reference)
    {
        Dictionary<WorldUnitId, ResourceSetViewModel> prices = [];

        if (reference is null && TargetedAction is not null)
        {
            foreach (WorldUnitActionInfo unitInfo in stackInfo.Units.Concat(garrisonInfo.Units))
            {
                WorldResourceSet? cost = GetActionCost(TargetedAction.Value, unitInfo);

                if (cost is not null && GetActionError(TargetedAction.Value, unitInfo) is null)
                {
                    prices.Add(unitInfo.UnitId, new ResourceSetViewModel(cost.Value, ResourceSetProjection.All));
                }
            }
        }

        return prices;
    }

    private IReadOnlySet<GridPosition> BuildMoveHighlight(UnitGridSlotReference source, UnitGridViewModel grid)
    {
        HashSet<GridPosition> positions = [];

        foreach (GridPosition position in GridPosition.All)
        {
            UnitGridSlotReference target = new(grid, position);
            IWorldCommand<Empty>? moveCommand = BuildMoveCommand(source, target);

            if (target != source && moveCommand is not null)
            {
                WorldCommandResult commandResult = GameModel.World.DryRunCommand(moveCommand);

                if (!commandResult.Failed)
                {
                    positions.Add(position);
                }
            }
        }

        return positions;
    }

    private IReadOnlySet<GridPosition> BuildUseItemHighlight(InventorySlotReference source, UnitGridViewModel grid, UnitGrid<WorldUnit> units)
    {
        HashSet<GridPosition> positions = [];

        foreach ((WorldUnit _, GridPosition position) in units.GetUnits())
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

    private InventoryTransferDirection? BuildTransferHighlight(IDragSourceReference? dragged)
    {
        if (dragged is not InventorySlotReference source)
        {
            return null;
        }

        WorldItem? item = source.Inventory.GetItem(source.Index);
        InventoryTransferDirection? direction = InventoryTransfer.GetTransferDirection(source);

        if (item is null || direction is null)
        {
            return null;
        }

        WorldTransferInventoryItemCommand? command = BuildTransferCommand(item.Id, direction.Value);
        if (command is null)
        {
            return null;
        }

        WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);
        if (commandResult.Failed)
        {
            return null;
        }
        else
        {
            return direction;
        }
    }

    private void UpdateDismissDropZone(IDragSourceReference? dragged)
    {
        WorldUnit? unit = null;

        if (dragged is UnitGridSlotReference source && CanDisband(source))
        {
            unit = FindUnit(source);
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

    private void UpdateSpellDropZone(IDragSourceReference? dragged)
    {
        WorldItem? item = null;

        if (dragged is InventorySlotReference source)
        {
            item = GetStackItem(source);
        }

        if (visitingStack is null || item is null)
        {
            SpellDropZone.Hide();

            return;
        }

        ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

        if (definition.Effect is SpellItemEffect && CanUseItem(visitingStack, item))
        {
            SpellDropZone.Show(Tr("Use {0}", GameModel.Texts.GetGlobalText(definition.NameTextId).Text));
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

    private WorldUseItemCommand? BuildUseItemCommand(InventorySlotReference source, UnitGridSlotReference target)
    {
        WorldUnitGroup? itemGroup = ResolveGroup(source.Inventory);
        WorldUnitGroup? unitGroup = ResolveGroup(GetGridType(target.Grid));
        WorldItem? item = source.Inventory.GetItem(source.Index);
        WorldUnit? unit = FindUnit(target);

        if (itemGroup is not null && unitGroup is not null && item is not null && unit is not null)
        {
            return new WorldUseItemCommand(itemGroup, item.Id, new WorldItemTarget.Unit(unitGroup, unit.Id));
        }
        else
        {
            return null;
        }
    }

    private IWorldCommand<Empty>? BuildMoveCommand(UnitGridSlotReference source, UnitGridSlotReference target)
    {
        WorldUnit? unit = FindUnit(source);

        if (unit is null)
        {
            return null;
        }

        CityUnitGridType sourceType = GetGridType(source.Grid);
        CityUnitGridType targetType = GetGridType(target.Grid);

        if (sourceType == targetType)
        {
            WorldUnitGroup? group = ResolveGroup(sourceType);

            if (group is not null)
            {
                return new WorldRepositionUnitCommand(group, unit.Id, target.Position);
            }
            else
            {
                return null;
            }
        }
        else if (visitingStack is not null)
        {
            WorldUnitGroup stackTarget = new WorldUnitGroup.Stack(visitingStack.Id);
            WorldUnitGroup fortificationTarget = new WorldUnitGroup.Fortification(fortificationId);

            WorldTransferUnitCommand command;
            if (sourceType == CityUnitGridType.Stack)
            {
                command = new WorldTransferUnitCommand(stackTarget, fortificationTarget, unit.Id, target.Position);
            }
            else
            {
                command = new WorldTransferUnitCommand(fortificationTarget, stackTarget, unit.Id, target.Position);
            }

            return command;
        }
        else
        {
            return null;
        }
    }

    private void RefreshView()
    {
        fortification = ResolveFortification();

        if (fortification is null)
        {
            visitingStack = null;
            Screen.Close();

            return;
        }

        visitingStack = ResolveVisitingStack(fortification);
        cityIds = ResolveCityIds();
        cityInfo = ResolveCityInfo();
        stackInfo = ResolveStackInfo(visitingStack);
        garrisonInfo = ResolveGarrisonInfo();

        UnitGrid<WorldUnit> garrison = fortification.Garrison;
        UnitGrid<WorldUnit> stackUnits = visitingStack?.Units ?? UnitGrid<WorldUnit>.Empty;
        WorldInventory stackInventory = visitingStack?.Inventory ?? WorldInventory.Empty;
        IDragSourceReference? dragged = DragDrop.Dragged;

        if (visitingStack is not null)
        {
            StackLeaderViewModel leader = StackLeaderViewModel.Create(
                Screen, visitingStack, stackInfo, WorldState.Players[visitingStack.OwnerId], GameModel.Definitions, GameModel.Texts, GameModel.Stats);

            Leader = leader;
            StackGridTitle = Tr("{0}'s party", leader.Title);
            HasStack = true;
        }
        else
        {
            Leader = null;
            StackGridTitle = string.Empty;
            HasStack = false;
        }

        WorldPlayer player = WorldState.Players[ViewPlayerId];
        InventoryTransfer.Update(stackInventory, fortification.Inventory, player.Resources, BuildTransferHighlight(dragged));

        StackLeadership = FormatStackLeadership(stackInfo);
        GarrisonCapacity = FormatGarrisonCapacity(garrisonInfo);
        StackGrid.Update(stackUnits, showsPurchaseHints: false, BuildUnitHighlight(StackGrid, stackUnits, dragged));
        GarrisonGrid.Update(garrison, showsPurchaseHints: true, BuildUnitHighlight(GarrisonGrid, garrison, dragged));
        TargetPrices = BuildTargetPrices(dragged);

        if (TargetedAction is not null)
        {
            TargetingPromptText = FormatTargetingPrompt(TargetedAction.Value);
        }
        else
        {
            TargetingPromptText = null;
        }

        CityTitle = GameModel.Texts.GetScenarioText(fortification.NameTextId);
        CitySummary = FormatCitySummary(fortification);
        GarrisonSummary = FormatGarrisonSummary(garrisonInfo);
        CityStats = BuildCityStats(cityInfo);
        CityImageKey = ResolveCityImageKey(fortification);
        CapitalScene = BuildCapitalScene(fortification);
        UpgradeLabel = FormatUpgradeLabel(cityInfo.Growth);
        UpgradeCost = ResolveUpgradeCost(cityInfo.Growth);

        UpgradeCommand.NotifyCanExecuteChanged();
        TransferAllCommand.NotifyCanExecuteChanged();

        UpdateSpellDropZone(dragged);
        UpdateDismissDropZone(dragged);
        UpdateUnitActionAvailability();
    }

    private bool CanExecuteActionOnSlot(UnitActionType type, UnitGridSlotReference slot)
    {
        if (GetActionError(type, cityInfo) is not null)
        {
            return false;
        }

        WorldUnit? unit = FindUnit(slot);
        return unit is not null && IsActionTarget(type, GetGridType(slot.Grid), unit.Id);
    }

    private bool CanExecuteActionAnywhere(UnitActionType type)
    {
        return GetActionError(type, cityInfo) is null && HasActionTarget(type);
    }

    private void UpdateUnitActionAvailability()
    {
        IsHealActionAvailable = CanExecuteActionAnywhere(UnitActionType.Heal);
        IsResurrectActionAvailable = CanExecuteActionAnywhere(UnitActionType.Resurrect);
        IsDismissActionAvailable = CanExecuteActionAnywhere(UnitActionType.Dismiss);
        IsLockTypeActionAvailable = CanExecuteActionAnywhere(UnitActionType.LockType);
    }

    private async Task UseSpellItemAsync(InventorySlotReference sourceSlot)
    {
        WorldItem? item = GetStackItem(sourceSlot);

        if (visitingStack is null || item is null)
        {
            return;
        }

        WorldUseItemCommand command = new(new WorldUnitGroup.Stack(visitingStack.Id), item.Id, Target: null);
        WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

        if (commandResult.Error is WorldCommandError.SpellTargetInvalid)
        {
            if (Game.RootScreen is WorldScreenViewModel world)
            {
                Screen.Close();
                world.SelectAction(new WorldCursorAction.UseItem(visitingStack.Id, item.Id));
            }
        }
        else if (await TryDispatchWorldActionAsync(command))
        {
            ItemDefinition definition = GameModel.Definitions.GetItem(item.DefinitionId);

            Game.PlaySound(ItemSoundResolver.ResolveWorld(definition.Category, GameModel.ModId));
            Screen.Close();
        }
        else
        {
            RefreshView();
        }
    }

    private WorldFortification? ResolveFortification()
    {
        if (WorldState.Fortifications.TryGetValue(fortificationId, out WorldFortification? resolved) &&
            resolved is (WorldCity or WorldCapital) &&
            resolved.Owner == ViewPlayerId)
        {
            return resolved;
        }
        else
        {
            return null;
        }
    }

    private WorldStack? ResolveVisitingStack(WorldFortification fortification)
    {
        WorldPlan plan = WorldPlan.For(WorldState);
        WorldStack? stack = plan.GetStackAt(fortification.Entrance);

        if (stack is not null && stack.OwnerId == ViewPlayerId)
        {
            return stack;
        }
        else
        {
            return null;
        }
    }

    private ImmutableArray<WorldFortificationId> ResolveCityIds()
    {
        ImmutableArray<WorldFortificationId>.Builder ids = ImmutableArray.CreateBuilder<WorldFortificationId>();

        foreach (WorldFortification candidate in WorldState.Fortifications.Values)
        {
            if (candidate is (WorldCity or WorldCapital) && candidate.Owner == ViewPlayerId)
            {
                ids.Add(candidate.Id);
            }
        }

        return ids.ToImmutable();
    }

    private static string FormatStackLeadership(WorldGetStackInfoCommand.Result info)
    {
        return $"{info.OccupiedLeadership} / {info.TotalLeadership}";
    }

    private static string FormatGarrisonCapacity(WorldGetGarrisonInfoCommand.Result info)
    {
        return $"{info.OccupiedCapacity} / {info.TotalCapacity}";
    }

    private TextSpans FormatCitySummary(WorldFortification fortification)
    {
        if (fortification is WorldCity city)
        {
            WorldCityDefinition definition = GameModel.Definitions.GetCity(city.DefinitionId);

            return TrSpans("City level: {0:*}", definition.Level);
        }
        else
        {
            return TrSpans("Capital");
        }
    }

    private static TextSpans FormatGarrisonSummary(WorldGetGarrisonInfoCommand.Result info)
    {
        return TrSpans("Garrison: {0:*} / {1:*}", info.OccupiedCapacity, info.TotalCapacity);
    }

    private static IReadOnlyList<StatRowViewModel> BuildCityStats(WorldGetCityInfoCommand.Result info)
    {
        return
        [
            new StatRowViewModel(IconMoniker.Armor, null, Tr("Armor"), new StatValueViewModel(TextSpans.FromText($"{info.ArmorBonus:+0;-0;0}"), 0), null, null, null),
            new StatRowViewModel(IconMoniker.Heal, null, Tr("Regeneration"), new StatValueViewModel(TextSpans.FromText(Tr("{0}%", info.Regeneration)), 0), null, null, null)
        ];
    }

    private WorldGetCityInfoCommand.Result ResolveCityInfo()
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetCityInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetCityInfoCommand(fortificationId));

        if (commandResult.Failed)
        {
            return new WorldGetCityInfoCommand.Result(Growth: null, HealError: null, ArmorBonus: 0, Regeneration: 0);
        }
        else
        {
            return commandResult.Data;
        }
    }

    private WorldGetStackInfoCommand.Result ResolveStackInfo(WorldStack? stack)
    {
        if (stack is not null)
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
        else
        {
            return new WorldGetStackInfoCommand.Result([], OccupiedLeadership: 0, TotalLeadership: 0);
        }
    }

    private WorldGetGarrisonInfoCommand.Result ResolveGarrisonInfo()
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetGarrisonInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetGarrisonInfoCommand(fortificationId));

        if (commandResult.Failed)
        {
            return new WorldGetGarrisonInfoCommand.Result([], OccupiedCapacity: 0, TotalCapacity: 0);
        }
        else
        {
            return commandResult.Data;
        }
    }

    private WorldUnitActionInfo? FindUnitInfo(CityUnitGridType gridType, WorldUnitId unitId)
    {
        ImmutableArray<WorldUnitActionInfo> units = gridType switch
        {
            CityUnitGridType.Stack => stackInfo.Units,
            CityUnitGridType.Garrison => garrisonInfo.Units
        };

        foreach (WorldUnitActionInfo unit in units)
        {
            if (unit.UnitId == unitId)
            {
                return unit;
            }
        }

        return null;
    }

    private static string FormatUpgradeLabel(WorldGetCityInfoCommand.Growth? growth)
    {
        if (growth is null)
        {
            return string.Empty;
        }
        else if (growth.Error == WorldCommandError.CityFullyUpgraded)
        {
            return Tr("City fully upgraded");
        }
        else
        {
            return Tr("Upgrade city");
        }
    }

    private static ResourceSetViewModel? ResolveUpgradeCost(WorldGetCityInfoCommand.Growth? growth)
    {
        if (growth is null || growth.Error == WorldCommandError.CityFullyUpgraded)
        {
            return null;
        }
        else
        {
            return new ResourceSetViewModel(growth.Cost, ResourceSetProjection.All);
        }
    }

    private WorldUnit? FindUnit(UnitGridSlotReference slot)
    {
        CityUnitGridType type = GetGridType(slot.Grid);

        if (type == CityUnitGridType.Stack)
        {
            return visitingStack?.Units[slot.Position];
        }
        else
        {
            return fortification?.Garrison[slot.Position];
        }
    }

    private WorldUnitGroup? ResolveGroup(CityUnitGridType type)
    {
        if (type == CityUnitGridType.Stack)
        {
            if (visitingStack is not null)
            {
                return new WorldUnitGroup.Stack(visitingStack.Id);
            }
            else
            {
                return null;
            }
        }
        else
        {
            return new WorldUnitGroup.Fortification(fortificationId);
        }
    }

    private WorldUnitGroup? ResolveGroup(InventoryViewModel inventory)
    {
        if (inventory == InventoryTransfer.Inventory)
        {
            return ResolveGroup(CityUnitGridType.Stack);
        }
        else
        {
            return ResolveGroup(CityUnitGridType.Garrison);
        }
    }

    private AssetSpriteKey? ResolveCityImageKey(WorldFortification fortification)
    {
        return fortification switch
        {
            WorldCapital capital => new AssetSpriteKey.CapitalImage(WorldState.Players[capital.OwnerId].Race) { ModId = GameModel.ModId },
            WorldCity city => new AssetSpriteKey.CityImage(city.DefinitionId.Level) { ModId = GameModel.ModId },
            WorldRuin => null
        };
    }

    private CapitalSceneViewModel? BuildCapitalScene(WorldFortification fortification)
    {
        if (fortification is WorldCapital capital)
        {
            WorldRace race = WorldState.Players[capital.OwnerId].Race;
            WorldPlayerBuildings buildings = WorldState.Players[capital.OwnerId].Buildings;

            return CapitalSceneViewModel.Create(
                Game.AssetMetadata,
                race,
                buildings.Acquired,
                constructedBuildingId: null,
                GameModel.Definitions,
                GameModel.Texts);
        }
        else
        {
            return null;
        }
    }
}
