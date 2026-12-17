using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.VisualTree;
using Gallean.Common;
using Silk.NET.Core.Contexts;
using Silk.NET.SDL;

namespace Gallean.Client;

/// <summary>
/// A direction derived from a gamepad: either the d-pad buttons or the left stick.
/// </summary>
internal enum GamepadDirection
{
    None,
    Up,
    Down,
    Left,
    Right,
}

/// <summary>
/// A single poll of a gamepad: the currently pressed buttons and the left stick state.
/// </summary>
internal readonly record struct GamepadSnapshot(
    bool A,
    bool B,
    bool Start,
    bool DpadUp,
    bool DpadDown,
    bool DpadLeft,
    bool DpadRight,
    int LeftStickX,
    int LeftStickY)
{
    public GamepadDirection ResolveDirection(int deadZone = 8000)
    {
        if (DpadUp) return GamepadDirection.Up;
        if (DpadDown) return GamepadDirection.Down;
        if (DpadLeft) return GamepadDirection.Left;
        if (DpadRight) return GamepadDirection.Right;

        int x = LeftStickX;
        int y = LeftStickY;

        if (Math.Abs(x) > deadZone && Math.Abs(x) > Math.Abs(y))
        {
            return x < 0 ? GamepadDirection.Left : GamepadDirection.Right;
        }

        if (Math.Abs(y) > deadZone)
        {
            // SDL reports the left stick as a signed axis, centered near zero;
            // "up" reads negative.
            return y < 0 ? GamepadDirection.Up : GamepadDirection.Down;
        }

        return GamepadDirection.None;
    }
}

/// <summary>
/// A synthetic key event the gamepad service should raise.
/// </summary>
internal readonly record struct GamepadKeyEvent(Key Key, bool IsUp);

/// <summary>
/// Reads the physical gamepad state. Returns null when no controller is attached.
/// </summary>
internal interface IGamepadStateReader
{
    GamepadSnapshot? ReadSnapshot();
}

/// <summary>
/// Converts consecutive gamepad snapshots into synthetic key events.
/// Pure decision logic; no SDL or Avalonia dependencies.
/// </summary>
internal sealed class GamepadKeyEmulator(TimeProvider timeProvider)
{
    private static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(260);
    private static readonly TimeSpan RepeatInterval = TimeSpan.FromMilliseconds(110);

    private GamepadSnapshot? previous;
    private DateTimeOffset nextRepeatAt;

    public IReadOnlyList<GamepadKeyEvent> ComputeKeyEvents(GamepadSnapshot? snapshot)
    {
        List<GamepadKeyEvent> events = [];

        if (snapshot is null)
        {
            ReleaseHeldKeys(events);
            previous = null;
            nextRepeatAt = DateTimeOffset.MinValue;
            return events;
        }

        GamepadSnapshot current = snapshot.Value;
        GamepadSnapshot? was = previous;

        EmitButtonEvents(events, Key.Enter, current.A, was?.A ?? false);
        EmitButtonEvents(events, Key.Escape, current.B, was?.B ?? false);
        EmitButtonEvents(events, Key.Escape, current.Start, was?.Start ?? false);

        GamepadDirection currentDirection = current.ResolveDirection();
        GamepadDirection previousDirection = was is null ? GamepadDirection.None : was.Value.ResolveDirection();

        if (currentDirection != previousDirection)
        {
            if (previousDirection != GamepadDirection.None)
            {
                events.Add(new GamepadKeyEvent(DirectionKey(previousDirection), IsUp: true));
            }

            if (currentDirection != GamepadDirection.None)
            {
                events.Add(new GamepadKeyEvent(DirectionKey(currentDirection), IsUp: false));
                nextRepeatAt = timeProvider.GetUtcNow() + RepeatDelay;
            }
        }
        else if (currentDirection != GamepadDirection.None && timeProvider.GetUtcNow() >= nextRepeatAt)
        {
            events.Add(new GamepadKeyEvent(DirectionKey(currentDirection), IsUp: false));
            nextRepeatAt = timeProvider.GetUtcNow() + RepeatInterval;
        }

        previous = current;
        return events;
    }

