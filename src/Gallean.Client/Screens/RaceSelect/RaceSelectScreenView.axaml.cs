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
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        // Gamepad-only mapping; real keyboard and mouse input keeps the default behavior.
        if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad || DataContext is not RaceSelectScreenViewModel viewModel)
        {
            return;
        }

        // The gamepad A button is the universal confirm action. When focus sits on the race list
        // (or anything else without its own Enter behavior), A presses Next. When a button (Back,
        // Next) or the player type combo box has focus, A is left to that control instead.
        if (e.Key == Key.Enter && e.Source is not Button and not ComboBox)
        {
            if (viewModel.NextCommand.CanExecute(null))
            {
                viewModel.NextCommand.Execute(null);
                e.Handled = true;
            }
        }
        // The gamepad B button is the universal back action; a focused Back button keeps it.
        else if (e.Key == Key.Escape && e.Source is not Button)
        {
            if (viewModel.CloseCommand.CanExecute(null))
            {
                viewModel.CloseCommand.Execute(null);
                e.Handled = true;
            }
        }
        // Left/right cycles the player type (human/computer) of the selected race row, wrapping
        // around at the ends. The highlighted selection is the user's cursor, so it stays the
        // target even when focus lags behind it (e.g. the D-pad overshot the list onto a button
        // and focus returned to a different row). When a button has focus, arrows are left to
        // focus navigation.
        else if ((e.Key is Key.Left or Key.Right) && e.Source is not Button && viewModel.SelectedRace is { } race)
        {
            race.CyclePlayerType(e.Key == Key.Right ? 1 : -1);
            e.Handled = true;
        }
    }
}
