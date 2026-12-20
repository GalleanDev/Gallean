using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;

namespace Gallean.Client;

internal sealed class GamepadPointerController : IDisposable
{
    internal const double BaseCursorSpeed = 900.0;
    private const double ReferenceHeight = 768.0;
    private const double MaxStepSeconds = 0.05;

    private static int dispatchingDepth;

    private readonly TopLevel window;
    private readonly MouseDevice mouseDevice = new();
    private readonly IDisposable pointerMovedSubscription;
    private readonly IDisposable pointerPressedSubscription;

    private Point? cursorPosition;
    private Point? lastRealPointerPosition;
    private bool leftButtonPressed;
    private bool rightButtonPressed;
    private bool disposed;

    public GamepadPointerController(TopLevel window)
    {
        this.window = window;
        pointerMovedSubscription = window.AddDisposableHandler(
            InputElement.PointerMovedEvent,
            OnRealPointerInput,
            RoutingStrategies.Tunnel,
            handledEventsToo: true);
        pointerPressedSubscription = window.AddDisposableHandler(
            InputElement.PointerPressedEvent,
            OnRealPointerInput,
            RoutingStrategies.Tunnel,
            handledEventsToo: true);
    }

    internal static bool IsDispatching => dispatchingDepth > 0;

    internal Vector CursorDelta(Vector direction, TimeSpan delta)
    {
        double scale = window.ClientSize.Height > 0 ? Math.Clamp(window.ClientSize.Height / ReferenceHeight, 0.75, 2.0) : 1.0;
        double seconds = Math.Clamp(delta.TotalSeconds, 0, MaxStepSeconds);
        return direction * (BaseCursorSpeed * scale * seconds * SettingsScope.GetSettings(window).CursorSpeedPercent / 100.0);
    }

    public void Update(
        GamepadSnapshot snapshot,
        bool wasAPressed,
        bool wasYPressed,
        TimeSpan delta,
        ulong timestamp,
        bool panActive,
        bool suppressClick = false)
    {
        if (disposed)
        {
            return;
        }

        Vector cursorVector = snapshot.ResolveCursorVector();
        bool movingCursor = cursorVector is not { X: 0, Y: 0 };
        bool aPressedNow = !suppressClick && snapshot.A && !wasAPressed;
        bool aReleasedNow = (!snapshot.A || suppressClick) && leftButtonPressed;
        bool yPressedNow = !suppressClick && snapshot.Y && !wasYPressed;
        bool yReleasedNow = (!snapshot.Y || suppressClick) && rightButtonPressed;

        if (movingCursor || aPressedNow || yPressedNow)
        {
            EnsureCursorPosition();
        }

        bool dispatchedMove = false;

        if (movingCursor && cursorPosition is { } currentPosition)
        {
            Point nextPosition = ClampToClient(currentPosition + CursorDelta(cursorVector, delta));

            cursorPosition = nextPosition;
            CursorScope.SetVirtualPosition(window, nextPosition);
            DispatchRawPointer(RawPointerEventType.Move, nextPosition, CurrentModifiers(), timestamp);
            dispatchedMove = true;
        }
        else if (cursorPosition is { } activePosition && panActive)
        {
            Point clamped = ClampToClient(activePosition);
            cursorPosition = clamped;
            CursorScope.SetVirtualPosition(window, clamped);
            DispatchRawPointer(RawPointerEventType.Move, clamped, CurrentModifiers(), timestamp);
            dispatchedMove = true;
        }

        if (aPressedNow && cursorPosition is { } clickPosition)
        {
            clickPosition = ClampToClient(clickPosition);
            cursorPosition = clickPosition;
            CursorScope.SetVirtualPosition(window, clickPosition);

            if (!dispatchedMove)
            {
                DispatchRawPointer(RawPointerEventType.Move, clickPosition, CurrentModifiers(), timestamp);
                dispatchedMove = true;
            }

            leftButtonPressed = true;
            DispatchRawPointer(RawPointerEventType.LeftButtonDown, clickPosition, CurrentModifiers(), timestamp);
        }
        else if (aReleasedNow)
        {
            Point releasePosition = GetReleasePosition();
            leftButtonPressed = false;
            DispatchRawPointer(RawPointerEventType.LeftButtonUp, releasePosition, CurrentModifiers(), timestamp);
        }

        if (yPressedNow && cursorPosition is { } rightClickPosition)
        {
            rightClickPosition = ClampToClient(rightClickPosition);
            cursorPosition = rightClickPosition;
            CursorScope.SetVirtualPosition(window, rightClickPosition);

            if (!dispatchedMove)
            {
                DispatchRawPointer(RawPointerEventType.Move, rightClickPosition, CurrentModifiers(), timestamp);
            }

            rightButtonPressed = true;
            DispatchRawPointer(RawPointerEventType.RightButtonDown, rightClickPosition, CurrentModifiers(), timestamp);
        }
        else if (yReleasedNow)
        {
            Point releasePosition = GetReleasePosition();
            rightButtonPressed = false;
            DispatchRawPointer(RawPointerEventType.RightButtonUp, releasePosition, CurrentModifiers(), timestamp);
        }
    }

