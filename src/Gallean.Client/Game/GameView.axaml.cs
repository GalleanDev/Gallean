using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Data.Core;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Gallean.Configuration;

namespace Gallean.Client;

internal sealed partial class GameView : Window
{
    private const int MinAssetPixelScale = 3;
    private const double SceneHeight = 600.0;

    private readonly Size minSize;
    private Task? exitSaveTask;

    public GameView()
    {
        InitializeComponent();

        minSize = new Size(MinWidth, MinHeight);

        ScalingChanged += OnScalingChanged;
        PositionChanged += OnPositionChanged;
        Resized += OnResized;
        Deactivated += OnDeactivated;

        AddHandler(KeyDownEvent, OnHintsKeyDown, RoutingStrategies.Tunnel, true);
        AddHandler(KeyUpEvent, OnHintsKeyUp, RoutingStrategies.Tunnel, true);
        AddHandler(PointerPressedEvent, OnDetailsPointerPressed, RoutingStrategies.Tunnel, true);
        AddHandler(PointerReleasedEvent, OnDetailsPointerReleased, RoutingStrategies.Tunnel, true);
        AddHandler(PointerCaptureLostEvent, OnDetailsPointerCaptureLost, RoutingStrategies.Tunnel, true);
    }

    private GameViewModel? ViewModel => (GameViewModel?)DataContext;

    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsWindowed { get; set; }

    [GeneratedStyledProperty]
    public partial AbstractScreenViewModel? TopScreen { get; set; }

    [GeneratedStyledProperty]
    public partial Language Language { get; set; }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        FitToScreen();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        GameViewModel? game = ViewModel;

        if (e.IsProgrammatic || game is null)
        {
            return;
        }

        e.Cancel = true;

