using Avalonia.Input;

namespace Gallean.Client;

internal sealed class GamepadKeyEmulator(TimeProvider timeProvider)
{
    private static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(260);
    private static readonly TimeSpan RepeatInterval = TimeSpan.FromMilliseconds(110);

    private GamepadSnapshot? previous;
    private DateTimeOffset nextRepeatAt;
    private readonly HashSet<Key> heldKeys = [];
    private GamepadDirection heldDirection;

    public IReadOnlyList<GamepadKeyEvent> ComputeKeyEvents(GamepadSnapshot? snapshot, bool suppressPointerControlledInputs = false,
        bool suppressAllInputs = false)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();
        List<GamepadKeyEvent>? events = null;

        if (snapshot is null)
        {
            ReleaseHeldKeys(ref events);
            previous = null;
            nextRepeatAt = DateTimeOffset.MinValue;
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

        if (suppressPointerControlledInputs || faceChordActive)
        {
            ReleaseButtonIfHeld(ref events, Key.Enter);
        }
        else
        {
            EmitButtonEvents(ref events, Key.Enter, current.A, was?.A ?? false);
        }

        if (faceChordActive)
        {
            ReleaseButtonIfHeld(ref events, Key.Escape);
        }
        else
        {
            EmitButtonEvents(ref events, Key.Escape, current.B, was?.B ?? false);
        }

        EmitButtonEvents(ref events, GamepadVirtualKeys.Start, current.Start, was?.Start ?? false);

        if (leftTriggerChord)
        {
            ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.Square);
            ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.Triangle);
            ReleaseRightTriggerChords(ref events);

            EmitButtonEvents(ref events, GamepadVirtualKeys.LeftTriggerA, current.A, was?.A ?? false);
            EmitButtonEvents(ref events, GamepadVirtualKeys.LeftTriggerB, current.B, was?.B ?? false);
            EmitButtonEvents(ref events, GamepadVirtualKeys.LeftTriggerX, current.X, was?.X ?? false);
            EmitButtonEvents(ref events, GamepadVirtualKeys.LeftTriggerY, current.Y, was?.Y ?? false);
        }
        else if (rightTriggerChord)
        {
            ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.Square);
            ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.Triangle);
            ReleaseLeftTriggerChords(ref events);

            EmitButtonEvents(ref events, GamepadVirtualKeys.RightTriggerA, current.A, was?.A ?? false);
            EmitButtonEvents(ref events, GamepadVirtualKeys.RightTriggerB, current.B, was?.B ?? false);
            EmitButtonEvents(ref events, GamepadVirtualKeys.RightTriggerX, current.X, was?.X ?? false);
            EmitButtonEvents(ref events, GamepadVirtualKeys.RightTriggerY, current.Y, was?.Y ?? false);
        }
        else
        {
            ReleaseLeftTriggerChords(ref events);
            ReleaseRightTriggerChords(ref events);

            EmitButtonEvents(ref events, GamepadVirtualKeys.Square, current.X, was?.X ?? false);

            if (suppressPointerControlledInputs)
            {
                ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.Triangle);
            }
            else
            {
                EmitButtonEvents(ref events, GamepadVirtualKeys.Triangle, current.Y, was?.Y ?? false);
            }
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
                nextRepeatAt = DateTimeOffset.MinValue;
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
                    nextRepeatAt = DateTimeOffset.MinValue;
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
                    nextRepeatAt = now + RepeatDelay;
                }
            }
            else if (heldDirection != GamepadDirection.None && now >= nextRepeatAt)
            {
                AddEvent(ref events, new GamepadKeyEvent(DirectionKey(heldDirection), IsUp: false));
                nextRepeatAt = now + RepeatInterval;
            }
        }

        previous = current;

        return events ?? (IReadOnlyList<GamepadKeyEvent>)[];
    }

    private void ReleaseLeftTriggerChords(ref List<GamepadKeyEvent>? events)
    {
        ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.LeftTriggerA);
        ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.LeftTriggerB);
        ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.LeftTriggerX);
        ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.LeftTriggerY);
    }

    private void ReleaseRightTriggerChords(ref List<GamepadKeyEvent>? events)
    {
        ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.RightTriggerA);
        ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.RightTriggerB);
        ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.RightTriggerX);
        ReleaseButtonIfHeld(ref events, GamepadVirtualKeys.RightTriggerY);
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