    private void ReleaseHeldKeys(List<GamepadKeyEvent> events)
    {
        if (previous is null)
        {
            return;
        }

        if (previous.Value.A) events.Add(new GamepadKeyEvent(Key.Enter, IsUp: true));
        if (previous.Value.B) events.Add(new GamepadKeyEvent(Key.Escape, IsUp: true));
        if (previous.Value.Start) events.Add(new GamepadKeyEvent(Key.Escape, IsUp: true));

        GamepadDirection direction = previous.Value.ResolveDirection();

        if (direction != GamepadDirection.None)
        {
            events.Add(new GamepadKeyEvent(DirectionKey(direction), IsUp: true));
        }
    }

    private static void EmitButtonEvents(List<GamepadKeyEvent> events, Key key, bool currentlyPressed, bool wasPressed)
    {
        if (currentlyPressed && !wasPressed)
        {
            events.Add(new GamepadKeyEvent(key, IsUp: false));
        }
        else if (!currentlyPressed && wasPressed)
        {
            events.Add(new GamepadKeyEvent(key, IsUp: true));
        }
    }

    private static Key DirectionKey(GamepadDirection direction) => direction switch
    {
        GamepadDirection.Up => Key.Up,
        GamepadDirection.Down => Key.Down,
        GamepadDirection.Left => Key.Left,
        GamepadDirection.Right => Key.Right,
        _ => Key.None,
    };
}

/// <summary>
/// Reads gamepad state through SDL2.
/// </summary>
internal unsafe class SdlGamepadStateReader : IGamepadStateReader, IDisposable
{
    internal SdlGamepadStateReader()
    {
        try
        {
            var context = new DefaultNativeContext(NativeLibraryName());
            sdl = new Sdl(context);
            int initResult = sdl.InitSubSystem((UInt32)0x00002000); // SDL_INIT_GAMECONTROLLER

            if (initResult != 0)
            {
                throw new InvalidOperationException($"SDL_InitSubSystem(SDL_INIT_GAMECONTROLLER) failed with code {initResult}.");
            }
        }
        catch (Exception exception)
        {
            sdl = null;
            initializationError = exception;
        }
    }

    private readonly Sdl? sdl;
    private readonly Exception? initializationError;

    internal string? InitializationError => initializationError?.Message;

    private GameController* controller;
    private bool attached;
    private bool disposed;

    public GamepadSnapshot? ReadSnapshot()
    {
        if (sdl is null || disposed)
        {
            return null;
        }

        try
        {
            EnsureControllerOpened();

            if (controller == null || !attached)
            {
                return null;
            }

            sdl.GameControllerUpdate();

            unsafe
            {
                GameController* gc = controller;

                if (sdl.GameControllerGetAttached(gc) != SdlBool.True)
                {
                    CloseController();
                    return null;
                }

                return new GamepadSnapshot(
                    A: sdl.GameControllerGetButton(gc, GameControllerButton.A) == 1,
                    B: sdl.GameControllerGetButton(gc, GameControllerButton.B) == 1,
                    Start: sdl.GameControllerGetButton(gc, GameControllerButton.Start) == 1,
                    DpadUp: sdl.GameControllerGetButton(gc, GameControllerButton.DpadUp) == 1,
                    DpadDown: sdl.GameControllerGetButton(gc, GameControllerButton.DpadDown) == 1,
                    DpadLeft: sdl.GameControllerGetButton(gc, GameControllerButton.DpadLeft) == 1,
                    DpadRight: sdl.GameControllerGetButton(gc, GameControllerButton.DpadRight) == 1,
                    LeftStickX: sdl.GameControllerGetAxis(gc, GameControllerAxis.Leftx),
                    LeftStickY: sdl.GameControllerGetAxis(gc, GameControllerAxis.Lefty));
            }
        }
        catch
        {
            return null;
        }
    }

    private unsafe void EnsureControllerOpened()
    {
        if (controller != null)
        {
            return;
        }

        for (int index = 0; index < sdl!.NumJoysticks(); index++)
        {
            if (sdl.IsGameController(index) != SdlBool.True)
            {
                continue;
            }

            try
            {
                GameController* handle = sdl.GameControllerOpen(index);

                if (handle != null && sdl.GameControllerGetAttached(handle) == SdlBool.True)
                {
                    controller = handle;
                    attached = true;
                    return;
                }

                if (handle != null)
                {
                    sdl.GameControllerClose(handle);
                }
            }
            catch
            {
                // Try the next joystick index.
            }
        }
    }

