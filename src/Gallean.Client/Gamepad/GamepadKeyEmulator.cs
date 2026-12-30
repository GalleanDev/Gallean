using Avalonia.Input;

namespace Gallean.Client;

internal sealed class GamepadKeyEmulator(TimeProvider timeProvider)
{
    private static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(260);
    private static readonly TimeSpan RepeatInterval = TimeSpan.FromMilliseconds(110);

    private GamepadSnapshot? previous;
    private long lastDirectionAt;
    private TimeSpan repeatDelay = RepeatDelay;
    private readonly HashSet<Key> heldKeys = [];
    private GamepadDirection heldDirection;

    public IReadOnlyList<GamepadKeyEvent> ComputeKeyEvents(GamepadSnapshot? snapshot, bool suppressPointerControlledInputs = false,
        bool suppressAllInputs = false)
    {
        long now = timeProvider.GetTimestamp();
        List<GamepadKeyEvent>? events = null;

        if (snapshot is null)
        {
            ReleaseHeldKeys(ref events);
            previous = null;
            repeatDelay = RepeatDelay;
            return events ?? (IReadOnlyList<GamepadKeyEvent>)[];
        }

        if (suppressAllInputs)
        {
            ReleaseHeldKeys(ref events);
            previous = snapshot;
            return events ?? (IReadOnlyList<GamepadKeyEvent>)[];
        }

        GamepadSnapshot current = snapshot.Value;
        GamepadSnapshot? was = previous;

        bool leftTriggerChord = current.LeftTrigger;
        bool rightTriggerChord = !leftTriggerChord && current.RightTrigger;
        bool faceChordActive = leftTriggerChord || rightTriggerChord;

        EmitMappedButton(ref events, Key.Enter, current.A, was?.A ?? false, !suppressPointerControlledInputs && !faceChordActive);
        EmitMappedButton(ref events, Key.Escape, current.B, was?.B ?? false, !faceChordActive);
        EmitButtonEvents(ref events, GamepadVirtualKeys.Start, current.Start, was?.Start ?? false);

        if (faceChordActive)
        {
            ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.Square);
            ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.Triangle);
        }
        // Release inactive chord bindings before pressing keys in the new mode.
        if (!leftTriggerChord) EmitFaceChords(ref events, current, was, leftTrigger: true, active: false);
        if (!rightTriggerChord) EmitFaceChords(ref events, current, was, leftTrigger: false, active: false);
        if (faceChordActive)
        {
            EmitFaceChords(ref events, current, was, leftTrigger: leftTriggerChord, active: true);
        }
        else
        {
            EmitButtonEvents(ref events, GamepadVirtualKeys.Square, current.X, was?.X ?? false);
            EmitMappedButton(ref events, GamepadVirtualKeys.Triangle, current.Y, was?.Y ?? false, !suppressPointerControlledInputs);
        }

        EmitButtonEvents(ref events, GamepadVirtualKeys.LeftShoulder, current.LeftShoulder, was?.LeftShoulder ?? false);
        EmitButtonEvents(ref events, GamepadVirtualKeys.RightShoulder, current.RightShoulder, was?.RightShoulder ?? false);
        EmitButtonEvents(ref events, GamepadVirtualKeys.Select, current.Select, was?.Select ?? false);

        GamepadDirection currentDirection = current.ResolveDirection();
        GamepadDirection previousDirection = was is null ? GamepadDirection.None : was.Value.ResolveDirection();

        if (leftTriggerChord && !suppressPointerControlledInputs)
        {
            if (heldDirection != GamepadDirection.None)
            {
                AddEvent(ref events, new GamepadKeyEvent(DirectionKey(heldDirection), IsUp: true));
                heldDirection = GamepadDirection.None;
                repeatDelay = RepeatDelay;
            }

            EmitButtonEvents(
                ref events,
                GamepadVirtualKeys.LeftTriggerLeft,
                currentDirection == GamepadDirection.Left,
                previousDirection == GamepadDirection.Left);
            EmitButtonEvents(
                ref events,
                GamepadVirtualKeys.LeftTriggerRight,
                currentDirection == GamepadDirection.Right,
                previousDirection == GamepadDirection.Right);
        }
        else
        {
            ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.LeftTriggerLeft);
            ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.LeftTriggerRight);

            if (suppressPointerControlledInputs)
            {
                if (heldDirection != GamepadDirection.None)
                {
                    AddEvent(ref events, new GamepadKeyEvent(DirectionKey(heldDirection), IsUp: true));
                    heldDirection = GamepadDirection.None;
                    repeatDelay = RepeatDelay;
                }
            }
            else if (currentDirection != previousDirection)
            {
                if (heldDirection != GamepadDirection.None)
                {
                    AddEvent(ref events, new GamepadKeyEvent(DirectionKey(heldDirection), IsUp: true));
                    heldDirection = GamepadDirection.None;
                }

                if (currentDirection != GamepadDirection.None)
                {
                    AddEvent(ref events, new GamepadKeyEvent(DirectionKey(currentDirection), IsUp: false));
                    heldDirection = currentDirection;
                    lastDirectionAt = now;
                    repeatDelay = RepeatDelay;
                }
            }
            else if (heldDirection != GamepadDirection.None && timeProvider.GetElapsedTime(lastDirectionAt, now) >= repeatDelay)
            {
                AddEvent(ref events, new GamepadKeyEvent(DirectionKey(heldDirection), IsUp: false));
                lastDirectionAt = now;
                repeatDelay = RepeatInterval;
            }
        }

        previous = current;

        return events ?? (IReadOnlyList<GamepadKeyEvent>)[];
    }

    private void EmitMappedButton(ref List<GamepadKeyEvent>? events, Key key, bool pressed, bool wasPressed, bool enabled)
    {
        if (enabled) EmitButtonEvents(ref events, key, pressed, wasPressed);
        else ReleaseButtonIfHeld(ref events, key);
    }

    private void EmitFaceChords(ref List<GamepadKeyEvent>? events, GamepadSnapshot current, GamepadSnapshot? was,
        bool leftTrigger, bool active)
    {
        ReadOnlySpan<Key> keys = leftTrigger
            ? [GamepadVirtualKeys.LeftTriggerA, GamepadVirtualKeys.LeftTriggerB, GamepadVirtualKeys.LeftTriggerX, GamepadVirtualKeys.LeftTriggerY]
            : [GamepadVirtualKeys.RightTriggerA, GamepadVirtualKeys.RightTriggerB, GamepadVirtualKeys.RightTriggerX, GamepadVirtualKeys.RightTriggerY];
        ReadOnlySpan<bool> pressed = [current.A, current.B, current.X, current.Y];
        ReadOnlySpan<bool> previousPressed = [was?.A ?? false, was?.B ?? false, was?.X ?? false, was?.Y ?? false];
        for (int i = 0; i < keys.Length; i++)
        {
            EmitMappedButton(ref events, keys[i], pressed[i], previousPressed[i], active);
        }
    }

    private void ReleaseHeldKeys(ref List<GamepadKeyEvent>? events)
    {
        foreach (Key key in heldKeys)
        {
            AddEvent(ref events, new GamepadKeyEvent(key, IsUp: true));
        }

        heldKeys.Clear();

        if (heldDirection != GamepadDirection.None)
        {
            AddEvent(ref events, new GamepadKeyEvent(DirectionKey(heldDirection), IsUp: true));
            heldDirection = GamepadDirection.None;
        }
    }

    private void ReleaseButtonIfHeld(ref List<GamepadKeyEvent>? events, Key key)
    {
        if (heldKeys.Remove(key))
        {
            AddEvent(ref events, new GamepadKeyEvent(key, IsUp: true));
        }
    }

    private void EmitButtonEvents(ref List<GamepadKeyEvent>? events, Key key, bool currentlyPressed, bool wasPressed)
    {
        if (currentlyPressed && !wasPressed)
        {
            AddEvent(ref events, new GamepadKeyEvent(key, IsUp: false));
            heldKeys.Add(key);
        }
        else if (!currentlyPressed && heldKeys.Contains(key))
        {
            AddEvent(ref events, new GamepadKeyEvent(key, IsUp: true));
            heldKeys.Remove(key);
        }
    }

    private static void AddEvent(ref List<GamepadKeyEvent>? events, GamepadKeyEvent evt)
    {
        events ??= [];
        events.Add(evt);
    }

    private static Key DirectionKey(GamepadDirection direction)
    {
        return direction switch
        {
            GamepadDirection.Up => Key.Up,
            GamepadDirection.Down => Key.Down,
            GamepadDirection.Left => Key.Left,
            GamepadDirection.Right => Key.Right,
            _ => Key.None,
        };
    }
}
