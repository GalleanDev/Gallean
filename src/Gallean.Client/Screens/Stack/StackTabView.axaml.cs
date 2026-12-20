using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using Gallean.Client.Texts;

namespace Gallean.Client;

internal sealed partial class StackTabView : UserControl
{
    private UnitGridSlotReference? focusedUnitSlot;
    private UnitGridSlotReference? hoveredUnitSlot;
    private WorldItemId? focusedItemId;
    private WorldItemId? hoveredItemId;
    private StackTabViewModel? subscribedViewModel;
    private IDisposable? topLevelKeyDownSubscription;

    public StackTabView()
    {
        InitializeComponent();

        DragDropBehavior.Attach(this);
        AddHandler(GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, true);
        AddHandler(LostFocusEvent, OnLostFocus, RoutingStrategies.Bubble, true);
        AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel, true);
        AddHandler(PointerExitedEvent, OnPointerExited, RoutingStrategies.Direct, true);
        AddHandler(PointerPressedEvent, OnTargetingPointerPressed, RoutingStrategies.Bubble);
        AddHandler(PointerReleasedEvent, OnItemPointerReleased, RoutingStrategies.Bubble, true);
    }

    private StackTabViewModel? CurrentViewModel => DataContext as StackTabViewModel;
    private StackTabViewModel ViewModel => (StackTabViewModel)DataContext!;

    internal RadialMenu ActionWheel => RadialMenu;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (RadialMenu is { } wheel)
        {
            wheel.IsVisible = false;
        }

        focusedUnitSlot = null;
        hoveredUnitSlot = null;
        focusedItemId = null;
        hoveredItemId = null;

        if (subscribedViewModel is not null)
        {
            subscribedViewModel.FocusSlotRequested -= OnFocusSlotRequested;
            subscribedViewModel = null;
        }

        if (CurrentViewModel is { } viewModel)
        {
            subscribedViewModel = viewModel;
            viewModel.FocusSlotRequested += OnFocusSlotRequested;

            if (this.IsAttachedToVisualTree())
            {
                ScheduleInitialFocus();
            }
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        GamepadViewRegistry.Register(this);
        topLevelKeyDownSubscription = this.SubscribeKeyDown(OnGamepadKeyDown);
        ScheduleInitialFocus();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        GamepadViewRegistry.Unregister(this);
        topLevelKeyDownSubscription?.Dispose();
        topLevelKeyDownSubscription = null;
        RadialMenu.IsVisible = false;
        focusedUnitSlot = null;
        hoveredUnitSlot = null;
        focusedItemId = null;
        hoveredItemId = null;
    }

    private void ScheduleInitialFocus()
    {
        Dispatcher.UIThread.Post(FocusInitialUnitSlot, DispatcherPriority.Loaded);
    }

    private void FocusInitialUnitSlot()
    {
        if (!this.IsAttachedToVisualTree() ||
            CurrentViewModel is not { IsSelected: true, TargetedAction: null, TargetedItemId: null } viewModel ||
            !ReferenceEquals(viewModel.Screen.Game.TopScreen, viewModel.Screen))
        {
            return;
        }

        if (viewModel.GetInitialFocusSlot() is { } targetSlot)
        {
            RefocusUnitSlot(targetSlot);
        }
    }

    internal void OpenRadialMenu()
    {

        if (CurrentViewModel is not { IsSelected: true } viewModel || viewModel.IsTargeting)
        {
            RadialMenu.IsVisible = false;
            return;
        }

        if (TryOpenItemWheel(viewModel, hoveredItemId ?? focusedItemId))
        {
            return;
        }

        UnitGridSlotReference? reference = hoveredUnitSlot ?? focusedUnitSlot;
        UnitGridSlotViewModel? slot = reference?.Grid.Slots.FirstOrDefault(item => item.Reference == reference);
        List<RadialOption> options = [];
        if (slot?.UnitId is { } unitId)
        {
            UnitGridSlotReference target = slot.Reference;
            options.Add(UnitOption(StackTabViewModel.UnitActionType.Dismiss, IconMoniker.Delete, "Dismiss unit"));
            options.Add(UnitOption(StackTabViewModel.UnitActionType.LockType, IconMoniker.Locked, "Lock unit type"));

            RadialOption UnitOption(StackTabViewModel.UnitActionType action, IconMoniker icon, string label) =>
                new(icon, TextKey.For(label).Translation, new AsyncRelayCommand(
                    () => viewModel.TryExecuteUnitMenuActionAsync(action, target, unitId),
                    () => viewModel.CanExecuteUnitMenuAction(action, target, unitId)));
        }

        if (options.Count == 0)
        {
            RadialMenu.IsVisible = false;
            return;
        }

        RadialMenu.Open(options, slot?.FaceKey, slot?.Details?.Name);
    }

    private bool TryOpenItemWheel(StackTabViewModel viewModel, WorldItemId? source)
    {
        if (source is not { } itemId)
        {
            return false;
        }

        List<RadialOption> options = [];

        if (viewModel.CanUseItemOnUnit(itemId))
        {
            options.Add(new RadialOption(
                IconMoniker.Potion,
                Tr("Use on unit"),
                new RelayCommand(() => viewModel.BeginUseItem(itemId))));
        }

        foreach (LeaderEquipmentSlot slot in Enum.GetValues<LeaderEquipmentSlot>())
        {
            if (viewModel.CanEquipItemInSlot(itemId, slot))
            {
                options.Add(new RadialOption(
                    SlotIcon(slot),
                    Tr("Hand to leader: {0}", LeaderEquipmentSlotFormatter.FormatName(slot, viewModel.GameModel.Texts)),
                    new AsyncRelayCommand(() => viewModel.EquipItemInSlotAsync(itemId, slot))));
            }
        }

        if (options.Count == 0)
        {
            return false;
        }

        InventoryItemViewModel? item = FindItemViewModel(viewModel, itemId);
        RadialMenu.Open(options, item?.SpriteKey, item?.Name);

        return true;
    }

    private static InventoryItemViewModel? FindItemViewModel(StackTabViewModel viewModel, WorldItemId itemId)
    {
        return viewModel.InventoryTransfer.Inventory.Items.FirstOrDefault(item => item.ItemId == itemId) ??
               viewModel.InventoryTransfer.OtherInventory.Items.FirstOrDefault(item => item.ItemId == itemId);
    }

    private static IconMoniker SlotIcon(LeaderEquipmentSlot slot) => slot switch
    {
        LeaderEquipmentSlot.Banner => IconMoniker.Banner,
        LeaderEquipmentSlot.Tome => IconMoniker.Tome,
        LeaderEquipmentSlot.Boots => IconMoniker.Boot,
        LeaderEquipmentSlot.Artifact1 or LeaderEquipmentSlot.Artifact2 => IconMoniker.Artifact,
        _ => IconMoniker.BattleItem
    };

    private void OnFocusSlotRequested(UnitGridSlotReference targetSlot)
    {
        Dispatcher.UIThread.Post(() => RefocusUnitSlot(targetSlot), DispatcherPriority.Loaded);
    }

    private void RefocusUnitSlot(UnitGridSlotReference slotReference)
    {
        if (this.IsAttachedToVisualTree())
            UnitGridHelper.RefocusSlot(this, slotReference);
    }

    private void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        focusedUnitSlot = FindUnitSlotReference(e.Source);
        focusedItemId = focusedUnitSlot is null ? FindInventoryItemId(e.Source) : null;
        hoveredUnitSlot = null;
        hoveredItemId = null;
    }

    private void OnLostFocus(object? sender, FocusChangedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Visual focused &&
            this.IsVisualAncestorOf(focused))
        {
            return;
        }

        focusedUnitSlot = null;
        focusedItemId = null;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        UnitGridSlotReference? slot = FindUnitSlotReference(e.Source);
        WorldItemId? itemId = slot is null ? FindInventoryItemId(e.Source) : null;

        if (slot != hoveredUnitSlot)
        {
            hoveredUnitSlot = slot;
        }

        if (itemId != hoveredItemId)
        {
            hoveredItemId = itemId;
        }
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        if (hoveredUnitSlot is not null)
        {
            hoveredUnitSlot = null;
        }

        if (hoveredItemId is not null)
        {
            hoveredItemId = null;
        }
    }

    private static UnitGridSlotReference? FindUnitSlotReference(object? source)
        => UnitGridHelper.FindSlotReference(source);

    private static WorldItemId? FindInventoryItemId(object? source)
    {
        for (Visual? current = source as Visual; current is not null; current = current.GetVisualParent())
        {
            if (current is Button { DataContext: InventoryItemViewModel item })
            {
                return item.ItemId;
            }
        }

        return null;
    }

    private void OnTargetingPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (ViewModel.IsTargeting)
        {
            e.Handled = true;

            ViewModel.CancelTargetingCommand.Execute(null);
        }
        else if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed &&
                 TryOpenItemWheel(ViewModel, FindInventoryItemId(e.Source)))
        {
            e.Handled = true;
        }
    }

    private void OnInventoryDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is StyledElement { DataContext: InventoryItemViewModel item })
        {
            e.Handled = true;

            item.InvokeAsync().FileAndForget();
        }
    }

    private void OnBagDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is StyledElement { DataContext: InventoryItemViewModel item })
        {
            e.Handled = true;

            ViewModel.InventoryTransfer.TransferItemAsync(item.GroupReference).FileAndForget();
        }
    }

    private void OnGamepadKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled ||
            e.KeyDeviceType != KeyDeviceType.Gamepad ||
            RadialMenu.IsVisible ||
            CurrentViewModel is not { IsSelected: true } viewModel ||
            !ReferenceEquals(viewModel.Screen.Game.TopScreen, viewModel.Screen))
        {
            return;
        }

        if (e.Key == GamepadVirtualKeys.RightShoulder)
        {
            CycleInventoryFilter(viewModel, 1);
            e.Handled = true;
            return;
        }

        if (e.Key == GamepadVirtualKeys.LeftShoulder)
        {
            CycleInventoryFilter(viewModel, -1);
            e.Handled = true;
            return;
        }

        if ((viewModel.TargetedItemId is not null || viewModel.GiftItemId is not null) &&
            e.Key is Key.Up or Key.Down or Key.Left or Key.Right)
        {
            MoveItemTargetFocus(e.Key);
            e.Handled = true;
            return;
        }

        if (e.Key != Key.Enter ||
            TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not Button button ||
            !this.IsVisualAncestorOf(button))
        {
            return;
        }

        switch (button.DataContext)
        {
            case InventoryItemViewModel item when ReferenceEquals(item.Inventory, viewModel.InventoryTransfer.Inventory):
                e.Handled = true;
                viewModel.SelectInventoryItem(item.ItemId);
                ScheduleInventoryTargetFocus(viewModel);
                break;

            case LeaderEquipmentSlotViewModel slot when viewModel.CanGiveSelectedItem(slot.Slot):
                e.Handled = true;
                viewModel.GiveSelectedItemAsync(slot.Slot).FileAndForget();
                break;
        }
    }

    private void CycleInventoryFilter(StackTabViewModel viewModel, int direction)
    {
        InventoryViewModel inventory = viewModel.InventoryTransfer.Inventory;
        WorldItemId? focusedItemId = null;

        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is StyledElement { DataContext: InventoryItemViewModel item } &&
            ReferenceEquals(item.Inventory, inventory))
        {
            focusedItemId = item.ItemId;
        }

        inventory.SelectAdjacentFilter(direction);

        if (focusedItemId is not { } currentId || inventory.Items.Count == 0)
        {
            return;
        }

        WorldItemId targetId = inventory.Items.Any(candidate => candidate.ItemId == currentId)
            ? currentId
            : inventory.Items[0].ItemId;
        Dispatcher.UIThread.Post(() => FocusInventoryItem(targetId), DispatcherPriority.Loaded);
    }

    private void MoveItemTargetFocus(Key direction)
    {
        List<Button> targets = [];

        foreach (Button button in this.GetVisualDescendants().OfType<Button>())
        {
            if (!button.IsEffectivelyVisible || !button.IsEffectivelyEnabled)
            {
                continue;
            }

            if (button.DataContext is UnitGridSlotViewModel { IsHighlighted: true } ||
                button.DataContext is LeaderEquipmentSlotViewModel { IsHighlighted: true })
            {
                targets.Add(button);
            }
        }

        if (targets.Count == 0)
        {
            return;
        }

        Visual? current = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual;

        Button? next = current is null ? null : FindItemTargetInDirection(current, targets, direction);

        if (next is null && (current is not Button currentButton || !targets.Contains(currentButton)))
        {
            next = targets[0];
        }

        next?.Focus(NavigationMethod.Directional);
    }

    private Button? FindItemTargetInDirection(Visual origin, IReadOnlyList<Button> targets, Key direction)
    {
        if (!TryGetCenter(origin, out Point from))
        {
            return null;
        }

        (double dirX, double dirY) = direction switch
        {
            Key.Left => (-1d, 0d),
            Key.Right => (1d, 0d),
            Key.Up => (0d, -1d),
            Key.Down => (0d, 1d),
            _ => (0d, 0d)
        };

        Button? best = null;
        double bestScore = double.MaxValue;

        foreach (Button candidate in targets)
        {
            if (ReferenceEquals(candidate, origin) || !TryGetCenter(candidate, out Point center))
            {
                continue;
            }

            double dx = center.X - from.X;
            double dy = center.Y - from.Y;
            double primary = dx * dirX + dy * dirY;

            if (primary <= 0.5)
            {
                continue;
            }

            double secondary = Math.Abs(dx * dirY - dy * dirX);
            double score = secondary * 4 + primary;

            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }

    private bool TryGetCenter(Visual visual, out Point center)
    {
        Point? point = visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), this);

        if (point is not { } value)
        {
            center = default;
            return false;
        }

        center = value;
        return true;
    }

    private void FocusInventoryItem(WorldItemId itemId)
    {
        if (!this.IsAttachedToVisualTree())
        {
            return;
        }

        foreach (Button button in this.GetVisualDescendants().OfType<Button>())
        {
            if (button.IsEffectivelyVisible &&
                button.IsEffectivelyEnabled &&
                button.DataContext is InventoryItemViewModel item &&
                item.ItemId == itemId)
            {
                button.Focus(NavigationMethod.Directional);
                return;
            }
        }
    }

    private void ScheduleInventoryTargetFocus(StackTabViewModel viewModel)
    {
        if (!viewModel.IsTargeting)
        {
            return;
        }

        Dispatcher.UIThread.Post(() => FocusInventoryTarget(viewModel), DispatcherPriority.Loaded);
    }

    private void FocusInventoryTarget(StackTabViewModel viewModel)
    {
        if (!viewModel.IsTargeting || !this.IsAttachedToVisualTree())
        {
            return;
        }

        Button? unitButton = null;
        int bestRow = int.MaxValue;
        int bestColumn = int.MaxValue;

        foreach (Button button in this.GetVisualDescendants().OfType<Button>())
        {
            if (button.IsEffectivelyVisible &&
                button.IsEffectivelyEnabled &&
                button.DataContext is UnitGridSlotViewModel { IsHighlighted: true } slot &&
                (slot.Row < bestRow || (slot.Row == bestRow && slot.Column < bestColumn)))
            {
                unitButton = button;
                bestRow = slot.Row;
                bestColumn = slot.Column;
            }
        }

        if (unitButton is not null)
        {
            unitButton.Focus(NavigationMethod.Directional);
            return;
        }

        foreach (LeaderEquipmentSlotViewModel equipment in viewModel.Equipment.Slots)
        {
            if (!equipment.IsHighlighted)
            {
                continue;
            }

            foreach (Button button in this.GetVisualDescendants().OfType<Button>())
            {
                if (button.IsEffectivelyVisible &&
                    button.IsEffectivelyEnabled &&
                    button.DataContext is LeaderEquipmentSlotViewModel slot &&
                    slot.Slot == equipment.Slot)
                {
                    button.Focus(NavigationMethod.Directional);
                    return;
                }
            }
        }
    }

    private void OnInventoryFilterKeyDown(object? sender, KeyEventArgs e)
    {
        if (sender is ComboBox { IsDropDownOpen: true } comboBox && IsFilterHotkey(e.Key))
        {
            comboBox.IsDropDownOpen = false;
        }
    }

    private static bool IsFilterHotkey(Key key)
    {
        return key is Key.OemTilde or >= Key.D1 and <= Key.D9 or >= Key.NumPad1 and <= Key.NumPad9;
    }

    private void OnItemPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Left &&
            e.KeyModifiers.HasFlag(KeyModifiers.Control) &&
            e.Source is StyledElement element)
        {
            switch (element.DataContext)
            {
                case InventoryItemViewModel item:
                    e.Handled = true;
                    ViewModel.EquipItemAsync(item.Reference).FileAndForget();
                    break;

                case LeaderEquipmentSlotViewModel slot:
                    e.Handled = true;
                    ViewModel.UnequipItemAsync(slot.Reference).FileAndForget();
                    break;
            }
        }
    }
}
