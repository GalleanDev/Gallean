using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Gallean.Common;

namespace Gallean.Client;

internal sealed partial class ScenarioSelectScreenView : UserControl
{
    public ScenarioSelectScreenView()
    {
        AvaloniaXamlLoader.Load(this);
        AddHandler(InputElement.KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
    }

    private ScenarioSelectScreenViewModel ViewModel => (ScenarioSelectScreenViewModel)DataContext!;

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad || DataContext is not ScenarioSelectScreenViewModel viewModel)
        {
            return;
        }

        // The gamepad A button is the universal confirm action. When focus sits on the scenario
        // list (or anything that is not a button), A starts the selected scenario. When a button
        // (Import, Back, Delete, Start game) has focus, A is left to activate that button instead.
        // Scoped to synthetic gamepad input only: real keyboard Enter flows through the normal key
        // pipeline and is never intercepted here.
        if (e.Key == Key.Enter && e.Source is not Button)
        {
            if (viewModel.StartCommand.CanExecute(null))
            {
                viewModel.StartCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    private void OnImportClick(object? sender, RoutedEventArgs e)
    {
        ImportAsync().FileAndForget();
    }

    private async Task ImportAsync()
    {
        IReadOnlyList<ScenarioImportFile> files = await ScenarioImportFilePicker.PickAsync(
            this,
            Tr("Import quests"),
            Tr("Disciples II quests"),
            ["*.sg", "*.SG"]);

        await ViewModel.ImportCommand.ExecuteAsync(files);
    }

    private void OnScenarioDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control { DataContext: ScenarioSelectItemViewModel } &&
            ViewModel.StartCommand.CanExecute(null))
        {
            ViewModel.StartCommand.Execute(null);
            e.Handled = true;
        }
    }
}
