using Avalonia;
using Avalonia.Controls;

namespace Gallean.Client;

internal sealed class GamepadFocus : AvaloniaObject
{
    public static readonly AttachedProperty<bool> IsInitialProperty =
        AvaloniaProperty.RegisterAttached<GamepadFocus, Control, bool>("IsInitial");

    public static void SetIsInitial(Control element, bool value)
    {
        element.SetValue(IsInitialProperty, value);
    }

    public static bool GetIsInitial(Control element)
    {
        return element.GetValue(IsInitialProperty);
    }
}
