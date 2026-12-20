using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Gallean.Client;

internal sealed partial class CursorVisual : Control
{
    private readonly Dictionary<AssetAnimationKey.CursorType, CursorAnimation> cache = [];
    private readonly Cursor noneCursor = new(StandardCursorType.None);
    private CursorAnimation? animation;
    private int frameIndex;
    private bool frameRequested;
    private AssetAnimationKey.CursorType? hoverCursorType;
    private TimeSpan? startTime;
    private TopLevel? topLevel;

    [GeneratedStyledProperty]
    public partial AssetAnimationKey.CursorType CursorType { get; set; }

    [GeneratedStyledProperty]
    public partial bool HideInGamepadMode { get; set; }

    internal bool IsCursorHidden => HideInGamepadMode && GamepadScope.GetIsGamepadInput(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == CursorTypeProperty || e.Property == HideInGamepadModeProperty ||
            (e.Property == GamepadScope.IsGamepadInputProperty && HideInGamepadMode))
        {
            Refresh();
        }
        else if (e.Property == AssetScope.AssetsProperty ||
                 e.Property == UiScaleDecorator.RenderScalingProperty)
        {
            Reset();
            Refresh();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        topLevel = TopLevel.GetTopLevel(this);

        if (topLevel is not null)
        {
            topLevel.ScalingChanged += OnScalingChanged;
            topLevel.PropertyChanged += OnTopLevelPropertyChanged;
            topLevel.AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel, true);
            topLevel.AddHandler(PointerExitedEvent, OnPointerExited, RoutingStrategies.Direct, true);
        }

        Refresh();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        Reset();

        if (topLevel is not null)
        {
            topLevel.SetCursorOverride(null);
            topLevel.ScalingChanged -= OnScalingChanged;
            topLevel.PropertyChanged -= OnTopLevelPropertyChanged;
            topLevel.RemoveHandler(PointerMovedEvent, OnPointerMoved);
            topLevel.RemoveHandler(PointerExitedEvent, OnPointerExited);
            topLevel = null;
        }
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (e.Source is Control hovered)
        {
            UpdateHoverCursorType(CursorScope.GetCursorType(hovered));
        }
        else
        {
            UpdateHoverCursorType(null);
        }

        if (!GamepadPointerController.IsDispatching && topLevel is { } root && CursorScope.GetVirtualPosition(root) is null)
        {
            UpdateCursorPresentation();
        }
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        UpdateHoverCursorType(null);
    }

    private void UpdateHoverCursorType(AssetAnimationKey.CursorType? value)
    {
        if (value != hoverCursorType)
        {
            hoverCursorType = value;
            Refresh();
        }
    }

    private void OnScalingChanged(object? sender, EventArgs e)
    {
        Reset();
        Refresh();
    }

    private void OnTopLevelPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == CursorScope.DragImageProperty)
        {
            Reset();
            Refresh();
        }
        else if (e.Property == CursorScope.VirtualPositionProperty)
        {
            UpdateCursorPresentation();
        }
    }

    private void UpdateCursorPresentation()
    {
        if (topLevel is null)
        {
            return;
        }

        bool useVirtualCursor = CursorScope.GetVirtualPosition(topLevel) is not null;
        topLevel.SetCursorOverride(IsCursorHidden || useVirtualCursor ? noneCursor : animation?[frameIndex]);
        InvalidateVisual();
    }

    private void Reset()
    {
        animation = null;
        UpdateCursorPresentation();

        foreach (CursorAnimation cached in cache.Values)
        {
            cached.Dispose();
        }

        cache.Clear();
    }

    private void Refresh()
    {
        IAssetProvider? assets = AssetScope.GetAssets(this);

        if (topLevel is null)
        {
            return;
        }

        if (assets is null || IsCursorHidden)
        {
            animation = null;
            UpdateCursorPresentation();
            return;
        }

        AssetAnimationKey.CursorType type = hoverCursorType ?? CursorType;

        if (!cache.TryGetValue(type, out CursorAnimation? current))
        {
            AssetAnimationKey.Cursor key = new(type) { ModId = null };

            using AssetCache<Animation>.Lease arrow = assets.GetRequiredAnimation(key.Arrow);
            using AssetCache<Animation>.Lease? overlay = key.Overlay is null ? null : assets.GetRequiredAnimation(key.Overlay);

            CursorDragImage? dragImage = CursorScope.GetDragImage(topLevel);

            current = CursorAnimation.Create(arrow.Value, overlay?.Value, dragImage, UiScaleDecorator.GetRenderScaling(this));

            cache.Add(type, current);
        }

        animation = current;
        frameIndex = 0;
        startTime = null;

        UpdateCursorPresentation();

        RequestFrame();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (topLevel is null || animation is null)
        {
            return;
        }

        Point? virtualPosition = CursorScope.GetVirtualPosition(topLevel);

        if (virtualPosition is null)
        {
            return;
        }

        Point? localPosition = topLevel.TranslatePoint(virtualPosition.Value, this);

        if (localPosition is null)
        {
            return;
        }

        double scaling = animation.Scaling;

        if (scaling <= 0)
        {
            return;
        }

        double width = animation.Size.Width / scaling;
        double height = animation.Size.Height / scaling;
        double x = localPosition.Value.X - animation.HotSpot.X / scaling;
        double y = localPosition.Value.Y - animation.HotSpot.Y / scaling;

        context.DrawImage(animation.GetBitmap(frameIndex), new Rect(x, y, width, height));
    }

    private void RequestFrame()
    {
        if (!frameRequested && topLevel is not null && animation is { FrameCount: > 1 })
        {
            frameRequested = true;
            topLevel.RequestAnimationFrame(OnAnimationFrame);
        }
    }

    private void OnAnimationFrame(TimeSpan frameTime)
    {
        frameRequested = false;

        if (topLevel is null || animation is null)
        {
            return;
        }

        startTime ??= frameTime;

        int index = AnimationRate.Sprites.GetFrameIndex(frameTime - startTime.Value) % animation.FrameCount;

        if (index != frameIndex)
        {
            frameIndex = index;

            UpdateCursorPresentation();
        }

        RequestFrame();
    }
}
