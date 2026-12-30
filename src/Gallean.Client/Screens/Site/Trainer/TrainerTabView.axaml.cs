using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Gallean.Client;

internal sealed partial class TrainerTabView : UserControl
{
    private IDisposable? topLevelKeyDownSubscription;

    public TrainerTabView()
    {
        InitializeComponent();
        DragDropBehavior.Attach(this);
    }

    private TrainerTabViewModel? CurrentViewModel => DataContext as TrainerTabViewModel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        topLevelKeyDownSubscription = this.SubscribeKeyDown(OnGamepadKeyDown);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        topLevelKeyDownSubscription?.Dispose();
        topLevelKeyDownSubscription = null;
    }

    private void OnGamepadKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled ||
            e.KeyDeviceType != KeyDeviceType.Gamepad ||
            CurrentViewModel is not { IsSelected: true } viewModel ||
            !ReferenceEquals(viewModel.Screen.Game.TopScreen, viewModel.Screen))
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            // If the focused slot is already selected → second A press → train.
            // If not selected → let the default button handler run → SelectCommand → slot becomes selected.
            if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement()
                    is Button { DataContext: UnitGridSlotViewModel { IsSelected: true } })
            {
                if (viewModel.TrainCommand.CanExecute(null))
                {
                    viewModel.TrainCommand.Execute(null);
                }

                e.Handled = true;
            }
        }
        else if (e.Key == Key.Escape)
        {
            if (viewModel.ClearSelectionCommand.CanExecute(null))
            {
                viewModel.ClearSelectionCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}
