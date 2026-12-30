using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using NUnit.Framework;
using System.Windows.Input;

namespace Gallean.Client.Tests;

public sealed class GamepadEmulatorTests
{
    [TestCase(0, 0, -1)]
    [TestCase(0, -1, 0)]
    [TestCase(1, 0, 1)]
    [TestCase(1, 1, 2)]
    [TestCase(-1, 1, 3)]
    [TestCase(-1, 0, 4)]
    public void RadialMenu_HighlightsSectorForDirection(double x, double y, int expected)
    {
        Assert.That(RadialMenu.ResolveSector(new Vector(x, y), 5), Is.EqualTo(expected));
    }

    [Test]
    public void RadialMenu_SuppressesChordsAndDoesNotReplayHeldButtons()
    {
        GamepadKeyEmulator emulator = new(TimeProvider.System);
        GamepadSnapshot snapshot = default;
        snapshot = snapshot with { LeftTrigger = true, X = true, DpadUp = true, Start = true };

        Assert.That(emulator.ComputeKeyEvents(snapshot, true, true), Is.Empty);
        snapshot = snapshot with { LeftTrigger = false };
        Assert.That(emulator.ComputeKeyEvents(snapshot, true, true), Is.Empty);
        Assert.That(emulator.ComputeKeyEvents(snapshot, true), Is.Empty);
    }

