using System.ComponentModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Configuration;

namespace Gallean.Client;

internal sealed partial class WorldVisual : AbstractAnimatedVisual
{
    private const double CameraSpeed = 2000.0;
    private const double ZoomStepFactor = 1.15;
    private const double MapScalingBaseHeight = 540.0;
    private const double FastForwardRate = 2.0;
    private const double InterfaceScrollMargin = 4.0;

    private static readonly ImmutableSolidColorBrush BackdropBrush = new(Client.Theme.World.BackdropColor);

    private readonly WorldAmbientSoundController ambientSoundController = new();
    private readonly AnimationClock animationClock = new();
    private readonly PlaybackClock playbackClock = new();
    private readonly AnimationPlayback<WorldRenderState.WorldAnimation> animationPlayback = new();
    private readonly AnimationPlayback<WorldRenderState.TerrainExpansionAnimation> terrainExpansionPlayback = new();
    private readonly HashSet<Key> pressedKeys = [];
    private readonly WorldRenderer renderer = new();
    private readonly ScrollHelper scrollHelper = new();
    private WorldScreenSnapshotWorker snapshotWorker = null!;
    private WorldCamera camera = null!;
    private Point? panAnchor;
    private Vector gamepadPanDirection;
    private CleanupList? cleanupList;
    private bool redrawRequested = true;
    private bool lastFrameDidRedraw;
    private int lastFrameIndex = -1;
    private long lastFrameTimestamp;
    private WorldRenderState? lastWorldState;
    private IAudioPlayback? animationSound;

    static WorldVisual()
    {
        AffectsRender<WorldVisual>(IsHitboxOverlayVisibleProperty);
    }

    public WorldVisual()
    {
        Focusable = false;
        ClipToBounds = true;
    }

    [GeneratedStyledProperty]
    public partial bool IsHitboxOverlayVisible { get; set; }

    private WorldScreenViewModel ViewModel => (WorldScreenViewModel)DataContext!;
    private IAssetProvider Assets => AssetScope.GetRequiredAssets(this);
    private IAudioPlayer Audio => AudioScope.GetRequiredAudio(this);
    private DiagnosticsRecorder Diagnostics => ViewModel.Game.DevTools.Diagnostics;

    public void Attach(WorldCamera worldCamera, WorldScreenSnapshotWorker worker)
    {
        camera = worldCamera;
        snapshotWorker = worker;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        CleanupList cleanup = new();
        cleanupList = cleanup;

        TopLevel? topLevel = TopLevel.GetTopLevel(this);

        if (topLevel is not null)
        {
            cleanup.Add(topLevel.AddDisposableHandler(PointerMovedEvent, OnTopLevelPointerMoved, RoutingStrategies.Bubble, true));
            cleanup.Add(topLevel.AddDisposableHandler(PointerExitedEvent, OnTopLevelPointerExited, RoutingStrategies.Direct, true));
            cleanup.Add(topLevel.AddDisposableHandler(PointerPressedEvent, OnTopLevelPointerPressed, RoutingStrategies.Tunnel, true));
            cleanup.Add(topLevel.AddDisposableHandler(KeyDownEvent, OnTopLevelPreviewKeyDown, RoutingStrategies.Tunnel));
            cleanup.Add(topLevel.AddDisposableHandler(KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Bubble, true));
            cleanup.Add(topLevel.AddDisposableHandler(KeyUpEvent, OnTopLevelKeyUp, RoutingStrategies.Bubble, true));

            topLevel.LostFocus += OnLostFocus;
            cleanup.Add(new ActionDisposable(() => topLevel.LostFocus -= OnLostFocus));
        }

        if (topLevel is Window window)
        {
            window.Deactivated += OnWindowDeactivated;
            cleanup.Add(new ActionDisposable(() => window.Deactivated -= OnWindowDeactivated));
        }

        snapshotWorker.Request(ViewModel.RenderRequest);

        WorldScreenViewModel viewModel = ViewModel;
        viewModel.CameraFocusRequested += OnCameraFocusRequested;
        cleanup.Add(new ActionDisposable(() => viewModel.CameraFocusRequested -= OnCameraFocusRequested));
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        cleanup.Add(new ActionDisposable(() => viewModel.PropertyChanged -= OnViewModelPropertyChanged));

        UpdateCameraBounds();

        if (ViewModel.CameraFocus is not null)
        {
            camera.LookAt(WorldTransform.ToWorldPoint(ViewModel.CameraFocus.Value));
        }

        redrawRequested = true;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        cleanupList?.Dispose();
        cleanupList = null;

        pressedKeys.Clear();
        gamepadPanDirection = default;
        scrollHelper.HandleInputReleased();
        ambientSoundController.Stop();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);

