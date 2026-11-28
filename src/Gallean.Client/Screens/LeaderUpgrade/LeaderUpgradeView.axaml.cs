using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Gallean.Client;

internal sealed partial class LeaderUpgradeView : UserControl
{
    public LeaderUpgradeView()
    {
        AvaloniaXamlLoader.Load(this);

        AddHandler(KeyDownEvent, OnUpgradeKeyDown, RoutingStrategies.Tunnel);
    }

    private LeaderUpgradeViewModel ViewModel => (LeaderUpgradeViewModel)DataContext!;

    private void OnUpgradeDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (ViewModel.LearnCommand.CanExecute(null))
        {
            ViewModel.LearnCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnUpgradeKeyDown(object? sender, KeyEventArgs e)
    {
        if (e is { Key: Key.Enter, Source: Button { DataContext: LeaderUpgradeItemViewModel { IsSelected: true } } })
        {
            if (ViewModel.LearnCommand.CanExecute(null))
            {
                ViewModel.LearnCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}
