using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Gallean.Client;

internal sealed class ScrollFadeConverter : IMultiValueConverter
{
    private const double FadeLength = 36;

    public static ScrollFadeConverter Instance { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is not [Vector offset, Size extent, Size viewport])
        {
            return AvaloniaProperty.UnsetValue;
        }

        double top = Math.Clamp(offset.Y, 0, FadeLength);
        double bottom = Math.Clamp(extent.Height - viewport.Height - offset.Y, 0, FadeLength);

        if (top > 0 || bottom > 0)
        {
            return new ImmutableLinearGradientBrush(
                [
                    new ImmutableGradientStop(0, Theme.Artwork.FeatherFadeColor),
                    new ImmutableGradientStop(top / viewport.Height, Theme.Artwork.FeatherColor),
                    new ImmutableGradientStop(1 - (bottom / viewport.Height), Theme.Artwork.FeatherColor),
                    new ImmutableGradientStop(1, Theme.Artwork.FeatherFadeColor)
                ],
                startPoint: new RelativePoint(0, 0, RelativeUnit.Relative),
                endPoint: new RelativePoint(0, 1, RelativeUnit.Relative));
        }
        else
        {
            return null;
        }
    }
}