    [Test]
    public void DPad_Up_ResolvesUp()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: true, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 0, LeftStickY: 0);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Up));
    }

    [Test]
    public void DPad_Down_ResolvesDown()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: true, DpadLeft: false, DpadRight: false, LeftStickX: 0, LeftStickY: 0);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Down));
    }

    [Test]
    public void DPad_Left_ResolvesLeft()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: true, DpadRight: false, LeftStickX: 0, LeftStickY: 0);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Left));
    }

    [Test]
    public void DPad_Right_ResolvesRight()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: true, LeftStickX: 0, LeftStickY: 0);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Right));
    }

    [Test]
    public void Stick_Left_ResolvesLeft()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: -10000, LeftStickY: 0);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Left));
    }

    [Test]
    public void Stick_Right_ResolvesRight()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 10000, LeftStickY: 0);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Right));
    }

    [Test]
    public void Stick_Up_ResolvesUp()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 0, LeftStickY: -10000);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Up));
    }

    [Test]
    public void Stick_Down_ResolvesDown()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 0, LeftStickY: 10000);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Down));
    }

    [Test]
    public void Stick_WithinDeadZone_ResolvesNone()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 100, LeftStickY: -100);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.None));
    }

    [Test]
    public void Stick_DominantAxisWins()
    {
        // Almost straight up, slightly right: dominant axis is vertical.
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 1000, LeftStickY: -12000);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Up));
    }

    [Test]
    public void Stick_MinIntValue_DoesNotOverflow()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: int.MinValue, LeftStickY: 0);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Left));
    }

    [Test]
    public void DPad_WinsOverStick()
    {
        GamepadSnapshot snapshot = new(A: false, B: false, Y: false, Start: false, DpadUp: true, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 0, LeftStickY: 10000);

        Assert.That(snapshot.ResolveDirection(), Is.EqualTo(GamepadDirection.Up));
    }

    [Test]
    public void SdlReader_InitializesReadsAndDisposesCleanly()
    {
        using SdlGamepadStateReader reader = new();

        Assert.That(reader.InitializationError, Is.Null);
        Assert.DoesNotThrow(() => reader.ReadSnapshot());
    }

    [Test]
    public void PanVector_RightStickWithinDeadZone_ReturnsZero()
    {
        GamepadSnapshot snapshot = new(false, false, false, false, false, false, false, false, 0, 0, RightStickX: 4000, RightStickY: -4000);

        Assert.That(snapshot.ResolvePanVector(), Is.EqualTo(default(Vector)));
    }

    [Test]
    public void PanVector_RightStickFullRight_ReturnsUnitRight()
    {
        GamepadSnapshot snapshot = new(false, false, false, false, false, false, false, false, 0, 0, RightStickX: 32767, RightStickY: 0);
        Vector vector = snapshot.ResolvePanVector();

        Assert.That(vector.X, Is.EqualTo(1.0).Within(1e-6));
        Assert.That(vector.Y, Is.EqualTo(0.0).Within(1e-6));
    }

    [Test]
    public void PanVector_RightStickDiagonal_PreservesDirectionAndClampsMagnitude()
    {
        GamepadSnapshot snapshot = new(false, false, false, false, false, false, false, false, 0, 0, RightStickX: 32767, RightStickY: -32767);
        Vector vector = snapshot.ResolvePanVector();

        Assert.That(vector.X, Is.GreaterThan(0.0));
        Assert.That(vector.Y, Is.LessThan(0.0));
        Assert.That(vector.Length, Is.EqualTo(1.0).Within(1e-6));
    }

    [Test]
    public void PanVector_DPadWinsOverRightStick_AndNormalizesDiagonal()
    {
        GamepadSnapshot snapshot = new(false, false, false, false, DpadUp: true, DpadDown: false, DpadLeft: false, DpadRight: true, 0, 0, RightStickX: -30000, RightStickY: 30000);
        Vector vector = snapshot.ResolvePanVector();

        Assert.That(vector.X, Is.EqualTo(Math.Sqrt(0.5)).Within(1e-6));
        Assert.That(vector.Y, Is.EqualTo(-Math.Sqrt(0.5)).Within(1e-6));
    }

    [Test]
    public void CursorVector_LeftStickWithinDeadZone_ReturnsZero()
    {
        GamepadSnapshot snapshot = new(false, false, false, false, false, false, false, false, LeftStickX: 3000, LeftStickY: -3000);

        Assert.That(snapshot.ResolveCursorVector(), Is.EqualTo(default(Vector)));
    }

    [Test]
    public void CursorVector_LeftStickFullDeflection_ReturnsUnitVector()
    {
        GamepadSnapshot snapshot = new(false, false, false, false, false, false, false, false, LeftStickX: short.MinValue, LeftStickY: 0);
        Vector vector = snapshot.ResolveCursorVector();

        Assert.That(vector.X, Is.EqualTo(-1.0).Within(1e-6));
        Assert.That(vector.Y, Is.EqualTo(0.0).Within(1e-6));
    }

    [Test]
    public void CursorVector_LeftStickHalfTilt_IsSlowerThanLinearForPrecision()
    {
        int mid = (GamepadSnapshot.DefaultDeadZone + 32767) / 2;
        GamepadSnapshot snapshot = new(false, false, false, false, false, false, false, false, LeftStickX: mid, LeftStickY: 0);
        Vector vector = snapshot.ResolveCursorVector();

        Assert.That(vector.X, Is.GreaterThan(0.0));
        Assert.That(vector.X, Is.LessThan(0.5));
    }

    [AvaloniaTest]
    public void RadialMenu_LongCaption_KeepsTheWheelStill()
    {
        StubCommand command = new();
        RadialMenu menu = new();
        menu.Open(
        [
            new RadialOption(IconMoniker.Stack, "Heal", command),
            new RadialOption(
                IconMoniker.Stack,
                "A very long hire name that wraps " + new string('N', 180),
                command,
                Description: new string('D', 600),
                Note: new string('R', 240))
        ]);

        Layout(menu);
        Canvas wheel = menu.Children.OfType<Canvas>().Single();
        Rect wheelBounds = wheel.Bounds;
        Size size = menu.DesiredSize;

        menu.UpdateSelection(new GamepadSnapshot(false, false, false, false, false, true, false, false, 0, 0));
        Layout(menu);

        Assert.That(menu.DesiredSize, Is.EqualTo(new Size(300, 300)));
        Assert.That(menu.DesiredSize, Is.EqualTo(size));
        Assert.That(wheel.Bounds, Is.EqualTo(wheelBounds));
        Assert.That(wheel.Bounds, Is.EqualTo(new Rect(0, 0, 300, 300)));

        Border title = menu.Children.OfType<Border>().First();
        Border detail = menu.Children.OfType<Border>().Last();
        Assert.That(detail.IsVisible, Is.True);
        Assert.That(title.Bounds.Bottom, Is.LessThanOrEqualTo(wheel.Bounds.Top));
        Assert.That(detail.Bounds.Y, Is.GreaterThanOrEqualTo(wheel.Bounds.Bottom));
        Assert.That(detail.Bounds.Height, Is.GreaterThan(title.Bounds.Height));
    }

    private static void Layout(RadialMenu menu)
    {
        menu.Measure(new Size(1280, 800));
        menu.Arrange(new Rect(menu.DesiredSize));
    }

    private sealed class StubCommand : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
        }
    }
}

