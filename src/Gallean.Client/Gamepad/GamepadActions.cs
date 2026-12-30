using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Gallean.Client;

internal static class GamepadActions
{
    internal static void Attach(Control view, Func<ICommand?>? confirm = null, Func<ICommand?>? cancel = null,
        bool excludeComboBox = false)
    {
        view.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Handled || e.KeyDeviceType != KeyDeviceType.Gamepad ||
                !ScreenPanel.GetIsTopmost(view) || e.Source is Button)
            {
                return;
            }

            ICommand? command = e.Key switch
            {
                Key.Enter when !excludeComboBox || e.Source is not ComboBox => confirm?.Invoke(),
                Key.Escape => cancel?.Invoke(),
                _ => null
            };
            if (command?.CanExecute(null) == true)
            {
                command.Execute(null);
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
    }
}
