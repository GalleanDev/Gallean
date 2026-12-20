using System.Collections;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Gallean.Common;

namespace Gallean.Client;

internal sealed partial class ScenarioConfigurationScreenView : UserControl
{
    public ScenarioConfigurationScreenView()
    {
        AvaloniaXamlLoader.Load(this);
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad || DataContext is not ScenarioConfigurationScreenViewModel viewModel)
        {
            return;
        }

        if (e.Key == GamepadVirtualKeys.Triangle)
        {
            if (viewModel.ImportLeaderCommand.CanExecute(null))
            {
                viewModel.ImportLeaderCommand.Execute(null);
                e.Handled = true;
            }

            return;
        }

        if ((e.Key is Key.Left or Key.Right) && TryCycleSelector(e.Source, viewModel, e.Key == Key.Right ? 1 : -1))
        {
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter)
        {
            bool isPortraitSelector = e.Source is Button sourceButton && sourceButton.Classes.Contains("portrait");

            if (e.Source is not Button || isPortraitSelector)
            {
                if (viewModel.IsLastPlayer)
                {
                    GameConfiguration configuration = viewModel.GameConfiguration;

                    if (viewModel.Game.StartGameCommand.CanExecute(configuration))
                    {
                        viewModel.Game.StartGameCommand.Execute(configuration);
                        e.Handled = true;
                    }
                }
                else if (viewModel.NextCommand.CanExecute(null))
                {
                    viewModel.NextCommand.Execute(null);
                    e.Handled = true;
                }
            }
        }
    }

    private static bool TryCycleSelector(object? source, ScenarioConfigurationScreenViewModel viewModel, int step)
    {
        switch (source)
        {
            case ComboBox combo:
                return TryCycleComboBox(combo, step);

            case Button { Command: not null } button
                when button.Command == viewModel.NextLordFaceCommand || button.Command == viewModel.PreviousLordFaceCommand:
                (step > 0 ? viewModel.NextLordFaceCommand : viewModel.PreviousLordFaceCommand).Execute(null);
                return true;

            default:
                return false;
        }
    }

    private static bool TryCycleComboBox(ComboBox combo, int step)
    {
        IEnumerable? source = combo.ItemsSource;

        if (source is null)
        {
            return false;
        }

        object?[] items = source.Cast<object?>().ToArray();

        if (items.Length == 0)
        {
            return false;
        }

        int index = Array.FindIndex(items, item => Equals(item, combo.SelectedItem));
        int next = index < 0
            ? (step > 0 ? 0 : items.Length - 1)
            : (index + step).Mod(items.Length);

        combo.SelectedItem = items[next];

        return true;
    }
}
