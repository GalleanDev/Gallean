using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Gallean.Client;

internal sealed partial class MerchantTabView : UserControl
{
    public MerchantTabView()
    {
        InitializeComponent();

        DragDropBehavior.Attach(this);
        AddHandler(PointerReleasedEvent, OnItemPointerReleased, RoutingStrategies.Tunnel);
    }

    private MerchantTabViewModel ViewModel => (MerchantTabViewModel)DataContext!;

    private void OnItemPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Left &&
            e.KeyModifiers.HasFlag(KeyModifiers.Control) &&
            e.Source is StyledElement { DataContext: MerchantSellItemViewModel item })
        {
            e.Handled = true;

            ViewModel.SellAsync(item.Reference).FileAndForget();
        }
    }
}
