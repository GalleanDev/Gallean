using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Skia.Helpers;
using Avalonia.VisualTree;
using SkiaSharp;

namespace Gallean.Client;

internal sealed class DragDropBehavior(Control view)
{
    private const double DragThreshold = 5;
    private const string DragImageClass = "drag-image";
    private const string DropZoneClass = "drop-zone";
    private const string DragOverClass = "drag-over";

    private static readonly Size SmallUnitImageSize = new(76, 91);
    private static readonly Size LargeUnitImageSize = new(156, 91);
    private static readonly Size ItemImageSize = new(78, 78);
    private static readonly Size BattleItemImageSize = new(62.54, 78.44);
    private static readonly Point BattleItemImageAnchor = new(31.27, 63.1);
    private static readonly Size SpellImageSize = new(64, 64);

    private DragDropViewModel? dragDrop;
    private CursorDragImage? dragImage;
    private TopLevel? dragImageTopLevel;
    private Control? hoverZone;
    private IDragSource? pressSource;
    private Point pressPosition;
    private double pressScale = 1;
    private bool pressIsFacingLeft;

    public static void Attach(Control view)
    {
        DragDropBehavior behavior = new(view);

        view.AddHandler(InputElement.PointerPressedEvent, behavior.OnDragPointerPressed, RoutingStrategies.Tunnel, true);
        view.AddHandler(InputElement.PointerMovedEvent, behavior.OnDragPointerMoved, RoutingStrategies.Bubble, true);
        view.AddHandler(InputElement.PointerReleasedEvent, behavior.OnDragPointerReleased, RoutingStrategies.Bubble, true);
        view.AddHandler(InputElement.PointerCaptureLostEvent, behavior.OnDragPointerCaptureLost, RoutingStrategies.Bubble, true);
        view.DetachedFromVisualTree += behavior.OnViewDetachedFromVisualTree;
    }

    private static Size GetImageSize(DragPreviewType type)
    {
        return type switch
        {
            DragPreviewType.SmallUnit => SmallUnitImageSize,
            DragPreviewType.LargeUnit => LargeUnitImageSize,
            DragPreviewType.Item => ItemImageSize,
            DragPreviewType.BattleItem => BattleItemImageSize,
            DragPreviewType.Spell => SpellImageSize
        };
    }

    private static Point GetImageAnchor(DragPreviewType type)
    {
        return type switch
        {
            DragPreviewType.SmallUnit => new Rect(SmallUnitImageSize).Center,
            DragPreviewType.LargeUnit => new Rect(LargeUnitImageSize).Center,
            DragPreviewType.Item => new Rect(ItemImageSize).Center,
            DragPreviewType.BattleItem => BattleItemImageAnchor,
            DragPreviewType.Spell => new Rect(SpellImageSize).Center
        };
    }

    private static IDragSourceReference GetDragReference(IDragSource source, KeyModifiers modifiers)
    {
        if (modifiers.HasFlag(KeyModifiers.Shift) && source is IGroupDragSource groupSource)
        {
            return groupSource.GroupDragReference;
        }
        else
        {
            return source.DragReference;
        }
    }

    private static CursorDragImage RenderDragImage(DragPreview preview, Visual host, bool isFacingLeft, double scale, double renderScaling)
    {
        double pixelScale = scale * renderScaling;
        Size size = GetImageSize(preview.Type);
        Point anchor = GetImageAnchor(preview.Type);
        PixelSize pixelSize = PixelSize.FromSize(size, pixelScale);
        Vector dpi = new(96 * pixelScale, 96 * pixelScale);

        ContentControl adorner = new()
        {
            Content = preview,
            Width = size.Width,
            Height = size.Height
        };

        adorner.Classes.Add(DragImageClass);
        PortraitScope.SetIsFacingLeft(adorner, isFacingLeft);
        AdornerLayer.SetAdorner(host, adorner);
        adorner.Measure(size);
        adorner.Arrange(new Rect(size));

        using RenderTargetBitmap target = new(pixelSize, dpi);
        target.Render(adorner);

        AdornerLayer.SetAdorner(host, null);

        SKColorType colorType = PixelFormatHelper.ResolveColorType(target.Format);
        SKImageInfo info = new(pixelSize.Width, pixelSize.Height, colorType, SKAlphaType.Premul);

        using SKBitmap pixels = new(info);
        target.CopyPixels(new PixelRect(pixelSize), pixels.GetPixels(), pixels.ByteCount, pixels.RowBytes);

        SKImage image = SKImage.FromBitmap(pixels);

        return new CursorDragImage(image, size * scale, anchor * scale);
    }

    private Visual? FindElementAt<T>(Point point) where T : class
    {
        foreach (Visual visual in view.GetVisualsAt(point))
        {
            for (Visual? current = visual; current is not null; current = current.GetVisualParent())
            {
                if (current.DataContext is T)
                {
                    return current;
                }
            }
        }

        return null;
    }

