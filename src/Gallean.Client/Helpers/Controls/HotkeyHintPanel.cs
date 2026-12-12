using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Gallean.Client;

internal sealed class HotkeyHintPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = default;

        foreach (Control child in Children)
        {
            if (child == Children[0])
            {
                child.Measure(availableSize);
                size = child.DesiredSize;
            }
            else
            {
                child.Measure(Size.Infinity);
            }
        }

        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (Control child in Children)
        {
            double width = Math.Max(finalSize.Width, child.DesiredSize.Width);
            double height = Math.Max(finalSize.Height, child.DesiredSize.Height);
            double left = (finalSize.Width - width) * GetAnchor(child.HorizontalAlignment);
            double top = (finalSize.Height - height) * GetAnchor(child.VerticalAlignment);

            child.Arrange(new Rect(left, top, width, height));
        }

        return finalSize;
    }

    private static double GetAnchor(HorizontalAlignment alignment)
    {
        return alignment switch
        {
            HorizontalAlignment.Left => 0,
            HorizontalAlignment.Right => 1,
            HorizontalAlignment.Center or HorizontalAlignment.Stretch => 0.5
        };
    }

    private static double GetAnchor(VerticalAlignment alignment)
    {
        return alignment switch
        {
            VerticalAlignment.Top => 0,
            VerticalAlignment.Bottom => 1,
            VerticalAlignment.Center or VerticalAlignment.Stretch => 0.5
        };
    }
}