public sealed class GamepadKeyEmulatorTests
{
    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;
        private long timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => timestamp;
        public void AdjustClock(TimeSpan span) => current += span;

        public void Advance(TimeSpan span)
        {
            current += span;
            timestamp += span.Ticks;
        }

        public override DateTimeOffset GetUtcNow() => current;
    }

    private static GamepadSnapshot Empty() =>
        new(A: false, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 0, LeftStickY: 0);

    private static GamepadSnapshot Direction(GamepadDirection direction) => direction switch
    {
        GamepadDirection.Up => new GamepadSnapshot(false, false, false, false, true, false, false, false, 0, 0),
        GamepadDirection.Down => new GamepadSnapshot(false, false, false, false, false, true, false, false, 0, 0),
        GamepadDirection.Left => new GamepadSnapshot(false, false, false, false, false, false, true, false, 0, 0),
        GamepadDirection.Right => new GamepadSnapshot(false, false, false, false, false, false, false, true, 0, 0),
        _ => Empty(),
    };

    [Test]
    public void A_Press_EmitsEnterDown()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(
            new GamepadSnapshot(true, false, false, false, false, false, false, false, 0, 0));

        Assert.That(events, Is.EqualTo(new[] { new GamepadKeyEvent(Key.Enter, IsUp: false) }));
    }

    [Test]
    public void A_Release_EmitsEnterUp()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        emulator.ComputeKeyEvents(new GamepadSnapshot(true, false, false, false, false, false, false, false, 0, 0));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(Empty());

        Assert.That(events, Is.EqualTo(new[] { new GamepadKeyEvent(Key.Enter, IsUp: true) }));
    }

    [Test]
    public void B_Release_EmitsEscapeUp()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        emulator.ComputeKeyEvents(new GamepadSnapshot(false, true, false, false, false, false, false, false, 0, 0));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(Empty());

        Assert.That(events, Is.EqualTo(new[] { new GamepadKeyEvent(Key.Escape, IsUp: true) }));
    }

    [Test]
    public void Start_Press_EmitsStartDown()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, false, false, true, false, false, false, false, 0, 0));

        Assert.That(events, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.Start, IsUp: false) }));
    }

    [Test]
    public void BAndStart_PressedTogether_EmitEscapeAndStartIndependently()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        IReadOnlyList<GamepadKeyEvent> downEvents = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, true, false, true, false, false, false, false, 0, 0));
        Assert.That(downEvents, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(Key.Escape, IsUp: false),
            new GamepadKeyEvent(GamepadVirtualKeys.Start, IsUp: false)
        }));

        IReadOnlyList<GamepadKeyEvent> stillHeldEvents = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, false, false, true, false, false, false, false, 0, 0));
        Assert.That(stillHeldEvents, Is.EqualTo(new[] { new GamepadKeyEvent(Key.Escape, IsUp: true) }));

        IReadOnlyList<GamepadKeyEvent> upEvents = emulator.ComputeKeyEvents(Empty());
        Assert.That(upEvents, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.Start, IsUp: true) }));
    }

    [Test]
    public void BAndStart_HeldOnDisconnect_EmitsEscapeAndStartUp()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        emulator.ComputeKeyEvents(new GamepadSnapshot(false, true, false, true, false, false, false, false, 0, 0));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(null);

        Assert.That(events, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(Key.Escape, IsUp: true),
            new GamepadKeyEvent(GamepadVirtualKeys.Start, IsUp: true)
        }));
    }

    [Test]
    public void Y_Press_EmitsTriangleDown()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, false, true, false, false, false, false, false, 0, 0));

        Assert.That(events, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.Triangle, IsUp: false) }));
    }

    [Test]
    public void Y_Release_EmitsTriangleUp()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, true, false, false, false, false, false, 0, 0));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(Empty());

        Assert.That(events, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.Triangle, IsUp: true) }));
    }

    [Test]
    public void DirectionChange_ReleasesPreviousAndPressesNew()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        emulator.ComputeKeyEvents(Direction(GamepadDirection.Down));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(Direction(GamepadDirection.Left));

        Assert.That(events, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(Key.Down, IsUp: true),
            new GamepadKeyEvent(Key.Left, IsUp: false),
        }));
    }

    [Test]
    public void DirectionHeld_RepeatsAfterDelayAndInterval()
    {
        MutableTimeProvider timeProvider = new(DateTimeOffset.UtcNow);
        GamepadKeyEmulator emulator = new(timeProvider);

        emulator.ComputeKeyEvents(Direction(GamepadDirection.Down));

        timeProvider.Advance(TimeSpan.FromMilliseconds(260));
        IReadOnlyList<GamepadKeyEvent> firstRepeat = emulator.ComputeKeyEvents(Direction(GamepadDirection.Down));
        Assert.That(firstRepeat, Is.EqualTo(new[] { new GamepadKeyEvent(Key.Down, IsUp: false) }));

        timeProvider.Advance(TimeSpan.FromMilliseconds(50));
        Assert.That(emulator.ComputeKeyEvents(Direction(GamepadDirection.Down)), Is.Empty);

        timeProvider.Advance(TimeSpan.FromMilliseconds(60));
        IReadOnlyList<GamepadKeyEvent> secondRepeat = emulator.ComputeKeyEvents(Direction(GamepadDirection.Down));
        Assert.That(secondRepeat, Is.EqualTo(new[] { new GamepadKeyEvent(Key.Down, IsUp: false) }));
    }

    [TestCase(-24)]
    [TestCase(24)]
    public void DirectionHeld_ClockAdjustment_DoesNotAffectRepeat(int hours)
    {
        MutableTimeProvider time = new(DateTimeOffset.UtcNow);
        GamepadKeyEmulator emulator = new(time);
        GamepadSnapshot snapshot = Direction(GamepadDirection.Down);
        emulator.ComputeKeyEvents(snapshot);
        time.AdjustClock(TimeSpan.FromHours(hours));
        Assert.That(emulator.ComputeKeyEvents(snapshot), Is.Empty);
        time.Advance(TimeSpan.FromMilliseconds(260));
        Assert.That(emulator.ComputeKeyEvents(snapshot), Is.EqualTo(new[] { new GamepadKeyEvent(Key.Down, IsUp: false) }));
        time.AdjustClock(TimeSpan.FromHours(-hours));
        time.Advance(TimeSpan.FromMilliseconds(109));
        Assert.That(emulator.ComputeKeyEvents(snapshot), Is.Empty);
        time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.That(emulator.ComputeKeyEvents(snapshot), Is.EqualTo(new[] { new GamepadKeyEvent(Key.Down, IsUp: false) }));
    }

    [Test]
    public void DirectionHeld_NoRepeatTooSoon()
    {
        MutableTimeProvider timeProvider = new(DateTimeOffset.UtcNow);
        GamepadKeyEmulator emulator = new(timeProvider);

        emulator.ComputeKeyEvents(Direction(GamepadDirection.Down));

        timeProvider.Advance(TimeSpan.FromMilliseconds(100));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(Direction(GamepadDirection.Down));

        Assert.That(events, Is.Empty);
    }

    [Test]
    public void DirectionRelease_EmitsKeyUp()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        emulator.ComputeKeyEvents(Direction(GamepadDirection.Left));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(Empty());

        Assert.That(events, Is.EqualTo(new[] { new GamepadKeyEvent(Key.Left, IsUp: true) }));
    }

    [Test]
    public void Disconnect_ReleasesHeldKeys()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        emulator.ComputeKeyEvents(new GamepadSnapshot(true, false, false, false, false, true, false, false, 0, 0));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(null);

        Assert.That(events, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(Key.Enter, IsUp: true),
            new GamepadKeyEvent(Key.Down, IsUp: true),
        }));
    }

    [Test]
    public void NoController_EmitsNothing()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(null);

        Assert.That(events, Is.Empty);
    }

    [Test]
    public void LeftShoulder_PressAndRelease_EmitsVirtualKey()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        IReadOnlyList<GamepadKeyEvent> down = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, LeftShoulder: true));
        Assert.That(down, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.LeftShoulder, IsUp: false) }));

        IReadOnlyList<GamepadKeyEvent> up = emulator.ComputeKeyEvents(Empty());
        Assert.That(up, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.LeftShoulder, IsUp: true) }));
    }

    [Test]
    public void RightShoulder_PressAndRelease_EmitsVirtualKey()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        IReadOnlyList<GamepadKeyEvent> down = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, RightShoulder: true));
        Assert.That(down, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.RightShoulder, IsUp: false) }));

        IReadOnlyList<GamepadKeyEvent> up = emulator.ComputeKeyEvents(Empty());
        Assert.That(up, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.RightShoulder, IsUp: true) }));
    }

    [Test]
    public void Select_PressAndRelease_EmitsVirtualKey()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        IReadOnlyList<GamepadKeyEvent> down = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, Select: true));
        Assert.That(down, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.Select, IsUp: false) }));

        IReadOnlyList<GamepadKeyEvent> up = emulator.ComputeKeyEvents(Empty());
        Assert.That(up, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.Select, IsUp: true) }));
    }

    [Test]
    public void WorldMode_SuppressesEnterAndDirections_ButKeepsRightShoulderSelectAndEscape()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(
            new GamepadSnapshot(A: true, B: true, Y: false, Start: false, DpadUp: true, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 20000, LeftStickY: 0, RightShoulder: true, Select: true),
            suppressPointerControlledInputs: true);

        Assert.That(events, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(Key.Escape, IsUp: false),
            new GamepadKeyEvent(GamepadVirtualKeys.RightShoulder, IsUp: false),
            new GamepadKeyEvent(GamepadVirtualKeys.Select, IsUp: false),
        }));
    }

    [Test]
    public void EnteringWorldMode_ReleasesHeldEnterAndDirection()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        GamepadSnapshot held = new(A: true, B: false, Y: false, Start: false, DpadUp: false, DpadDown: true, DpadLeft: false, DpadRight: false, LeftStickX: 0, LeftStickY: 0);

        emulator.ComputeKeyEvents(held, suppressPointerControlledInputs: false);

        IReadOnlyList<GamepadKeyEvent> transitionEvents = emulator.ComputeKeyEvents(held, suppressPointerControlledInputs: true);

        Assert.That(transitionEvents, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(Key.Enter, IsUp: true),
            new GamepadKeyEvent(Key.Down, IsUp: true),
        }));
    }

    [Test]
    public void LeavingWorldMode_WhileHoldingA_DoesNotEmitPhantomEnter()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        GamepadSnapshot holdingA = new(A: true, B: false, Y: false, Start: false, DpadUp: false, DpadDown: false, DpadLeft: false, DpadRight: false, LeftStickX: 0, LeftStickY: 0);

        Assert.That(emulator.ComputeKeyEvents(holdingA, suppressPointerControlledInputs: true), Is.Empty);
        Assert.That(emulator.ComputeKeyEvents(holdingA, suppressPointerControlledInputs: false), Is.Empty);

        Assert.That(emulator.ComputeKeyEvents(Empty(), suppressPointerControlledInputs: false), Is.Empty);
        Assert.That(
            emulator.ComputeKeyEvents(holdingA, suppressPointerControlledInputs: false),
            Is.EqualTo(new[] { new GamepadKeyEvent(Key.Enter, IsUp: false) }));
    }

    [Test]
    public void LeftTrigger_WithFaceButtons_EmitsChordKeysWithoutEnterOrEscape()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, LeftTrigger: true)),
            Is.Empty);

        IReadOnlyList<GamepadKeyEvent> chordA = emulator.ComputeKeyEvents(
            new GamepadSnapshot(A: true, B: false, Y: false, Start: false, false, false, false, false, 0, 0, LeftTrigger: true));
        Assert.That(chordA, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerA, IsUp: false) }));

        IReadOnlyList<GamepadKeyEvent> chordB = emulator.ComputeKeyEvents(
            new GamepadSnapshot(A: false, B: true, Y: false, Start: false, false, false, false, false, 0, 0, LeftTrigger: true));
        Assert.That(chordB, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerA, IsUp: true),
            new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerB, IsUp: false),
        }));

        IReadOnlyList<GamepadKeyEvent> chordX = emulator.ComputeKeyEvents(
            new GamepadSnapshot(A: false, B: false, Y: false, Start: false, false, false, false, false, 0, 0, X: true, LeftTrigger: true));
        Assert.That(chordX, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerB, IsUp: true),
            new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerX, IsUp: false),
        }));

        IReadOnlyList<GamepadKeyEvent> chordY = emulator.ComputeKeyEvents(
            new GamepadSnapshot(A: false, B: false, Y: true, Start: false, false, false, false, false, 0, 0, LeftTrigger: true));
        Assert.That(chordY, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerX, IsUp: true),
            new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerY, IsUp: false),
        }));
    }

    [Test]
    public void ReleasingLeftTrigger_WhileHoldingB_DoesNotEmitPhantomEscape()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, LeftTrigger: true));
        emulator.ComputeKeyEvents(new GamepadSnapshot(false, B: true, false, false, false, false, false, false, 0, 0, LeftTrigger: true));

        IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, B: true, false, false, false, false, false, false, 0, 0, LeftTrigger: false));
        Assert.That(events, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerB, IsUp: true) }));
    }

    [Test]
    public void LeftTrigger_WithLeftAndRight_EmitsChordKeysWithoutArrows()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, LeftTrigger: true)),
            Is.Empty);

        IReadOnlyList<GamepadKeyEvent> leftEvents = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, false, false, false, false, false, DpadLeft: true, false, 0, 0, LeftTrigger: true));
        Assert.That(leftEvents, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerLeft, IsUp: false) }));

        IReadOnlyList<GamepadKeyEvent> rightEvents = emulator.ComputeKeyEvents(
            new GamepadSnapshot(false, false, false, false, false, false, false, DpadRight: true, 0, 0, LeftTrigger: true));
        Assert.That(rightEvents, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerLeft, IsUp: true),
            new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerRight, IsUp: false),
        }));
    }

    [Test]
    public void RightTrigger_WithFaceButtons_EmitsChordKeysWithoutEnterOrEscape()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, RightTrigger: true)),
            Is.Empty);

        IReadOnlyList<GamepadKeyEvent> chordA = emulator.ComputeKeyEvents(
            new GamepadSnapshot(A: true, B: false, Y: false, Start: false, false, false, false, false, 0, 0, RightTrigger: true));
        Assert.That(chordA, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerA, IsUp: false) }));

        IReadOnlyList<GamepadKeyEvent> chordB = emulator.ComputeKeyEvents(
            new GamepadSnapshot(A: false, B: true, Y: false, Start: false, false, false, false, false, 0, 0, RightTrigger: true));
        Assert.That(chordB, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerA, IsUp: true),
            new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerB, IsUp: false),
        }));

        IReadOnlyList<GamepadKeyEvent> chordY = emulator.ComputeKeyEvents(
            new GamepadSnapshot(A: false, B: false, Y: true, Start: false, false, false, false, false, 0, 0, RightTrigger: true));
        Assert.That(chordY, Is.EqualTo(new[]
        {
            new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerB, IsUp: true),
            new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerY, IsUp: false),
        }));

        IReadOnlyList<GamepadKeyEvent> releaseR2 = emulator.ComputeKeyEvents(
            new GamepadSnapshot(A: false, B: false, Y: true, Start: false, false, false, false, false, 0, 0, RightTrigger: false));
        Assert.That(releaseR2, Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerY, IsUp: true) }));
    }

    [Test]
    public void WorldMode_LeftTriggerAndRightTrigger_WithFaceButtons_EmitChordKeysWithoutEscapeOrSquare()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, LeftTrigger: true), suppressPointerControlledInputs: true),
            Is.Empty);

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, X: true, LeftTrigger: true), suppressPointerControlledInputs: true),
            Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerX, IsUp: false) }));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, Y: true, false, false, false, false, false, 0, 0, LeftTrigger: true), suppressPointerControlledInputs: true),
            Is.EqualTo(new[]
            {
                new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerX, IsUp: true),
                new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerY, IsUp: false),
            }));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, B: true, false, false, false, false, false, false, 0, 0, LeftTrigger: true), suppressPointerControlledInputs: true),
            Is.EqualTo(new[]
            {
                new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerB, IsUp: false),
                new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerY, IsUp: true),
            }));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, B: true, false, false, false, false, false, false, 0, 0, LeftTrigger: false), suppressPointerControlledInputs: true),
            Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.LeftTriggerB, IsUp: true) }));

        emulator.ComputeKeyEvents(Empty(), suppressPointerControlledInputs: true);

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, RightTrigger: true), suppressPointerControlledInputs: true),
            Is.Empty);

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(A: true, false, false, false, false, false, false, false, 0, 0, RightTrigger: true), suppressPointerControlledInputs: true),
            Is.EqualTo(new[] { new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerA, IsUp: false) }));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, B: true, false, false, false, false, false, false, 0, 0, RightTrigger: true), suppressPointerControlledInputs: true),
            Is.EqualTo(new[]
            {
                new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerA, IsUp: true),
                new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerB, IsUp: false),
            }));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, Y: true, false, false, false, false, false, 0, 0, RightTrigger: true), suppressPointerControlledInputs: true),
            Is.EqualTo(new[]
            {
                new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerB, IsUp: true),
                new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerY, IsUp: false),
            }));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, false, false, false, false, false, false, 0, 0, X: true, RightTrigger: true), suppressPointerControlledInputs: true),
            Is.EqualTo(new[]
            {
                new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerX, IsUp: false),
                new GamepadKeyEvent(GamepadVirtualKeys.RightTriggerY, IsUp: true),
            }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void SwitchingTriggers_ReleasesOldChordsWithoutReplayingHeldButtons(bool fromLeft)
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));
        GamepadSnapshot held = Empty() with { A = true, B = true, X = true, Y = true,
            LeftTrigger = fromLeft, RightTrigger = !fromLeft };
        emulator.ComputeKeyEvents(held);
        Key[] left = [GamepadVirtualKeys.LeftTriggerA, GamepadVirtualKeys.LeftTriggerB, GamepadVirtualKeys.LeftTriggerX, GamepadVirtualKeys.LeftTriggerY];
        Key[] right = [GamepadVirtualKeys.RightTriggerA, GamepadVirtualKeys.RightTriggerB, GamepadVirtualKeys.RightTriggerX, GamepadVirtualKeys.RightTriggerY];
        held = held with { LeftTrigger = !fromLeft, RightTrigger = fromLeft };
        Assert.That(emulator.ComputeKeyEvents(held), Is.EqualTo((fromLeft ? left : right).Select(key => new GamepadKeyEvent(key, IsUp: true))));
        Assert.That(emulator.ComputeKeyEvents(held), Is.Empty);
        emulator.ComputeKeyEvents(held with { A = false, B = false, X = false, Y = false });
        Assert.That(emulator.ComputeKeyEvents(held), Is.EqualTo((fromLeft ? right : left).Select(key => new GamepadKeyEvent(key, IsUp: false))));
    }

    [Test]
    public void WorldMode_TriangleAlone_IsSuppressedForPointerRightClick()
    {
        GamepadKeyEmulator emulator = new(new MutableTimeProvider(DateTimeOffset.UtcNow));

        Assert.That(
            emulator.ComputeKeyEvents(new GamepadSnapshot(false, false, Y: true, false, false, false, false, false, 0, 0), suppressPointerControlledInputs: true),
            Is.Empty);
        Assert.That(
            emulator.ComputeKeyEvents(Empty(), suppressPointerControlledInputs: true),
            Is.Empty);
    }
}