    public void Deactivate(ulong timestamp)
    {
        ReleaseAndHide(timestamp);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        ReleaseAndHide(timestamp: 0);
        pointerMovedSubscription.Dispose();
        pointerPressedSubscription.Dispose();
        mouseDevice.Dispose();
    }

    private void OnRealPointerInput(object? _, PointerEventArgs e)
    {
        if (IsDispatching || disposed)
        {
            return;
        }

        lastRealPointerPosition = e.GetPosition(window);

        if (cursorPosition is not null || leftButtonPressed || rightButtonPressed)
        {
            ReleaseAndHide(timestamp: e.Timestamp);
        }
    }

    private void ReleaseAndHide(ulong timestamp)
    {
        if (leftButtonPressed)
        {
            Point releasePosition = GetReleasePosition();
            leftButtonPressed = false;
            DispatchRawPointer(RawPointerEventType.LeftButtonUp, releasePosition, CurrentModifiers(), timestamp);
        }

        if (rightButtonPressed)
        {
            Point releasePosition = GetReleasePosition();
            rightButtonPressed = false;
            DispatchRawPointer(RawPointerEventType.RightButtonUp, releasePosition, CurrentModifiers(), timestamp);
        }

        if (cursorPosition is not null)
        {
            cursorPosition = null;
            CursorScope.SetVirtualPosition(window, null);
        }
    }

    private void EnsureCursorPosition()
    {
        cursorPosition ??= ClampToClient(GetInitialPosition());
    }

    private Point GetReleasePosition() => ClampToClient(cursorPosition ?? GetInitialPosition());

    private Point GetInitialPosition()
    {
        Size clientSize = window.ClientSize;

        if (lastRealPointerPosition is { } real &&
            real.X >= 0 && real.X <= clientSize.Width &&
            real.Y >= 0 && real.Y <= clientSize.Height)
        {
            return real;
        }

        return new Point(clientSize.Width / 2.0, clientSize.Height / 2.0);
    }

    private Point ClampToClient(Point position)
    {
        Size size = window.ClientSize;

        if (size.Width <= 0 || size.Height <= 0)
        {
            return default;
        }

        double maxX = Math.Max(0.0, size.Width - 1.0);
        double maxY = Math.Max(0.0, size.Height - 1.0);

        return new Point(
            Math.Clamp(position.X, 0.0, maxX),
            Math.Clamp(position.Y, 0.0, maxY));
    }

    private RawInputModifiers CurrentModifiers()
    {
        RawInputModifiers modifiers = RawInputModifiers.None;

        if (leftButtonPressed)
        {
            modifiers |= RawInputModifiers.LeftMouseButton;
        }

        if (rightButtonPressed)
        {
            modifiers |= RawInputModifiers.RightMouseButton;
        }

        return modifiers;
    }

    private void DispatchRawPointer(RawPointerEventType type, Point position, RawInputModifiers modifiers, ulong timestamp)
    {
        IInputRoot? inputRoot = window.TryGetInputRoot();
        Action<RawInputEventArgs>? inputHandler = window.PlatformImpl?.Input;

        if (inputRoot is null || inputHandler is null)
        {
            return;
        }

        RawPointerEventArgs args = new(mouseDevice, timestamp, inputRoot, type, position, modifiers);

        dispatchingDepth++;

        try
        {
            inputHandler(args);
        }
        finally
        {
            dispatchingDepth--;
        }
    }
}
