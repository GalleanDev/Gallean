using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Gallean.Client;

internal sealed partial class StackTabView : UserControl
{
    public StackTabView()
    {
        InitializeComponent();

        DragDropBehavior.Attach(this);
        AddHandler(PointerPressedEvent, OnTargetingPointerPressed, RoutingStrategies.Bubble);
        AddHandler(PointerReleasedEvent, OnItemPointerReleased, RoutingStrategies.Bubble, true);
    }

    private StackTabViewModel ViewModel => (StackTabViewModel)DataContext!;

    private void OnTargetingPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (ViewModel.TargetedAction is not null)
        {
            e.Handled = true;

            ViewModel.CancelTargetingCommand.Execute(null);
        }
    }

    private void OnInventoryDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is StyledElement { DataContext: InventoryItemViewModel item })
        {
            e.Handled = true;

            item.InvokeAsync().FileAndForget();
        }
    }

    private void OnBagDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is StyledElement { DataContext: InventoryItemViewModel item })
        {
            e.Handled = true;

            ViewModel.InventoryTransfer.TransferItemAsync(item.GroupReference).FileAndForget();
        }
    }

    private void OnInventoryFilterKeyDown(object? sender, KeyEventArgs e)
    {
        if (sender is ComboBox { IsDropDownOpen: true } comboBox && IsFilterHotkey(e.Key))
        {
            comboBox.IsDropDownOpen = false;
        }
    }

    private static bool IsFilterHotkey(Key key)
    {
        return key is Key.OemTilde or >= Key.D1 and <= Key.D9 or >= Key.NumPad1 and <= Key.NumPad9;
    }

    private void OnItemPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Left &&
            e.KeyModifiers.HasFlag(KeyModifiers.Control) &&
            e.Source is StyledElement element)
        {
            switch (element.DataContext)
            {
                case InventoryItemViewModel item:
                    e.Handled = true;
                    ViewModel.EquipItemAsync(item.Reference).FileAndForget();
                    break;

                case LeaderEquipmentSlotViewModel slot:
                    e.Handled = true;
                    ViewModel.UnequipItemAsync(slot.Reference).FileAndForget();
                    break;
            }
        }
    }
}
