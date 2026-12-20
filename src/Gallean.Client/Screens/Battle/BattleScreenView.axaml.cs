using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using System.Windows.Input;

namespace Gallean.Client;

internal sealed partial class BattleScreenView : UserControl
{
    private const double ItemPopupGap = 12;
    private const double UnitDetailsGap = 16;

    private BattleScreenViewModel? subscribedViewModel;
    private IDisposable? topLevelKeyDownSubscription;
    private IDisposable? topLevelKeyUpSubscription;
    private bool gamepadUnitDetailsOpen;

    public BattleScreenView()
    {
        InitializeComponent();
        DragDropBehavior.Attach(this);

        Battlefield.AddHandler(PointerPressedEvent, OnBattlefieldPointerPressed, RoutingStrategies.Bubble, true);
        Battlefield.AddHandler(PointerReleasedEvent, OnBattlefieldPointerReleased, RoutingStrategies.Bubble, true);
        Battlefield.AddHandler(PointerCaptureLostEvent, OnBattlefieldPointerCaptureLost, RoutingStrategies.Bubble, true);
    }

    private BattleScreenViewModel? CurrentViewModel => DataContext as BattleScreenViewModel;
    private BattleScreenViewModel ViewModel => (BattleScreenViewModel)DataContext!;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (subscribedViewModel is not null)
        {
            subscribedViewModel.SetGamepadConnected(false);
            subscribedViewModel = null;
        }