    private unsafe void CloseController()
    {
        if (controller != null)
        {
            try
            {
                sdl?.GameControllerClose(controller);
            }
            catch
            {
                // Ignore errors during close.
            }

            controller = null;
        }

        attached = false;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        CloseController();

        if (sdl is not null)
        {
            try
            {
                sdl.QuitSubSystem((UInt32)0x00002000); // SDL_INIT_GAMECONTROLLER
            }
            catch
            {
                // Ignore errors during shutdown.
            }
        }
    }

    private static string NativeLibraryName()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return "SDL2.dll";
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return "libSDL2-2.0.so";
        }

        return "libSDL2-2.0.dylib";
    }
}

/// <summary>
/// Listens to a gamepad and emits its actions as synthetic keyboard events on the
/// focused element (falling back to the window), letting the existing hotkey and
/// focus-navigation pipeline handle them.
/// </summary>
internal sealed class GamepadController : IDisposable
{
    private readonly TopLevel window;
    private readonly IGamepadStateReader reader;
    private readonly GamepadKeyEmulator emulator;
    private readonly ILog? log;

    private bool disposed;

    public GamepadController(TopLevel window, IGamepadStateReader reader, ILog? log = null, TimeProvider? timeProvider = null)
    {
        this.window = window;
        this.reader = reader;
        this.log = log;
        this.emulator = new GamepadKeyEmulator(timeProvider ?? TimeProvider.System);

        Subscribe();
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;

        if (reader is IDisposable disposableReader)
        {
            disposableReader.Dispose();
        }
    }

    private void Subscribe()
    {
        window.RequestAnimationFrame(OnFrame);
    }

    private void OnFrame(TimeSpan frameTime)
    {
        if (disposed)
        {
            return;
        }

        try
        {
            EnsureScreenFocus();

            IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(reader.ReadSnapshot());

            foreach (GamepadKeyEvent evt in events)
            {
                Dispatch(evt);
            }
        }
        catch (Exception exception)
        {
            log?.Write($"Gamepad polling failed: {exception.Message}");
        }

        if (!disposed)
        {
            Subscribe();
        }
    }

    private void Dispatch(GamepadKeyEvent evt)
    {
        if (evt.Key == Key.None)
        {
            return;
        }

        Interactive? target = GetDispatchTarget();

        if (target is null || (target as Visual)?.IsVisible == false)
        {
            return;
        }

        try
        {
            var args = new KeyEventArgs
            {
                RoutedEvent = evt.IsUp ? InputElement.KeyUpEvent : InputElement.KeyDownEvent,
                Source = target,
                Key = evt.Key,
                KeyModifiers = KeyModifiers.None,
                KeyDeviceType = KeyDeviceType.Gamepad,
            };

            target.RaiseEvent(args);
        }
        catch
        {
            // Ignore errors while dispatching to the focused element.
        }
    }

    private void EnsureScreenFocus()
    {
        if (window is not GameView gameView)
        {
            return;
        }

        Visual? root = gameView.GetTopScreenRoot();

        if (root is null)
        {
            return;
        }

        var focused = window.FocusManager?.GetFocusedElement() as Interactive;

        if (IsFocusedWithin(focused, root))
        {
            return;
        }

        GameView.FocusFirstFocusable(root);
    }

    private static bool IsFocusedWithin(Interactive? focused, Visual root)
    {
        if (focused is not Visual visual)
        {
            return false;
        }

        if (visual == root)
        {
            return false;
        }

        Visual? current = visual;

        while (current is not null)
        {
            if (current == root)
            {
                return true;
            }

            current = current.GetVisualParent();
        }

        return false;
    }

    private Interactive? GetDispatchTarget()
    {
        var focused = window.FocusManager?.GetFocusedElement();

        if (focused is Interactive interactive && IsDescendantOfWindow(focused))
        {
            return interactive;
        }

        return window;
    }

    private bool IsDescendantOfWindow(IInputElement element)
    {
        if (element is not Visual visual)
        {
            return false;
        }

        Visual? current = visual;

        while (current is not null)
        {
            if (current == window)
            {
                return true;
            }

            current = current.GetVisualParent();
        }

        return false;
    }
}
