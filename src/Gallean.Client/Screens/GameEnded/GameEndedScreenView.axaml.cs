using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;

namespace Gallean.Client;

internal sealed partial class GameEndedScreenView : UserControl
{
    public GameEndedScreenView()
    {
        AvaloniaXamlLoader.Load(this);
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    private GameEndedScreenViewModel ViewModel => (GameEndedScreenViewModel)DataContext!;

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        // Gamepad-only mapping; real keyboard and mouse input keeps the default behavior.
        if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad || DataContext is not GameEndedScreenViewModel viewModel)
        {
            return;
        }

        if (e.Key == GamepadVirtualKeys.Triangle)
        {
            // The gamepad square button opens the leader export on a victory.
            if (viewModel.IsVictory && viewModel.Game.ExportLeaderCommand.CanExecute(null))
            {
                viewModel.Game.ExportLeaderCommand.Execute(null);
                e.Handled = true;
            }
        }
        // The gamepad A button activates the topmost visible action button (continue campaign,
        // export leader or load game) when focus sits elsewhere; when a button has focus, A is
        // left to activate that button instead.
        else if (e.Key == Key.Enter && e.Source is not Button)
        {
            Button? primary = FindActionButtons().FirstOrDefault();

            if (primary?.Command is { } command && command.CanExecute(primary.CommandParameter))
            {
                command.Execute(primary.CommandParameter);
                e.Handled = true;
            }
        }
        // The gamepad B button is the universal "leave the screen" action, mapped to the
        // main-menu button. This screen has no cancelable state, so B always returns to the
        // main menu, even when focus rests on another action button.
        else if (e.Key == Key.Escape)
        {
            if (viewModel.Game.ShowMainMenuCommand.CanExecute(null))
            {
                viewModel.Game.ShowMainMenuCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    private IEnumerable<Button> FindActionButtons()
    {
        return this.GetVisualDescendants()
            .OfType<Button>()
            .Where(button => button.Classes.Contains("pill") && button.IsEffectivelyVisible)
            .OrderBy(button => button.Bounds.Position.Y);
    }
}
