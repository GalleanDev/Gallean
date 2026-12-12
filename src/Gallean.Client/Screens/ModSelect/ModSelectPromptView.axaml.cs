using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;

namespace Gallean.Client;

internal sealed partial class ModSelectPromptView : UserControl
{
    public ModSelectPromptView()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private ModSelectPromptViewModel ViewModel => (ModSelectPromptViewModel)DataContext!;

    private void OnItemDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Control { DataContext: ModSelectItemViewModel item })
        {
            ViewModel.SelectedItem = item;

            if (ViewModel.SelectCommand.CanExecute(null))
            {
                ViewModel.SelectCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}
