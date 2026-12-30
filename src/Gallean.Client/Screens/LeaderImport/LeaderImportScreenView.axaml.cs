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
        GamepadActions.Attach(this,
            confirm: () => (DataContext as LeaderImportScreenViewModel)?.ImportCommand,
            cancel: () => (DataContext as LeaderImportScreenViewModel)?.CloseCommand);
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    private LeaderImportScreenViewModel ViewModel => (LeaderImportScreenViewModel)DataContext!;

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (!e.Handled && e.KeyDeviceType == KeyDeviceType.Gamepad &&
            e.Key == GamepadVirtualKeys.Triangle && DataContext is LeaderImportScreenViewModel viewModel &&
            viewModel.DeleteCommand.CanExecute(null))
        {
            viewModel.DeleteCommand.Execute(null);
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