    private IDragTargetReference? FindDropTargetAt(Point point)
    {
        foreach (Visual visual in view.GetVisualsAt(point))
        {
            for (Visual? current = visual; current is not null; current = current.GetVisualParent())
            {
                IDragTargetReference? target = GetDropTarget(current, point);

                if (target is not null)
                {
                    return target;
                }
            }
        }

        return null;
    }

    private IDragTargetReference? GetDropTarget(Visual visual, Point point)
    {
        if (visual.DataContext is IDropTarget target)
        {
            return target.DropReference;
        }
        else if (visual is IDropTargetSurface surface && view.TranslatePoint(point, visual) is { } position)
        {
            return surface.GetDropTargetAt(position);
        }
        else
        {
            return null;
        }
    }

    private double ScaleAt(Point point)
    {
        foreach (Visual visual in view.GetVisualsAt(point))
        {
            Matrix? transform = visual.TransformToVisual(view);

            if (transform is not null)
            {
                return transform.Value.M11;
            }
        }

        return 1;
    }

    private Control? FindDropZoneAt(Point point)
    {
        foreach (Visual visual in view.GetVisualsAt(point))
        {
            for (Visual? current = visual; current is not null; current = current.GetVisualParent())
            {
                if (current is Control control && control.Classes.Contains(DropZoneClass))
                {
                    return control;
                }
            }
        }

        return null;
    }

    private void OnDragPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        pressSource = null;

        PointerPoint point = e.GetCurrentPoint(view);

        if (dragDrop is null && point.Properties.IsLeftButtonPressed)
        {
            Point position = e.GetPosition(view);
            Visual? element = FindElementAt<IDragSource>(position);
            IDragSource? source = element?.DataContext as IDragSource;

            if (element is not null && source?.DragPreview is not null)
            {
                pressSource = source;
                pressPosition = position;
                pressScale = ScaleAt(position);
                pressIsFacingLeft = PortraitScope.GetIsFacingLeft(element);
            }
        }
    }

    private void OnDragPointerMoved(object? sender, PointerEventArgs e)
    {
        Point point = e.GetPosition(view);
        Vector delta = point - pressPosition;

        if (dragDrop is not null)
        {
            UpdateHoverZone(point);
            UpdateTarget(dragDrop, point);
            e.Handled = true;
        }
        else if (pressSource is not null && delta.Length >= DragThreshold)
        {
            IDragSource source = pressSource;

            pressSource = null;

            DragDropViewModel? started = BeginDrag(source, e.KeyModifiers);

            if (started is not null)
            {
                e.Pointer.Capture(view);
                UpdateHoverZone(point);
                UpdateTarget(started, point);
                e.Handled = true;
            }
        }
    }

    private void OnDragPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        pressSource = null;

        if (dragDrop is not null)
        {
            DragDropViewModel current = dragDrop;
            IDragTargetReference? target = FindDropTargetAt(e.GetPosition(view));

            EndDragImage();

            e.Pointer.Capture(null);
            e.Handled = true;

            if (target is not null)
            {
                current.DropAsync(target).FileAndForget();
            }
            else
            {
                current.EndDrag();
            }
        }
    }

    private void OnDragPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (dragDrop is not null)
        {
            if (ReferenceEquals(e.Pointer.Captured, view))
            {
                return;
            }

            DragDropViewModel current = dragDrop;

            EndDragImage();
            current.EndDrag();
        }
    }

    private void OnViewDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (dragDrop is not null)
        {
            DragDropViewModel current = dragDrop;

            EndDragImage();
            current.EndDrag();
        }
    }

    private DragDropViewModel? BeginDrag(IDragSource source, KeyModifiers modifiers)
    {
        DragPreview? preview = source.DragPreview;
        TopLevel? topLevel = TopLevel.GetTopLevel(view);

        if (preview is not null && topLevel is not null && view.DataContext is IDragDropHost host)
        {
            double renderScaling = UiScaleDecorator.GetRenderScaling(view);

            dragDrop = host.DragDrop;
            dragImage = RenderDragImage(preview, view, pressIsFacingLeft, pressScale, renderScaling);
            dragImageTopLevel = topLevel;
            CursorScope.SetDragImage(topLevel, dragImage);
            dragDrop.BeginDrag(GetDragReference(source, modifiers));

            return dragDrop;
        }
        else
        {
            return null;
        }
    }

    private void UpdateTarget(DragDropViewModel current, Point point)
    {
        current.Hover(FindDropTargetAt(point));
    }

    private void UpdateHoverZone(Point point)
    {
        Control? zone = FindDropZoneAt(point);

        if (ReferenceEquals(zone, hoverZone))
        {
            return;
        }

        hoverZone?.Classes.Remove(DragOverClass);
        zone?.Classes.Add(DragOverClass);
        hoverZone = zone;
    }

    private void EndDragImage()
    {
        hoverZone?.Classes.Remove(DragOverClass);
        hoverZone = null;
        dragDrop = null;

        if (dragImageTopLevel is not null)
        {
            CursorScope.SetDragImage(dragImageTopLevel, null);
            dragImageTopLevel = null;
        }

        dragImage?.Image.Dispose();
        dragImage = null;
    }
}
