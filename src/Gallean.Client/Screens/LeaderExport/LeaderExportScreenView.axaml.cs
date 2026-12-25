using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Gallean.Client;

internal sealed partial class LeaderExportScreenView : UserControl
{
    public LeaderExportScreenView()
    {
        AvaloniaXamlLoader.Load(this);
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    private LeaderExportScreenViewModel ViewModel => (LeaderExportScreenViewModel)DataContext!;

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        // Gamepad-only mapping; real keyboard and mouse input keeps the default behavior.
        if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad || DataContext is not LeaderExportScreenViewModel viewModel)
        {
            return;
        }

        // The gamepad B button is the universal back action; a focused Back button keeps it.
        if (e.Key == Key.Escape && e.Source is not Button)
        {
            viewModel.CloseCommand.Execute(null);
            e.Handled = true;
        }
    }
}
