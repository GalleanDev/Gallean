using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;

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
        // Left/right cycles the player type (human/computer) of the focused race row, wrapping
        // around at the ends. When a button has focus, arrows are left to focus navigation.
        else if ((e.Key is Key.Left or Key.Right) && e.Source is not Button)
        {
            RaceSelectItemViewModel? race = FindRace(e.Source) ?? ViewModel.SelectedRace;

            if (race is not null)
            {
                ViewModel.CyclePlayerType(race, e.Key == Key.Right ? 1 : -1);
                e.Handled = true;
            }
        }
    }

    private static RaceSelectItemViewModel? FindRace(object? source)
    {
        for (Visual? current = source as Visual; current is not null; current = current.GetVisualParent())
        {
            if (current.DataContext is RaceSelectItemViewModel race)
            {
                return race;
            }
        }

        return null;
    }
}
