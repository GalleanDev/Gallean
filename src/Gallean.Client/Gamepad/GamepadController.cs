using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Gallean.Client;

internal sealed class GamepadController : IDisposable
{
    private readonly TopLevel window;
    private readonly IGamepadStateReader reader;
    private readonly GamepadKeyEmulator emulator;
    private readonly GamepadPointerController pointerController;
    private readonly AnimationClock frameClock = new();
    private readonly ILog? log;
    private readonly IDisposable pointerMovedSubscription;
    private readonly IDisposable pointerPressedSubscription;
    private readonly IDisposable keyboardInputSubscription;

    private bool disposed;
    private bool loggedInactiveGate;
    private GamepadSnapshot? previousSnapshot;
    private bool previousCursorActive;
    private bool previousPanActive;
    private Visual? lastFallbackRoot;
    private WorldScreenView? lastActiveWorld;
    private RadialMenu? lastActionWheel;

    public GamepadController(TopLevel window, IGamepadStateReader reader, ILog? log = null, TimeProvider? timeProvider = null)
    {
        this.window = window;
        this.reader = reader;
        this.log = log;
        emulator = new GamepadKeyEmulator(timeProvider ?? TimeProvider.System);
        pointerController = new GamepadPointerController(window);

        pointerMovedSubscription = window.AddDisposableHandler(
            InputElement.PointerMovedEvent, OnPointerInput, RoutingStrategies.Tunnel, handledEventsToo: true);
        pointerPressedSubscription = window.AddDisposableHandler(
            InputElement.PointerPressedEvent, OnPointerInput, RoutingStrategies.Tunnel, handledEventsToo: true);
        keyboardInputSubscription = window.AddDisposableHandler(
            InputElement.KeyDownEvent, OnKeyboardInput, RoutingStrategies.Tunnel, handledEventsToo: true);
        Subscribe();
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        lastActiveWorld?.World.SetGamepadPanDirection(default);
        lastActiveWorld?.CancelRadialMenu();
        lastActiveWorld = null;
        DismissActionWheel();
        pointerMovedSubscription.Dispose();
        pointerPressedSubscription.Dispose();
        keyboardInputSubscription.Dispose();
        pointerController.Dispose();
        GamepadScope.SetIsGamepadInput(window, false);
        GamepadScope.SetIsConnected(window, false);
        GamepadScope.SetIsLeftTriggerHeld(window, false);
        GamepadScope.SetIsRightTriggerHeld(window, false);

        if (reader is IDisposable disposableReader)
        {
            disposableReader.Dispose();
        }
    }

    private void OnPointerInput(object? _, PointerEventArgs e)
    {
        if (!GamepadPointerController.IsDispatching)
        {
            UseMouseAndKeyboard();
        }
    }

    private void OnKeyboardInput(object? _, KeyEventArgs e)
    {
        if (e.KeyDeviceType != KeyDeviceType.Gamepad)
        {
            UseMouseAndKeyboard();
        }
    }

