using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Gallean.Client;

internal sealed partial class BuildingTabView : UserControl
{
    private const double DetailsGap = 36;
    private const double DetailsRise = 6;

    private BuildingTabViewModel? subscribedViewModel;
    private IDisposable? topLevelKeyDownSubscription;

    public BuildingTabView()
    {
        InitializeComponent();
    }

    private BuildingTabViewModel? CurrentViewModel => DataContext as BuildingTabViewModel;
    private BuildingTabViewModel ViewModel => (BuildingTabViewModel)DataContext!;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (subscribedViewModel is not null)
        {
            subscribedViewModel.PropertyChanged -= OnViewModelPropertyChanged;
            subscribedViewModel.SetGamepadConnected(false);
            subscribedViewModel = null;
        }

        if (CurrentViewModel is { } viewModel)
        {
            subscribedViewModel = viewModel;
            viewModel.PropertyChanged += OnViewModelPropertyChanged;

            if (this.IsAttachedToVisualTree())
            {
                SyncGamepadConnected();
                ScheduleRefocusSelectedBuilding();
            }
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        TopLevel? topLevel = TopLevel.GetTopLevel(this);

        if (topLevel is not null)
        {
            topLevelKeyDownSubscription = topLevel.AddDisposableHandler(KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
        }

        SyncGamepadConnected();
        ScheduleRefocusSelectedBuilding();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        topLevelKeyDownSubscription?.Dispose();
        topLevelKeyDownSubscription = null;
        CurrentViewModel?.SetGamepadConnected(false);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == GamepadScope.IsConnectedProperty)
        {
            SyncGamepadConnected();
            ScheduleRefocusSelectedBuilding();
        }
    }

    private void SyncGamepadConnected()
    {
        CurrentViewModel?.SetGamepadConnected(GamepadScope.GetIsConnected(this));
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(BuildingTabViewModel.SelectedBuilding) or
            nameof(BuildingTabViewModel.Graph) or
            nameof(BuildingTabViewModel.IsUiVisible))
        {
            ScheduleRefocusSelectedBuilding();
        }
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Handled ||
            e.KeyDeviceType != KeyDeviceType.Gamepad ||
            CurrentViewModel is not { IsSelected: true, IsInForeground: true } viewModel)
        {
            return;
        }

        if (!viewModel.IsUiVisible)
        {
            if (e.Key == Key.Enter)
            {
                viewModel.ShowUiCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right or GamepadVirtualKeys.Triangle)
            {
                e.Handled = true;
            }

            return;
        }

        if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right)
        {
            viewModel.MoveGamepadSelection(e.Key);
            RefocusSelectedBuilding();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            if (viewModel.ConstructCommand.CanExecute(null))
            {
                viewModel.ConstructCommand.Execute(null);
            }

            e.Handled = true;
        }
        else if (e.Key == GamepadVirtualKeys.Triangle)
        {
            viewModel.ToggleDetails();
            e.Handled = true;
        }
    }

    private void ScheduleRefocusSelectedBuilding()
    {
        if (!this.IsAttachedToVisualTree() || !GamepadScope.GetIsConnected(this))
        {
            return;
        }

        Dispatcher.UIThread.Post(RefocusSelectedBuilding, DispatcherPriority.Loaded);
    }

    private void RefocusSelectedBuilding()
    {
        if (!this.IsAttachedToVisualTree() ||
            !GamepadScope.GetIsConnected(this) ||
            CurrentViewModel is not { IsSelected: true, IsInForeground: true, IsUiVisible: true, SelectedBuilding: { } selected })
        {
            return;
        }

        foreach (Button button in this.GetVisualDescendants().OfType<Button>())
        {
            if (ReferenceEquals(button.DataContext, selected) &&
                button.IsEffectivelyVisible &&
                button.Focusable &&
                button.IsEffectivelyEnabled)
            {
                button.Focus();
                return;
            }
        }
    }

    private void OnSceneTapped(object? sender, TappedEventArgs e)
    {
        e.Handled = true;

        ViewModel.ShowUiCommand.Execute(null);
    }

    private static void PlaceDetails(CustomPopupPlacement placement)
    {
        placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideY;

        double factor = UiScaleDecorator.GetFactor(placement.Target);

        if (FitsOnRight(placement, DetailsGap * factor))
        {
            placement.Anchor = PopupAnchor.TopRight;
            placement.Gravity = PopupGravity.BottomRight;
            placement.Offset = new Point(DetailsGap * factor, -DetailsRise * factor);
        }
        else
        {
            placement.Anchor = PopupAnchor.TopLeft;
            placement.Gravity = PopupGravity.BottomLeft;
            placement.Offset = new Point(-DetailsGap * factor, -DetailsRise * factor);
        }
    }

    private static bool FitsOnRight(CustomPopupPlacement placement, double gap)
    {
        Visual target = placement.Target;
        TopLevel? topLevel = TopLevel.GetTopLevel(target);

        if (topLevel is null)
        {
            return true;
        }

        Point? rightEdge = target.TranslatePoint(new Point(target.Bounds.Width, 0), topLevel);

        if (rightEdge is null)
        {
            return true;
        }

        return rightEdge.Value.X + gap + placement.PopupSize.Width <= topLevel.ClientSize.Width;
    }
}
