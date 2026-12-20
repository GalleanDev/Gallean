using Avalonia;

namespace Gallean.Client;

internal readonly record struct GamepadSnapshot(
    bool A,
    bool B,
    bool Y,
    bool Start,
    bool DpadUp,
    bool DpadDown,
    bool DpadLeft,
    bool DpadRight,
    int LeftStickX,
    int LeftStickY,
    bool RightShoulder = false,
    int RightStickX = 0,
    int RightStickY = 0,
    bool Select = false,
    bool LeftShoulder = false,
    bool X = false,
    bool LeftTrigger = false,
    GamepadGlyphStyle GlyphStyle = GamepadGlyphStyle.Xbox,
    bool RightTrigger = false)
{
    public const int DefaultDeadZone = 8000;
    private const double AxisMaxValue = 32767.0;
    private const double CursorResponseExponent = 1.5;

    public GamepadSnapshot ApplyNintendoLayout()
    {
        bool Read(GamepadButton button, GamepadSnapshot raw) => GamepadLayout.Map(button, true) switch
        {
            GamepadButton.A => raw.A,
            GamepadButton.B => raw.B,
            GamepadButton.X => raw.X,
            GamepadButton.Y => raw.Y,
            _ => false
        };
        return this with { A = Read(GamepadButton.A, this), B = Read(GamepadButton.B, this),
            X = Read(GamepadButton.X, this), Y = Read(GamepadButton.Y, this) };
    }

    public GamepadDirection ResolveDirection(int deadZone = DefaultDeadZone)
    {
        if (DpadUp)
        {
            return GamepadDirection.Up;
        }

        if (DpadDown)
        {
            return GamepadDirection.Down;
        }

        if (DpadLeft)
        {
            return GamepadDirection.Left;
        }

        if (DpadRight)
        {
            return GamepadDirection.Right;
        }

        long absX = Math.Abs((long)LeftStickX);
        long absY = Math.Abs((long)LeftStickY);

        if (absX > deadZone && absX > absY)
        {
            return LeftStickX < 0 ? GamepadDirection.Left : GamepadDirection.Right;
        }

        if (absY > deadZone)
        {
            return LeftStickY < 0 ? GamepadDirection.Up : GamepadDirection.Down;
        }

        return GamepadDirection.None;
    }

    public Vector ResolveDpadVector()
    {
        double x = (DpadRight ? 1.0 : 0.0) - (DpadLeft ? 1.0 : 0.0);
        double y = (DpadDown ? 1.0 : 0.0) - (DpadUp ? 1.0 : 0.0);
        Vector direction = new(x, y);
        return direction == default ? default : direction.Normalize();
    }

    public Vector ResolvePanVector(int deadZone = DefaultDeadZone)
    {
        Vector dpad = ResolveDpadVector();
        return dpad != default ? dpad : ResolveStickVector(RightStickX, RightStickY, deadZone, exponent: 1.0);
    }

    public Vector ResolveCursorVector(int deadZone = DefaultDeadZone)
    {
        return ResolveStickVector(LeftStickX, LeftStickY, deadZone, CursorResponseExponent);
    }

    internal static Vector ResolveStickVector(int rawX, int rawY, int deadZone, double exponent)
    {
        double nx = Math.Clamp(rawX / AxisMaxValue, -1.0, 1.0);
        double ny = Math.Clamp(rawY / AxisMaxValue, -1.0, 1.0);
        double deadZoneNormalized = deadZone / AxisMaxValue;
        double magnitude = Math.Sqrt(nx * nx + ny * ny);

        if (magnitude <= deadZoneNormalized)
        {
            return default;
        }

        double scaled = Math.Min((magnitude - deadZoneNormalized) / (1.0 - deadZoneNormalized), 1.0);

        if (exponent != 1.0)
        {
            scaled = Math.Pow(scaled, exponent);
        }

        return new Vector(nx / magnitude * scaled, ny / magnitude * scaled);
    }

    /// <summary>Rectangular deadzone check — cheaper than ResolveCursorVector() != default.</summary>
    public bool IsCursorStickActive(int deadZone = DefaultDeadZone)
        => Math.Abs((long)LeftStickX) > deadZone || Math.Abs((long)LeftStickY) > deadZone;

    /// <summary>True when any pan input (dpad or right stick) is outside the dead zone.</summary>
    public bool IsPanActive(int deadZone = DefaultDeadZone)
    {
        if (DpadUp || DpadDown || DpadLeft || DpadRight) return true;
        return Math.Abs((long)RightStickX) > deadZone || Math.Abs((long)RightStickY) > deadZone;
    }
}