        camera.ViewportSize = e.NewSize;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        if (!ViewModel.IsActive)
        {
            return;
        }

        if (e.Delta.Y != 0)
        {
            double factor = e.Delta.Y > 0 ? ZoomStepFactor : 1.0 / ZoomStepFactor;
            camera.ZoomTo(camera.TargetZoom * factor, e.GetPosition(this));

            redrawRequested = true;
            e.Handled = true;
        }
    }

    private void OnTopLevelPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(this);

        if (point.Properties.IsLeftButtonPressed && ViewModel.FastForwardCommand.CanExecute(null))
        {
            ViewModel.FastForwardCommand.Execute(null);
        }
    }

    internal void SetGamepadPanDirection(Vector direction)
    {
        if (direction != gamepadPanDirection)
        {
            gamepadPanDirection = direction;

            if (direction is not { X: 0, Y: 0 })
            {
                scrollHelper.HandlePointerExited();
            }
        }
    }

    private void OnTopLevelPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (ViewModel.IsActive)
        {
            IRelayCommand[] commands = GetHotkeyCommands(e.Key, e.KeyModifiers, e.KeyDeviceType);

            if (commands.Length > 0)
            {
                IRelayCommand? command = Array.Find(commands, candidate => candidate.CanExecute(null));
                command?.Execute(null);

                e.Handled = true;
            }
            else if (e.KeyDeviceType != KeyDeviceType.Gamepad && GetHotkeyStackIndex(e.Key, e.KeyModifiers) is { } stackIndex)
            {
                SelectStackItem(stackIndex);

                e.Handled = true;
            }
            else if (GetHotkeyStackAction(e.Key, e.KeyModifiers, e.KeyDeviceType) is { } matches)
            {
                ActivateStackAction(matches);

                e.Handled = true;
            }
        }
        else if (ViewModel.Game.TopScreen is ManagementScreenViewModel && e.Source is not TextBox)
        {
            IRelayCommand[] commands = GetManagementHotkeyCommands(e.Key, e.KeyModifiers);

            if (commands.Length > 0)
            {
                IRelayCommand? command = Array.Find(commands, candidate => candidate.CanExecute(null));
                command?.Execute(null);

                e.Handled = true;
            }
        }
    }

    private void SelectStackItem(int index)
    {
        if (index < ViewModel.StackItems.Count)
        {
            WorldStackId stackId = ViewModel.StackItems[index].StackId;

            if (ViewModel.SelectStackItemCommand.CanExecute(stackId))
            {
                ViewModel.SelectStackItemCommand.Execute(stackId);
            }
        }
    }

    private void CastQuickcastSlot(int index)
    {
        foreach (WorldQuickcastSlotViewModel slot in ViewModel.QuickcastSlots)
        {
            if (slot.Slot == index && slot.CastCommand.CanExecute(null))
            {
                slot.CastCommand.Execute(null);
            }
        }
    }

    private void ActivateStackAction(Func<WorldStackAction, bool> matches)
    {
        WorldStackActionsViewModel? actions = ViewModel.StackActions;

        if (actions is not null)
        {
            foreach (WorldStackActionItemViewModel item in actions.Items)
            {
                if (matches(item.Action) && ViewModel.ActivateStackActionCommand.CanExecute(item.Action))
                {
                    ViewModel.ActivateStackActionCommand.Execute(item.Action);
                }
            }
        }
    }

    private IRelayCommand[] GetHotkeyCommands(Key key, KeyModifiers modifiers, KeyDeviceType deviceType)
    {
        if (deviceType == KeyDeviceType.Gamepad)
        {
            return (key, modifiers) switch
            {
                (GamepadVirtualKeys.LeftShoulder, KeyModifiers.None) => [ViewModel.SelectPreviousStackCommand],
                (GamepadVirtualKeys.RightShoulder, KeyModifiers.None) => [ViewModel.SelectNextStackCommand],
                (GamepadVirtualKeys.Select, KeyModifiers.None) => [ViewModel.RequestEndTurnCommand],
                _ => []
            };
        }

        return (key, modifiers) switch
        {
            (Key.Tab or Key.N, KeyModifiers.Shift) => [ViewModel.SelectPreviousStackCommand],
            (Key.Tab or Key.N, KeyModifiers.None) => [ViewModel.SelectNextStackCommand],
            (Key.T, KeyModifiers.None) => [ViewModel.InspectStackCommand],
            (Key.M, KeyModifiers.None) => [ViewModel.ContinuePathCommand],
            (Key.Space, KeyModifiers.None) => [ViewModel.FastForwardCommand],
            (Key.Enter or Key.G, KeyModifiers.None) => [ViewModel.FastForwardCommand, ViewModel.FinishStackCommand, ViewModel.SelectNextStackCommand],
            (Key.Enter, KeyModifiers.Control) => [ViewModel.EndTurnCommand],
            (Key.E, KeyModifiers.None) => [ViewModel.EndTurnCommand],
            (Key.C, KeyModifiers.None) => [ViewModel.OpenCapitalCommand],
            (Key.V, KeyModifiers.None) => [ViewModel.OpenBuildingsCommand],
            (Key.B, KeyModifiers.None) => [ViewModel.OpenSpellbookCommand],
            (Key.U or Key.J, KeyModifiers.None) => [ViewModel.OpenQuestCommand],
            (Key.P, KeyModifiers.None) => [ViewModel.OpenStackCommand],
            _ => []
        };
    }

    private IRelayCommand[] GetManagementHotkeyCommands(Key key, KeyModifiers modifiers)
    {
        return (key, modifiers) switch
        {
            (Key.C, KeyModifiers.None) => [ViewModel.OpenCapitalCommand],
            (Key.V, KeyModifiers.None) => [ViewModel.OpenBuildingsCommand],
            (Key.B, KeyModifiers.None) => [ViewModel.OpenSpellbookCommand],
            (Key.U or Key.J, KeyModifiers.None) => [ViewModel.OpenQuestCommand],
            (Key.P, KeyModifiers.None) => [ViewModel.OpenStackCommand],
            _ => []
        };
    }

    private static Func<WorldStackAction, bool>? GetHotkeyStackAction(Key key, KeyModifiers modifiers, KeyDeviceType deviceType)
    {
        if (deviceType == KeyDeviceType.Gamepad)
        {
            return null;
        }

        return (key, modifiers) switch
        {
            (Key.X, KeyModifiers.None) => action => action is WorldStackAction.Exchange,
            (Key.L, KeyModifiers.None) => action => action is WorldStackAction.LearnAbility,
            (Key.I, KeyModifiers.None) => action => action is WorldStackAction.SpellItems,
            (Key.R, KeyModifiers.None) => action => action is WorldStackAction.CreateRod,
            (Key.R, KeyModifiers.Shift) => action => action is WorldStackAction.DestroyRod,
            _ => null
        };
    }

    private static int? GetHotkeyStackIndex(Key key, KeyModifiers modifiers)
    {
        return (key, modifiers) switch
        {
            (Key.F1, KeyModifiers.None) => 0,
            (Key.F2, KeyModifiers.None) => 1,
            (Key.F3, KeyModifiers.None) => 2,
            (Key.F4, KeyModifiers.None) => 3,
            _ => null
        };
    }

    private static int? GetHotkeyQuickcastIndex(Key key, KeyModifiers modifiers)
    {
        return (key, modifiers) switch
        {
            (Key.D1 or Key.NumPad1, KeyModifiers.None) => 0,
            (Key.D2 or Key.NumPad2, KeyModifiers.None) => 1,
            (Key.D3 or Key.NumPad3, KeyModifiers.None) => 2,
            (Key.D4 or Key.NumPad4, KeyModifiers.None) => 3,
            (Key.D5 or Key.NumPad5, KeyModifiers.None) => 4,
            _ => null
        };
    }

    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (ViewModel.IsActive)
        {
            pressedKeys.Add(e.Key);
            UpdateAlternatePathing();
        }
    }

    private void OnTopLevelKeyUp(object? sender, KeyEventArgs e)
    {
        pressedKeys.Remove(e.Key);
        UpdateAlternatePathing();
    }

    private void UpdateAlternatePathing()
    {
        ViewModel.UpdateAlternatePathing(pressedKeys.Contains(Key.LeftCtrl) || pressedKeys.Contains(Key.RightCtrl));
    }

    private void OnLostFocus(object? sender, RoutedEventArgs e)
    {
        ReleaseInput();
    }

    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        ReleaseInput();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(WorldScreenViewModel.IsActive) && !ViewModel.IsActive)
        {
            ReleaseInput();
        }
    }

    private void ReleaseInput()
    {
        pressedKeys.Clear();
        gamepadPanDirection = default;
        scrollHelper.HandleInputReleased();
        panAnchor = null;

        ViewModel.UpdateAlternatePathing(false);
        ViewModel.HidePositionInfo();
    }

    private void OnCameraFocusRequested(WorldPosition position, TimeSpan duration)
    {
        camera.FocusOn(WorldTransform.ToWorldPoint(position), duration);
        redrawRequested = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (!ViewModel.IsActive)
        {
            return;
        }

        PointerPoint point = e.GetCurrentPoint(this);
        Point worldPoint = GetWorldPoint(e);
        IReadOnlyList<WorldRenderContent.HitTarget> hitTargets = snapshotWorker.Current?.WorldContent.HitTargets ?? [];
        WorldPosition? hitPosition = WorldHitTester.HitTest(hitTargets, worldPoint);

        if (point.Properties.IsRightButtonPressed)
        {
            ViewModel.HandleMapRightClick(WorldTransform.FromWorldPoint(worldPoint), hitPosition);
            e.Handled = true;
        }
        else if (point.Properties.IsLeftButtonPressed)
        {
            ViewModel.UpdateAlternatePathing(e.KeyModifiers.HasFlag(KeyModifiers.Control));
            ViewModel.HandleMapClickAsync(WorldTransform.FromWorldPoint(worldPoint), hitPosition, e.ClickCount).FileAndForget();
        }
        else if (point.Properties.IsMiddleButtonPressed)
        {
            panAnchor = worldPoint;
            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (e.InitialPressMouseButton == MouseButton.Right)
        {
            ViewModel.HidePositionInfo();
        }
        else if (e.InitialPressMouseButton == MouseButton.Middle)
        {
            panAnchor = null;
            e.Pointer.Capture(null);
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        panAnchor = null;

        ViewModel.HidePositionInfo();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (!ViewModel.IsActive)
        {
            return;
        }

        bool measure = Diagnostics.IsEnabled;
        long moveStartTimestamp = measure ? Stopwatch.GetTimestamp() : 0;

        if (panAnchor is not null)
        {
            camera.Move(panAnchor.Value - GetWorldPoint(e));
            redrawRequested = true;
        }

        Point worldPoint = GetWorldPoint(e);
        IReadOnlyList<WorldRenderContent.HitTarget> hitTargets = snapshotWorker.Current?.WorldContent.HitTargets ?? [];
        WorldPosition? hitPosition = WorldHitTester.HitTest(hitTargets, worldPoint);
        ViewModel.UpdateHover(WorldTransform.FromWorldPoint(worldPoint), hitPosition);

        if (measure)
        {
            Diagnostics.AddPointerMove(Stopwatch.GetElapsedTime(moveStartTimestamp), hitTargets.Count);
        }
    }

    private Point GetWorldPoint(PointerEventArgs e)
    {
        return camera.ScreenToWorld(e.GetPosition(this));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);

        ViewModel.ClearHover();
    }

    private void OnTopLevelPointerMoved(object? sender, PointerEventArgs e)
    {
        if (GamepadPointerController.IsDispatching)
        {
            return;
        }

        Point position = e.GetPosition(this);
        Rect interfaceRect = new Rect(Bounds.Size).Deflate(InterfaceScrollMargin);

        if (e.Source != this && interfaceRect.Contains(position))
        {
            scrollHelper.HandlePointerExited();
        }
        else
        {
            scrollHelper.HandlePointerMoved(position);
        }
    }

    private void OnTopLevelPointerExited(object? sender, PointerEventArgs e)
    {
        scrollHelper.HandlePointerExited();
    }

    protected override void OnFrame(TimeSpan frameTime)
    {
        TimeSpan elapsedTime = TimeSpan.Zero;
        bool measure = Diagnostics.IsEnabled;

        if (measure)
        {
            long now = Stopwatch.GetTimestamp();

            if (lastFrameTimestamp != 0)
            {
                elapsedTime = Stopwatch.GetElapsedTime(lastFrameTimestamp, now);
            }

            lastFrameTimestamp = now;
        }
        else
        {
            lastFrameTimestamp = 0;
        }

        long startTimestamp = measure ? Stopwatch.GetTimestamp() : 0;

        Exception? workerException = snapshotWorker.Exception;
        if (workerException is not null)
        {
            StopFrames();
            ViewModel.HandleRenderException(workerException);
            return;
        }

        bool didRedraw = false;

        try
        {
            if (snapshotWorker.Current is not null)
            {
                ViewModel.CompleteGameStart();
            }

            TimeSpan delta = animationClock.Tick();

            double playbackRate = ViewModel.IsFastForward ? FastForwardRate : 1.0;
            playbackClock.Advance(delta * playbackRate);

            TimeSpan now = playbackClock.Now;

            snapshotWorker.Request(ViewModel.RenderRequest);
            RegisterAnimation(snapshotWorker.Current, now);
            ViewModel.Update(delta, animationPlayback.GetElapsed(now));

            WorldScreenSnapshot? snapshot = snapshotWorker.Current;

            if (snapshot is not null && snapshot.RenderRequest.Animation == ViewModel.RenderRequest.Animation)
            {
                if (animationPlayback.TryComplete(now))
                {
                    animationSound?.Stop();
                    animationSound = null;

                    ViewModel.CompleteAnimation();
                }
            }

            WorldRenderState? worldState = snapshot?.WorldState;
            int frameIndex = AnimationRate.Sprites.GetFrameIndex(animationClock.Now);
            bool redraw = false;

            if (redrawRequested)
            {
                redraw = true;
            }

            if (!ReferenceEquals(worldState, lastWorldState))
            {
                redraw = true;
            }

            if (ViewModel.IsActive)
            {
                UpdateCameraBounds();

                if (UpdateCamera(delta))
                {
                    redraw = true;
                }
            }

            if (animationPlayback.IsPlaying || terrainExpansionPlayback.IsPlaying)
            {
                redraw = true;
            }

            if (ViewModel.IsActive || ViewModel.Game.TopScreen is AbstractLiveBackgroundScreenViewModel)
            {
                if (frameIndex != lastFrameIndex)
                {
                    redraw = true;
                }

                ambientSoundController.Update(snapshotWorker.Current?.WorldState.AmbientSounds ?? [], camera.Center, Audio);
            }
            else
            {
                ambientSoundController.Stop();
            }

            if (redraw)
            {
                didRedraw = true;
                redrawRequested = false;
                lastFrameIndex = frameIndex;
                lastWorldState = worldState;
                InvalidateVisual();
            }
        }
        finally
        {
            if (measure)
            {
                if (elapsedTime > TimeSpan.Zero)
                {
                    Diagnostics.AddFrame(elapsedTime, didRedraw && lastFrameDidRedraw);
                }

                Diagnostics.AddLoop(Stopwatch.GetElapsedTime(startTimestamp));
            }

            lastFrameDidRedraw = didRedraw;
        }
    }

    private void UpdateCameraBounds()
    {
        TopLevel? topLevel = TopLevel.GetTopLevel(this);

        camera.ViewportSize = Bounds.Size;
        camera.MapWidth = ViewModel.MapWidth;
        camera.MapHeight = ViewModel.MapHeight;

        if (topLevel is not null)
        {
            double mapScaling = GetMapScaling(topLevel.ClientSize.Height * topLevel.RenderScaling);
            camera.UiScale = UiScaleDecorator.GetRenderScaling(this) / mapScaling;
        }
    }

    private static double GetMapScaling(double deviceHeight)
    {
        if (double.IsFinite(deviceHeight))
        {
            return Math.Max(Math.Sqrt(deviceHeight / MapScalingBaseHeight), 1);
        }
        else
        {
            return 1.0;
        }
    }

    private bool UpdateCamera(TimeSpan delta)
    {
        Vector direction = GetKeyboardPanDirection();
        bool normalize = true;

        if (direction is { X: 0, Y: 0 } && gamepadPanDirection is not { X: 0, Y: 0 })
        {
            direction = gamepadPanDirection;
            normalize = false;
        }

        if (direction is { X: 0, Y: 0 })
        {
            direction = scrollHelper.GetDirection(Bounds.Size);
        }

        bool moved = false;

        if (panAnchor is null && direction is not { X: 0, Y: 0 })
        {
            Vector velocity = normalize ? direction.Normalize() : direction;
            moved = camera.PanBy(velocity * (CameraSpeed * delta.TotalSeconds / camera.Zoom));
        }

        return camera.Animate(delta) || moved;
    }

    private Vector GetKeyboardPanDirection()
    {
        double directionX = 0;
        double directionY = 0;

        if (pressedKeys.Contains(Key.Left) || pressedKeys.Contains(Key.A))
        {
            directionX -= 1;
        }

        if (pressedKeys.Contains(Key.Right) || pressedKeys.Contains(Key.D))
        {
            directionX += 1;
        }

        if (pressedKeys.Contains(Key.Up) || pressedKeys.Contains(Key.W))
        {
            directionY -= 1;
        }

        if (pressedKeys.Contains(Key.Down) || pressedKeys.Contains(Key.S))
        {
            directionY += 1;
        }

        return new Vector(directionX, directionY);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        WorldScreenSnapshot? snapshot = snapshotWorker.Current;

        if (snapshot is null)
        {
            context.FillRectangle(BackdropBrush, new Rect(Bounds.Size));

            return;
        }

        TimeSpan loopTime = animationClock.Now;
        TimeSpan playbackTime = playbackClock.Now;

        RegisterAnimation(snapshot, playbackTime);

        TimeSpan animationTime = animationPlayback.GetElapsed(playbackTime);
        TimeSpan terrainExpansionTime = terrainExpansionPlayback.GetElapsed(playbackTime);
        Matrix view = camera.GetViewMatrix();
        GameSettings settings = SettingsScope.GetSettings(this);

        context.Custom(new WorldRenderOperation(
            new Rect(Bounds.Size),
            view,
            snapshot.WorldState,
            snapshot.WorldContent,
            renderer,
            Assets,
            loopTime,
            animationTime,
            terrainExpansionTime,
            settings.RenderResolutionRatio,
            IsHitboxOverlayVisible,
            Diagnostics));
    }

    private void RegisterAnimation(WorldScreenSnapshot? snapshot, TimeSpan now)
    {
        WorldRenderState.WorldAnimation? animation = snapshot?.WorldState.Animation;
        WorldRenderState.TerrainExpansionAnimation? terrainExpansion = snapshot?.WorldState.TerrainExpansion;

        if (terrainExpansionPlayback.Register(terrainExpansion, now) && terrainExpansion is not null)
        {
            Audio.PlaySound(terrainExpansion.SoundKey);
        }

        if (animation is not null &&
            animationPlayback.Current is not null &&
            animation.Continues(animationPlayback.Current))
        {
            animationPlayback.Continue(animation);
        }
        else if (animationPlayback.Register(animation, now) && animation is not null)
        {
            if (animation.Accept(WorldAnimationSoundVisitor.Instance, Empty.Value) is { } soundKey)
            {
                IAudioPlayback? playback = Audio.PlaySound(soundKey);

                if (animation.StopsSoundOnCompletion)
                {
                    animationSound = playback;
                }
            }
        }
    }
}
