using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Gallean.Client;

internal sealed partial class RaceSelectScreenView : UserControl
{
    public RaceSelectScreenView()
    {
        AvaloniaXamlLoader.Load(this);
        GamepadActions.Attach(this, confirm: () => (DataContext as RaceSelectScreenViewModel)?.NextCommand,
            cancel: () => (DataContext as RaceSelectScreenViewModel)?.CloseCommand, excludeComboBox: true);
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        // Gamepad-only mapping; real keyboard and mouse input keeps the default behavior.
        if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad || DataContext is not RaceSelectScreenViewModel viewModel)
        {
            return;
        }

        // Left/right cycles the player type (human/computer) of the selected race row, wrapping
        // around at the ends. The highlighted selection is the user's cursor, so it stays the
        // target even when focus lags behind it (e.g. the D-pad overshot the list onto a button
        // and focus returned to a different row). When a button has focus, arrows are left to
        // focus navigation.
        if ((e.Key is Key.Left or Key.Right) && e.Source is not Button && viewModel.SelectedRace is { } race)
        {
            race.CyclePlayerType(e.Key == Key.Right ? 1 : -1);
            e.Handled = true;
        }
    }
}