    private void UseMouseAndKeyboard()
    {
        GamepadScope.SetIsGamepadInput(window, false);
        lastActiveWorld?.CancelRadialMenu();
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
            TimeSpan delta = frameClock.Tick();
            ulong timestamp = (ulong)Math.Max(0.0, frameClock.Now.TotalMilliseconds);

            bool wasConnected = previousSnapshot is not null;
            bool wasAPressed = previousSnapshot?.A ?? false;
            bool wasBPressed = previousSnapshot?.B ?? false;
            bool wasYPressed = previousSnapshot?.Y ?? false;
            bool wasSquarePressed = previousSnapshot?.X ?? false;
            bool wasLeftTriggerHeld = previousSnapshot?.LeftTrigger ?? false;
            bool wasRightTriggerHeld = previousSnapshot?.RightTrigger ?? false;

            GamepadSnapshot? snapshot = IsWindowActive() ? reader.ReadSnapshot() : null;

            if (snapshot is { } rawSnapshot && SettingsScope.GetSettings(window).NintendoGamepadLayout)
            {
                snapshot = rawSnapshot.ApplyNintendoLayout();
            }

            bool isConnected = snapshot is not null;
            GamepadScope.SetIsConnected(window, isConnected);

            if (snapshot is { } currentSnapshot)
            {
                GamepadScope.SetGlyphStyle(window, currentSnapshot.GlyphStyle);
                GamepadScope.SetIsLeftTriggerHeld(window, currentSnapshot.LeftTrigger);
                GamepadScope.SetIsRightTriggerHeld(window, currentSnapshot.RightTrigger);
            }
            else
            {
                GamepadScope.SetIsLeftTriggerHeld(window, false);
                GamepadScope.SetIsRightTriggerHeld(window, false);
            }

            WorldScreenView? activeWorld = GetActiveWorldView();
            CityTabView? activeCity = isConnected ? GetActiveCityView() : null;
            StackTabView? activeStack = activeCity is null && isConnected ? GetActiveStackView() : null;
            SpellbookTabView? activeSpellbook = isConnected ? GetActiveSpellbookView() : null;
            BattleScreenView? activeBattle = isConnected ? GetActiveBattleView() : null;
            RadialMenu? actionWheel = isConnected
                ? activeWorld?.ActionWheel ?? activeCity?.ActionWheel ?? activeStack?.ActionWheel ?? activeSpellbook?.ActionWheel ?? activeBattle?.ActionWheel
                : null;
            if (!ReferenceEquals(lastActionWheel, actionWheel))
            {
                DismissActionWheel();
                lastActionWheel = actionWheel;
            }

            if (!ReferenceEquals(lastActiveWorld, activeWorld))
            {
                lastActiveWorld?.World.SetGamepadPanDirection(default);
                lastActiveWorld?.CancelRadialMenu();
                lastActiveWorld = activeWorld;
            }

            bool leftTriggerHeld = snapshot?.LeftTrigger ?? false;
            bool worldMode = isConnected && activeWorld is not null;
            bool rightTriggerHeld = snapshot?.RightTrigger ?? false;
            bool openMapMenu = leftTriggerHeld && !wasLeftTriggerHeld;
            bool openHeroMenu = rightTriggerHeld && !wasRightTriggerHeld;
            bool squarePressed = snapshot?.X ?? false;
            Vector cursorVector = snapshot?.ResolveCursorVector() ?? default;
            bool cursorStickActive = cursorVector != default;
            Vector panVector = snapshot?.ResolvePanVector() ?? default;
            bool panActive = panVector != default;
            bool openQuickcast = squarePressed && !wasSquarePressed && !leftTriggerHeld && !rightTriggerHeld &&
                                 (activeWorld is not null || activeSpellbook is not null);
            bool openRadialMenu = activeSpellbook is null && (openMapMenu || openHeroMenu);
            bool radialInput = actionWheel is not null && (openQuickcast || openRadialMenu || actionWheel.IsVisible);
            IReadOnlyList<GamepadKeyEvent> events = emulator.ComputeKeyEvents(snapshot, worldMode, radialInput);

            if (snapshot is not { } input)
            {
                GamepadScope.SetIsGamepadInput(window, false);
            }
            else if (HasAnyKeyDown(events) || openMapMenu || openHeroMenu ||
                     (input.A && !wasAPressed) || (input.B && !wasBPressed) ||
                     (squarePressed && !wasSquarePressed) || (input.Y && !wasYPressed) ||
                     (cursorStickActive && !previousCursorActive) || (panActive && !previousPanActive))
            {
                GamepadScope.SetIsGamepadInput(window, true);
            }

            bool closedRadialMenu = false;
            if (radialInput)
            {
                activeWorld?.World.SetGamepadPanDirection(default);
                pointerController.Deactivate(timestamp);

                GamepadSnapshot radialSnapshot = snapshot!.Value;
                if (radialSnapshot.B && !wasBPressed)
                {
                    actionWheel!.IsVisible = false;
                    closedRadialMenu = true;
                }
                else if (openQuickcast)
                {
                    if (activeWorld is not null)
                    {
                        activeWorld.OpenQuickcastMenu();
                    }
                    else
                    {
                        activeSpellbook?.OpenQuickcastAssignmentMenu();
                    }
                }
                else if (openRadialMenu && window.DataContext is GameViewModel game)
                {
                    if (activeWorld is not null)
                    {
                        activeWorld.OpenRadialMenu(forHero: !openMapMenu, game);
                    }
                    else if (activeCity is not null)
                    {
                        activeCity.OpenRadialMenu(forParty: !openMapMenu);
                    }
                    else if (activeStack is not null && openHeroMenu)
                    {
                        activeStack.OpenRadialMenu();
                    }
                    else if (activeBattle is not null)
                    {
                        activeBattle.OpenRadialMenu(forTurn: openHeroMenu);
                    }
                }
                else
                {
                    if (activeWorld is not null)
                    {
                        activeWorld.UpdateRadialMenu(radialSnapshot);
                    }
                    else
                    {
                        actionWheel!.UpdateSelection(radialSnapshot);
                    }

                    if (radialSnapshot.A && !wasAPressed)
                    {
                        actionWheel!.Confirm();
                    }
                }
            }
            else if (worldMode && GamepadScope.GetIsGamepadInput(window))
            {
                activeWorld!.World.SetGamepadPanDirection(panVector);
                pointerController.Update(
                    snapshot!.Value,
                    cursorVector,
                    wasAPressed,
                    wasYPressed,
                    delta,
                    timestamp,
                    panActive: panActive,
                    suppressClick: snapshot.Value.RightTrigger);
            }
            else
            {
                activeWorld?.World.SetGamepadPanDirection(default);
                activeWorld?.CancelRadialMenu();
                pointerController.Deactivate(timestamp);
                if (snapshot is { } preview && (preview.RightStickX != 0 || preview.RightStickY != 0) &&
                    window is GameView { TopScreen: SettingsScreenViewModel } settingsWindow &&
                    settingsWindow.GetTopScreenRoot() is SettingsScreenView settingsView)
                {
                    var stick = preview with { LeftStickX = preview.RightStickX, LeftStickY = preview.RightStickY };
                    settingsView.MovePreview(pointerController.CursorDelta(stick.ResolveCursorVector(), delta));
                }

                if (!worldMode && isConnected && (!wasConnected || events.Count > 0))
                {
                    EnsureScreenFocus();
                }
            }

            previousSnapshot = snapshot;
            previousCursorActive = cursorStickActive;
            previousPanActive = panActive;

            foreach (GamepadKeyEvent evt in events)
            {
                if (closedRadialMenu && !evt.IsUp && evt.Key == Key.Escape)
                {
                    continue;
                }

                Dispatch(evt);
            }
        }
        catch (Exception exception)
        {
            log?.Error("Gamepad polling failed.", exception);
        }

