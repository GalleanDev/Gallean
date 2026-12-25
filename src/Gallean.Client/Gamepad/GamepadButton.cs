namespace Gallean.Client;

internal enum GamepadButton
{
    None,
    A,
    B,
    X,
    Y,
    LeftShoulder,
    RightShoulder,
    LeftTrigger,
    RightTrigger,
    Select,
    Start,
    DpadLeft,
    DpadRight
}

internal static class GamepadLayout
{
    public static GamepadButton Map(GamepadButton button, bool nintendo) => nintendo ? button switch
    {
        GamepadButton.A => GamepadButton.B,
        GamepadButton.B => GamepadButton.A,
        GamepadButton.X => GamepadButton.Y,
        GamepadButton.Y => GamepadButton.X,
        _ => button
    } : button;
}
