using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Gallean.Client;

internal sealed partial class LeaderExportSelectScreenView : UserControl
{
    public LeaderExportSelectScreenView()
    {
        AvaloniaXamlLoader.Load(this);
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    private LeaderExportSelectScreenViewModel ViewModel => (LeaderExportSelectScreenViewModel)DataContext!;

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        // Gamepad-only mapping; real keyboard and mouse input keeps the default behavior.
        if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad || DataContext is not LeaderExportSelectScreenViewModel viewModel)
        {
            return;
        }

        // The gamepad A button is the universal confirm action: when focus sits on the leader
        // list (or anything that is not a button), A exports the selected leader. When a button
        // (Cancel, Export) has focus, A is left to activate that button instead.
        if (e.Key == Key.Enter && e.Source is not Button)
        {
            if (viewModel.ExportCommand.CanExecute(null))
            {
                viewModel.ExportCommand.Execute(null);
                e.Handled = true;
            }
        }
        // The gamepad B button is the universal cancel action; a focused Cancel button keeps it.
        else if (e.Key == Key.Escape && e.Source is not Button)
        {
            viewModel.CloseCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnLeaderDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control { DataContext: LeaderExportLeaderViewModel leader })
        {
            ViewModel.SelectedLeader = leader;

            if (ViewModel.ExportCommand.CanExecute(null))
            {
                ViewModel.ExportCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}
