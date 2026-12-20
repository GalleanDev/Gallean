using Avalonia;

namespace Gallean.Client;

internal sealed partial class GamepadScope : AvaloniaObject
{
    [GeneratedAttachedProperty(DefaultValue = false, Inherits = true)]
    public static partial bool GetIsConnected(Visual element);

    [GeneratedAttachedProperty(DefaultValue = false, Inherits = true)]
    public static partial bool GetIsGamepadInput(Visual element);

    [GeneratedAttachedProperty(DefaultValue = GamepadGlyphStyle.Xbox, Inherits = true)]
    public static partial GamepadGlyphStyle GetGlyphStyle(Visual element);

    [GeneratedAttachedProperty(DefaultValue = false, Inherits = true)]
    public static partial bool GetIsLeftTriggerHeld(Visual element);

    [GeneratedAttachedProperty(DefaultValue = false, Inherits = true)]
    public static partial bool GetIsRightTriggerHeld(Visual element);
}
