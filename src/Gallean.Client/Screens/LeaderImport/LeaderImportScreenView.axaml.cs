using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Gallean.Client;

internal sealed partial class LeaderImportScreenView : UserControl
{
    public LeaderImportScreenView()
    {
        AvaloniaXamlLoader.Load(this);
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    private LeaderImportScreenViewModel ViewModel => (LeaderImportScreenViewModel)DataContext!;

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        // Gamepad-only mapping; real keyboard and mouse input keeps the default behavior.
        if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad || DataContext is not LeaderImportScreenViewModel viewModel)
        {
            return;
        }

        if (e.Key == GamepadVirtualKeys.Triangle)
        {
            // The gamepad square button deletes the selected leader (asks for confirmation).
            if (viewModel.DeleteCommand.CanExecute(null))
            {
                viewModel.DeleteCommand.Execute(null);
                e.Handled = true;
            }
        }
        // The gamepad A button is the universal confirm action: when focus sits on the leader
        // list (or anything that is not a button), A imports the selected leader. When a button
        // (Delete, Cancel, Import) has focus, A is left to activate that button instead.
        else if (e.Key == Key.Enter && e.Source is not Button)
        {
            if (viewModel.ImportCommand.CanExecute(null))
            {
                viewModel.ImportCommand.Execute(null);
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
        if (e.Source is Control { DataContext: LeaderImportLeaderViewModel leader })
        {
            ViewModel.SelectedLeader = leader;

            if (ViewModel.ImportCommand.CanExecute(null))
            {
                ViewModel.ImportCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}