        if (e.CloseReason == WindowCloseReason.WindowClosing)
        {
            if (game.TopScreen is not ExitPromptViewModel)
            {
                game.OpenExitPromptCommand.Execute(null);
            }
        }
        else if (exitSaveTask is null)
        {
            exitSaveTask = SaveAndCloseAsync(game);
            exitSaveTask.FileAndForget();
        }
    }

    private async Task SaveAndCloseAsync(GameViewModel game)
    {
        await game.WriteExitSaveAsync();

        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        ScalingChanged -= OnScalingChanged;
        PositionChanged -= OnPositionChanged;
        Resized -= OnResized;
        Deactivated -= OnDeactivated;

        base.OnClosed(e);
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);

        if (e.Source is Visual focused)
        {
            focused.DetachedFromVisualTree += OnFocusedDetached;
        }
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);

        if (e.Source is Visual focused)
        {
            focused.DetachedFromVisualTree -= OnFocusedDetached;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled)
        {
            return;
        }

        // Synthetic input (e.g. the gamepad key emulation) is raised directly on the focused
        // element, bypassing KeyboardDevice.ProcessRawEvent, which normally walks the
        // VisualParent chain and invokes each ancestor's KeyBindings before raising the event.
        // Emulate that walk here so window-level bindings (Escape -> cancel, and so on) also
        // apply to synthetic events, mirroring the real keyboard pipeline.
        if (TopScreen is not null)
        {
            Control? container = ScreenHost.ContainerFromItem(TopScreen);

            if (container is ContentPresenter { Child: not null } presenter)
            {
                foreach (Visual visual in presenter.Child.GetSelfAndVisualDescendants())
                {
                    if (visual is InputElement { IsEffectivelyVisible: true } element)
                    {
                        foreach (KeyBinding binding in element.KeyBindings)
                        {
                            binding.TryHandle(e);

                            if (e.Handled)
                            {
                                return;
                            }
                        }
                    }
                }
            }
        }

        foreach (KeyBinding binding in KeyBindings)
        {
            binding.TryHandle(e);

            if (e.Handled)
            {
                return;
            }
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == IsWindowedProperty)
        {
            bool windowed = WindowState != WindowState.FullScreen;

            if (IsWindowed != windowed)
            {
                WindowState = IsWindowed ? WindowState.Normal : WindowState.FullScreen;
            }
        }
        else if (e.Property == TopScreenProperty)
        {
            FocusTopScreen();
        }
        else if (e.Property == LanguageProperty)
        {
            UpdateBindingTargets();
            InvalidateLayout();
        }
        else if (e.Property == SettingsScope.SettingsProperty)
        {
            FitToScreen();
        }
        else if (e.Property == WindowStateProperty)
        {
            bool windowed = WindowState != WindowState.FullScreen;

            if (WindowState != WindowState.Minimized)
            {
                SetCurrentValue(IsWindowedProperty, windowed);
            }

            FitToScreen();
        }
    }

    private void OnFocusedDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Visual visual)
        {
            visual.DetachedFromVisualTree -= OnFocusedDetached;
        }

        FocusTopScreen();
    }

    private void UpdateBindingTargets()
    {
        HashSet<AvaloniaObject> visited = [];
        Stack<AvaloniaObject> stack = new();

        stack.Push(this);

        while (stack.TryPop(out AvaloniaObject? target))
        {
            if (visited.Add(target))
            {
                Type type = target.GetType();

                UpdateBindingTargets(target, AvaloniaPropertyRegistry.Instance.GetRegistered(type));
                UpdateBindingTargets(target, AvaloniaPropertyRegistry.Instance.GetRegisteredAttached(type));
                UpdateBindingTargets(target, AvaloniaPropertyRegistry.Instance.GetRegisteredDirect(type));

                if (target is Visual visual)
                {
                    foreach (Visual child in visual.GetVisualChildren())
                    {
                        stack.Push(child);
                    }
                }

                if (target is ILogical logical)
                {
                    foreach (ILogical child in logical.LogicalChildren)
                    {
                        if (child is AvaloniaObject logicalChild)
                        {
                            stack.Push(logicalChild);
                        }
                    }
                }
            }
        }
    }

    private void InvalidateLayout()
    {
        foreach (Visual visual in this.GetSelfAndVisualDescendants())
        {
            if (visual is Layoutable layoutable)
            {
                layoutable.InvalidateMeasure();
            }
        }
    }

    private static void UpdateBindingTargets(AvaloniaObject target, IReadOnlyList<AvaloniaProperty> properties)
    {
        foreach (AvaloniaProperty property in properties)
        {
            BindingExpressionBase? expression = BindingOperations.GetBindingExpressionBase(target, property);

            if (expression is not null)
            {
                if (ReadsNamedElement(expression))
                {
                    continue;
                }
                else
                {
                    expression.UpdateTarget();
                }
            }
        }

        static bool ReadsNamedElement(BindingExpressionBase expression)
        {
            return expression is UntypedBindingExpressionBase untyped && untyped.Description.Contains('#');
        }
    }

    private void OnScalingChanged(object? sender, EventArgs e)
    {
        FitToScreen();
    }

    private void OnPositionChanged(object? sender, PixelPointEventArgs e)
    {
        FitToScreen();
    }

    private void OnResized(object? sender, WindowResizedEventArgs e)
    {
        FitToScreen();
    }

    private void FitToScreen()
    {
        Screen? screen = Screens.ScreenFromWindow(this);

        if (screen is not null)
        {
            if (WindowState != WindowState.FullScreen)
            {
                FitToWorkingArea(screen.WorkingArea);
            }
            else
            {
                MinWidth = 0;
                MinHeight = 0;
            }

            UpdateAssetPixelScale(screen);
        }
    }

    private void FitToWorkingArea(PixelRect area)
    {
        PixelSize areaPixels = area.Size;
        Size areaSize = areaPixels.ToSize(DesktopScaling);
        Size frameSize = FrameSize ?? ClientSize;
        Size decorationSize = frameSize - ClientSize;
        Size maxClientSize = areaSize - decorationSize;

        MinWidth = Math.Min(minSize.Width, maxClientSize.Width);
        MinHeight = Math.Min(minSize.Height, maxClientSize.Height);

        if (WindowState == WindowState.Normal)
        {
            Size requestedSize = new(Width, Height);

            if (requestedSize.Width > maxClientSize.Width || requestedSize.Height > maxClientSize.Height)
            {
                Size clientSize = requestedSize.Constrain(maxClientSize);
                PixelSize pixelSize = PixelSize.FromSize(clientSize + decorationSize, DesktopScaling);

                Width = clientSize.Width;
                Height = clientSize.Height;
                Position = new PixelPoint(
                    Math.Max(area.X, Math.Min(Position.X, area.Right - pixelSize.Width)),
                    Math.Max(area.Y, Math.Min(Position.Y, area.Bottom - pixelSize.Height)));
            }
        }
    }

    private void UpdateAssetPixelScale(Screen screen)
    {
        IAssetProvider? assets = AssetScope.GetAssets(this);

        if (assets is not null)
        {
            GameSettings settings = SettingsScope.GetSettings(this);
            int pixelScale = (int)Math.Ceiling(screen.Bounds.Height * settings.RenderResolutionRatio / SceneHeight);
            pixelScale = Math.Max(pixelScale, MinAssetPixelScale);

            assets.SetMaxPixelScale(pixelScale);
        }
    }

    private void OnHintsKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftAlt or Key.RightAlt)
        {
            ViewModel?.ShowHints = true;
        }
    }

    private void OnHintsKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftAlt or Key.RightAlt)
        {
            ViewModel?.ShowHints = false;
        }
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        ViewModel?.ShowHints = false;
    }

    private void OnDetailsPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(this);
        GameViewModel? game = ViewModel;

        if (point.Properties.IsRightButtonPressed && game is not null)
        {
            object? content = GetDetailsContentAt(e);

            if (content is not null)
            {
                game.ShowDetails(content);
                e.Pointer.Capture(this);
                e.Handled = true;
            }
        }
    }

    private void OnDetailsPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        GameViewModel? game = ViewModel;

        if (e.InitialPressMouseButton == MouseButton.Right && game is not null)
        {
            game.HideDetails();

            if (ReferenceEquals(e.Pointer.Captured, this))
            {
                e.Pointer.Capture(null);
            }
        }
    }

    private void OnDetailsPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        ViewModel?.HideDetails();
    }

    private object? GetDetailsContentAt(PointerEventArgs e)
    {
        if (TopScreen is not null)
        {
            Control? container = ScreenHost.ContainerFromItem(TopScreen);

            if (container is not null)
            {
                Point position = e.GetPosition(this);

                foreach (Visual visual in this.GetVisualsAt(position))
                {
                    IDetailsSource? source = FindDetailsSource(visual, container);

                    if (source is not null)
                    {
                        return source.DetailsContent;
                    }
                }
            }
        }

        return null;
    }

    private static IDetailsSource? FindDetailsSource(Visual visual, Control screen)
    {
        IDetailsSource? source = null;

        for (Visual? current = visual; current is not null; current = GetParent(current))
        {
            if (current == screen)
            {
                return source;
            }

            source ??= current.DataContext as IDetailsSource;
        }

        return null;

        static Visual? GetParent(Visual visual)
        {
            if (visual is OverlayPopupHost)
            {
                return visual.Parent as Visual;
            }
            else
            {
                return visual.GetVisualParent();
            }
        }
    }

    private void FocusTopScreen()
    {
        if (TopScreen is not null)
        {
            Control? container = ScreenHost.ContainerFromItem(TopScreen);

            if (container is ContentPresenter presenter)
            {
                presenter.ApplyTemplate();
                FocusFirstFocusable(presenter.Child);
            }
        }
    }

    /// <summary>
    /// Returns the visual root of the current top screen, or null when the screen is not realized yet.
    /// </summary>
    internal Visual? GetTopScreenRoot()
    {
        if (TopScreen is null)
        {
            return null;
        }

        Control? container = ScreenHost.ContainerFromItem(TopScreen);

        if (container is ContentPresenter presenter)
        {
            presenter.ApplyTemplate();

            return presenter.Child;
        }

        return null;
    }

    /// <summary>
    /// Focuses the first visible, focusable control inside the given screen root.
    /// Falls back to the root itself when the screen has no focusable descendants.
    /// </summary>
    internal static void FocusFirstFocusable(Visual? root)
    {
        if (root is null)
        {
            return;
        }

        foreach (Visual child in root.GetVisualDescendants())
        {
            if (child is not IInputElement input)
            {
                continue;
            }

            if (!input.IsEffectivelyVisible || !input.Focusable || !input.IsEffectivelyEnabled)
            {
                continue;
            }

            input.Focus();
            return;
        }

        (root as IInputElement)?.Focus();
    }
}
