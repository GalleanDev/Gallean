using Avalonia;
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
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel, true);
    }

    private RaceSelectScreenViewModel ViewModel => (RaceSelectScreenViewModel)DataContext!;

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        // Gamepad-only mapping; real keyboard and mouse input keeps the default behavior.
        if (e.KeyDeviceType != KeyDeviceType.Gamepad)
        {
            return;
        }

        // The gamepad A button is the universal confirm action. When focus sits on the race list
        // (or anything else without its own Enter behavior), A presses Next. When a button (Back,
        // Next) or the player type combo box has focus, A is left to that control instead.
        if (e.Key == Key.Enter && e.Source is not Button and not ComboBox)
        {
            if (ViewModel.NextCommand.CanExecute(null))
            {
                ViewModel.NextCommand.Execute(null);
                e.Handled = true;
            }
        }
        // Left/right cycles the player type (human/computer) of the selected race row, wrapping
        // around at the ends. The highlighted selection is the user's cursor, so it stays the
        // target even when focus lags behind it (e.g. the D-pad overshot the list onto a button
        // and focus returned to a different row). When a button has focus, arrows are left to
        // focus navigation.
        else if ((e.Key is Key.Left or Key.Right) && e.Source is not Button && ViewModel.SelectedRace is { } race)
        {
            ViewModel.CyclePlayerType(race, e.Key == Key.Right ? 1 : -1);
            e.Handled = true;
        }
    }
}