        if (!disposed)
        {
            Subscribe();
        }
    }

    private WorldScreenView? GetActiveWorldView()
    {
        if (window is not GameView { TopScreen: WorldScreenViewModel { IsActive: true } } gameView)
        {
            return null;
        }

        return gameView.GetTopScreenRoot() as WorldScreenView;
    }

    private CityTabView? GetActiveCityView()
    {
        if (window is not GameView { TopScreen: ManagementScreenViewModel { SelectedTab: CityTabViewModel } })
        {
            return null;
        }

        return GamepadViewRegistry.GetActiveCityView();
    }

    private StackTabView? GetActiveStackView()
    {
        if (window is not GameView { TopScreen: ManagementScreenViewModel { SelectedTab: StackTabViewModel } })
        {
            return null;
        }

        return GamepadViewRegistry.GetActiveStackView();
    }

    private BattleScreenView? GetActiveBattleView()
    {
        if (window is not GameView { TopScreen: BattleScreenViewModel { IsBattleOver: false, TransitionState: null, SideSwitchState: null } } gameView)
        {
            return null;
        }

        return gameView.GetTopScreenRoot() as BattleScreenView;
    }

    private SpellbookTabView? GetActiveSpellbookView()
    {
        if (window is not GameView { TopScreen: ManagementScreenViewModel { SelectedTab: SpellbookTabViewModel { IsInForeground: true } } })
        {
            return null;
        }

        return GamepadViewRegistry.GetActiveSpellbookView();
    }

    private static bool HasAnyKeyDown(IReadOnlyList<GamepadKeyEvent> events)
    {
        for (int i = 0; i < events.Count; i++)
        {
            if (!events[i].IsUp) return true;
        }
        return false;
    }

    private void DismissActionWheel()
    {
        if (lastActionWheel is not null)
        {
            lastActionWheel.IsVisible = false;
            lastActionWheel = null;
        }
    }

    private bool IsWindowActive()
    {
        if (window is not Window desktopWindow)
        {
            return true;
        }

        if (desktopWindow.WindowState == WindowState.Minimized)
        {
            NoteInactiveGate("minimized");
            return false;
        }

        // Gamescope keeps the fullscreen window as _NET_ACTIVE_WINDOW but often never
        // delivers FocusIn, so Avalonia leaves IsActive false and the pad is never read.
        if (desktopWindow.WindowState == WindowState.FullScreen || desktopWindow.IsActive)
        {
            return true;
        }

        NoteInactiveGate($"state={desktopWindow.WindowState} active={desktopWindow.IsActive}");
        return false;
    }

    private void NoteInactiveGate(string reason)
    {
        if (loggedInactiveGate)
        {
            return;
        }

        loggedInactiveGate = true;
        log?.Write($"Gamepad polling skipped: {reason}.");
    }

    private void Dispatch(GamepadKeyEvent evt)
    {
        if (evt.Key == Key.None)
        {
            return;
        }

        Interactive? target = GetDispatchTarget();

        if (target is null)
        {
            return;
        }

        KeyEventArgs args = new()
        {
            RoutedEvent = evt.IsUp ? InputElement.KeyUpEvent : InputElement.KeyDownEvent,
            Source = target,
            Key = evt.Key,
            KeyModifiers = KeyModifiers.None,
            KeyDeviceType = KeyDeviceType.Gamepad,
        };

        target.RaiseEvent(args);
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
            lastFallbackRoot = null;
            return;
        }

        if (!ReferenceEquals(lastFallbackRoot, root))
        {
            lastFallbackRoot = null;
        }

        Interactive? focused = window.FocusManager?.GetFocusedElement() as Interactive;

        if (IsFocusedWithin(focused, root))
        {
            return;
        }

        if (ReferenceEquals(focused, root) && ReferenceEquals(lastFallbackRoot, root))
        {
            return;
        }

        if (!GameView.FocusFirstFocusable(root))
        {
            lastFallbackRoot = root;
        }
    }

    private static bool IsFocusedWithin(Interactive? focused, Visual root)
    {
        if (focused is not Visual visual || ReferenceEquals(visual, root))
        {
            return false;
        }

        for (Visual? current = visual; current is not null; current = GetParent(current))
        {
            if (ReferenceEquals(current, root))
            {
                return true;
            }
        }

        return false;

        static Visual? GetParent(Visual current)
        {
            if (current is OverlayPopupHost)
            {
                return current.Parent as Visual;
            }

            return current.GetVisualParent();
        }
    }

    private Interactive? GetDispatchTarget()
    {
        IInputElement? focused = window.FocusManager?.GetFocusedElement();

        if (focused is Interactive interactive &&
            interactive is Visual visual &&
            visual.IsEffectivelyVisible &&
            window.IsVisualAncestorOf(visual))
        {
            return interactive;
        }

        return window.IsEffectivelyVisible ? window : null;
    }
}