        if (CurrentViewModel is { } viewModel)
        {
            subscribedViewModel = viewModel;
            viewModel.SetGamepadConnected(GamepadScope.GetIsConnected(this));
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        topLevelKeyDownSubscription = this.SubscribeKeyDown(OnKeyDownTunnel);
        topLevelKeyUpSubscription = this.SubscribeKeyUp(OnKeyUpTunnel);
        CurrentViewModel?.SetGamepadConnected(GamepadScope.GetIsConnected(this));
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        topLevelKeyDownSubscription?.Dispose();
        topLevelKeyDownSubscription = null;
        topLevelKeyUpSubscription?.Dispose();
        topLevelKeyUpSubscription = null;
        HideGamepadUnitDetails();
        CurrentViewModel?.SetGamepadConnected(false);
        RadialMenu.IsVisible = false;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == GamepadScope.IsConnectedProperty)
        {
            CurrentViewModel?.SetGamepadConnected(GamepadScope.GetIsConnected(this));
        }
    }

    internal bool IsRadialMenuOpen => RadialMenu.IsVisible;

    internal RadialMenu ActionWheel => RadialMenu;

    internal void OpenRadialMenu(bool forTurn)
    {
        if (DataContext is not BattleScreenViewModel viewModel ||
            !ReferenceEquals(viewModel.Game.TopScreen, viewModel) ||
            viewModel.TransitionState is not null ||
            viewModel.SideSwitchState is not null ||
            viewModel.IsBattleOver)
        {
            return;
        }

        if (forTurn)
        {
            RadialMenu.Open(
            [
                new(IconMoniker.Wait, TextKey.For("Wait").Translation, viewModel.WaitCommand),
                new(IconMoniker.Skip, TextKey.For("Skip").Translation, viewModel.SkipCommand),
                new(IconMoniker.Retreat, TextKey.For("Retreat").Translation, viewModel.RetreatCommand),
                new(IconMoniker.Defend, TextKey.For("Defend").Translation, viewModel.DefendCommand),
                BattleItemOption(viewModel, LeaderEquipmentSlot.Battle1, "1"),
                BattleItemOption(viewModel, LeaderEquipmentSlot.Battle2, "2")
            ]);
            return;
        }

        RadialMenu.Open(
        [
            new(IconMoniker.FastForward, TextKey.For("Instant resolve").Translation, viewModel.AutoResolveCommand),
            new(IconMoniker.Quest, TextKey.For("Battle log").Translation, viewModel.OpenLogCommand),
            new(IconMoniker.Exchange, TextKey.For("Switch sides").Translation, viewModel.SwitchSidesCommand),
            new(IconMoniker.Computer, TextKey.For("Auto-play").Translation, viewModel.ToggleAutoBattleCommand)
        ]);
    }

    private static RadialOption BattleItemOption(BattleScreenViewModel viewModel, LeaderEquipmentSlot slot, string badge)
    {
        bool canUse = false;

        foreach (BattleItemViewModel shown in viewModel.Items)
        {
            if (shown.Slot == slot)
            {
                canUse = shown.CanUse;
                break;
            }
        }

        ICommand? command = canUse
            ? slot == LeaderEquipmentSlot.Battle1 ? viewModel.SelectFirstItemCommand : viewModel.SelectSecondItemCommand
            : null;

        if (viewModel.FindCurrentBattleItem(slot) is not { } item)
        {
            return new(IconMoniker.BattleItem, LeaderEquipmentSlotFormatter.FormatName(slot, viewModel.GameModel.Texts), Command: null, Badge: badge);
        }

        return new(
            IconMoniker.BattleItem,
            ItemFormatter.FormatName(viewModel.GameModel.Definitions, viewModel.GameModel.Texts, item.ItemId, item.Charges),
            command,
            Sprite: ItemIconResolver.Resolve(viewModel.GameModel.Definitions, item.ItemId),
            Description: ItemFormatter.FormatDescription(viewModel.GameModel.Definitions, viewModel.GameModel.Texts, item.ItemId),
            Badge: badge);
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Handled ||
            e.KeyDeviceType != KeyDeviceType.Gamepad ||
            DataContext is not BattleScreenViewModel viewModel ||
            !ReferenceEquals(viewModel.Game.TopScreen, viewModel) ||
            viewModel.TransitionState is not null)
        {
            return;
        }

        // The battle outcome panel takes over: A is Continue, B falls back to TryClose.
        if (viewModel.IsBattleOver)
        {
            if (e.Key == Key.Enter && viewModel.ExitBattleCommand.CanExecute(null))
            {
                viewModel.ExitBattleCommand.Execute(null);
                e.Handled = true;
            }

            return;
        }

        if (RadialMenu.IsVisible)
        {
            if (e.Key == Key.Escape)
            {
                RadialMenu.IsVisible = false;
                e.Handled = true;
            }
            else if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right or Key.Enter)
            {
                e.Handled = true;
            }

            return;
        }

        if (e.Key == GamepadVirtualKeys.Triangle)
        {
            if (viewModel.SelectedTargetTile is { } tile && viewModel.TryShowUnitDetails(tile))
            {
                OpenGamepadUnitDetails(tile);
                gamepadUnitDetailsOpen = true;
            }

            e.Handled = true;
            return;
        }

        if (e.Key == GamepadVirtualKeys.Square)
        {
            // The gamepad square button is the quick battle action (instant resolve).
            if (viewModel.AutoResolveCommand.CanExecute(null))
            {
                viewModel.AutoResolveCommand.Execute(null);
                e.Handled = true;
            }

            return;
        }

        if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right)
        {
            viewModel.MoveGamepadTarget(e.Key);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter)
        {
            viewModel.InvokeGamepadTargetAsync().FileAndForget();
            e.Handled = true;
        }
    }

    private void OnKeyUpTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad || e.Key != GamepadVirtualKeys.Triangle)
        {
            return;
        }

        if (!gamepadUnitDetailsOpen)
        {
            return;
        }

        HideGamepadUnitDetails();
        e.Handled = true;
    }

    private void OpenGamepadUnitDetails(BattleGridTile tile)
    {
        foreach (Panel panel in this.GetVisualDescendants().OfType<Panel>())
        {
            if (panel.DataContext is BattleGridUnitViewModel unit &&
                unit.Tile == tile &&
                panel.Children.OfType<Popup>().Any())
            {
                SetDetailsOpen(panel, true);
                return;
            }
        }

        BattlefieldUnitDetails.IsOpen = true;
    }

    private void HideGamepadUnitDetails()
    {
        if (!gamepadUnitDetailsOpen)
        {
            return;
        }

        CurrentViewModel?.HideUnitDetails();
        BattlefieldUnitDetails.IsOpen = false;

        foreach (Panel panel in this.GetVisualDescendants().OfType<Panel>())
        {
            if (panel.DataContext is BattleGridUnitViewModel)
            {
                SetDetailsOpen(panel, false);
            }
        }

        gamepadUnitDetailsOpen = false;
    }

    private void OnBattlefieldPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(this);

        if (point.Properties.IsRightButtonPressed && ViewModel.InspectedUnit is not null)
        {
            BattlefieldUnitDetails.IsOpen = true;
        }
    }

    private void OnBattlefieldPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Right)
        {
            BattlefieldUnitDetails.IsOpen = false;
        }
    }

    private void OnBattlefieldPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        BattlefieldUnitDetails.IsOpen = false;
    }

    private void OnUnitFacePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control { DataContext: BattleUnitCardViewModel unit } control)
        {
            PointerPoint point = e.GetCurrentPoint(this);

            if (point.Properties.IsRightButtonPressed)
            {
                ViewModel.ShowUnitDetails(unit.UnitId);
                BattlefieldUnitDetails.IsOpen = true;
                e.Pointer.Capture(control);
                e.Handled = true;
            }
        }
    }

    private void OnUnitFacePointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Right)
        {
            ViewModel.HideUnitDetails();
            BattlefieldUnitDetails.IsOpen = false;
        }
    }

    private void OnUnitFacePointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        ViewModel.HideUnitDetails();
        BattlefieldUnitDetails.IsOpen = false;
    }

    private void OnGridUnitPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control { DataContext: BattleGridUnitViewModel unit } control)
        {
            PointerPoint point = e.GetCurrentPoint(this);

            if (point.Properties.IsRightButtonPressed)
            {
                ViewModel.ShowUnitDetails(unit.UnitId);
                SetDetailsOpen(control, true);
                e.Pointer.Capture(control);
                e.Handled = true;
            }
            else if (point.Properties.IsLeftButtonPressed)
            {
                ViewModel.ClickAsync(unit.Tile).FileAndForget();
                e.Handled = true;
            }
        }
    }

    private void OnGridUnitPointerMoved(object? sender, PointerEventArgs e)
    {
        if (sender is Control { DataContext: BattleGridUnitViewModel unit })
        {
            ViewModel.Hover(unit.Tile);
        }
    }

    private void OnGridTilePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control { DataContext: BattleGridTileViewModel tile } control)
        {
            PointerPoint point = e.GetCurrentPoint(this);

            if (point.Properties.IsRightButtonPressed)
            {
                if (ViewModel.TryShowUnitDetails(tile.Tile))
                {
                    SetDetailsOpen(control, true);
                    e.Pointer.Capture(control);
                    e.Handled = true;
                }
            }
            else if (point.Properties.IsLeftButtonPressed)
            {
                ViewModel.ClickAsync(tile.Tile).FileAndForget();
                e.Handled = true;
            }
        }
    }

    private void OnGridTilePointerMoved(object? sender, PointerEventArgs e)
    {
        if (sender is Control { DataContext: BattleGridTileViewModel tile })
        {
            ViewModel.Hover(tile.Tile);
        }
    }

    private void OnGridPointerExited(object? sender, PointerEventArgs e)
    {
        if (e.Pointer.Captured is null)
        {
            ViewModel.Hover(null);
        }
    }

    private void OnGridPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Right)
        {
            ViewModel.HideUnitDetails();
            SetDetailsOpen(sender, false);
        }
    }

    private void OnGridPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        ViewModel.HideUnitDetails();
        SetDetailsOpen(sender, false);
    }

    private void OnItemPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control { DataContext: BattleItemViewModel item } control)
        {
            PointerPoint point = e.GetCurrentPoint(this);

            if (point.Properties.IsRightButtonPressed)
            {
                ViewModel.ShowItemDetails(item.Slot);
                SetDetailsOpen(control, true);
                e.Pointer.Capture(control);
                e.Handled = true;
            }
        }
    }

    private void OnItemPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Right)
        {
            ViewModel.HideItemDetails();
            SetDetailsOpen(sender, false);
        }
    }

    private void OnItemPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        ViewModel.HideItemDetails();
        SetDetailsOpen(sender, false);
    }

    private static void SetDetailsOpen(object? sender, bool isOpen)
    {
        if (sender is Panel panel)
        {
            foreach (Popup popup in panel.Children.OfType<Popup>())
            {
                popup.IsOpen = isOpen;
            }
        }
    }

    private static void PlaceAboveItem(CustomPopupPlacement placement)
    {
        Visual target = placement.Target;
        BattleItemVisual? item = target.FindDescendantOfType<BattleItemVisual>();
        Point? itemOrigin = item?.TranslatePoint(item.ContentDestination.TopLeft, target);
        double itemTop = itemOrigin?.Y ?? 0;

        placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideX | PopupPositionerConstraintAdjustment.SlideY;
        placement.Anchor = PopupAnchor.Top;
        placement.Gravity = PopupGravity.Top;
        placement.Offset = new Point(0, (itemTop - ItemPopupGap) * UiScaleDecorator.GetFactor(target));
    }

    private static void PlaceUnitDetails(CustomPopupPlacement placement)
    {
        placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideX | PopupPositionerConstraintAdjustment.SlideY;

        Visual target = placement.Target;
        TopLevel? topLevel = TopLevel.GetTopLevel(target);
        Visual? grid = target.FindAncestorOfType<ItemsControl>();

        if (topLevel is not null && grid is not null)
        {
            Matrix? unitTransform = target.TransformToVisual(topLevel);
            Matrix? gridTransform = grid.TransformToVisual(topLevel);

            if (unitTransform is not null && gridTransform is not null)
            {
                Rect unitRect = new(target.Bounds.Size);
                Rect gridRect = new(grid.Bounds.Size);
                Rect unitBounds = unitRect.TransformToAABB(unitTransform.Value);
                Rect gridBounds = gridRect.TransformToAABB(gridTransform.Value);
                double gap = UnitDetailsGap * UiScaleDecorator.GetFactor(target);

                if (unitBounds.Center.X < topLevel.ClientSize.Width / 2.0)
                {
                    placement.Anchor = PopupAnchor.Right;
                    placement.Gravity = PopupGravity.Right;
                    placement.Offset = new Point(gridBounds.Right - unitBounds.Right + gap, 0);
                }
                else
                {
                    placement.Anchor = PopupAnchor.Left;
                    placement.Gravity = PopupGravity.Left;
                    placement.Offset = new Point(gridBounds.Left - unitBounds.Left - gap, 0);
                }
            }
        }
    }
}
