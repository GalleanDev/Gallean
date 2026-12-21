using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Gallean.Client;

internal sealed class ColorToInkBrushConverter : IValueConverter
{
    private const double InkLightness = 0.25;

    public static ColorToInkBrushConverter Instance { get; } = new();

    public static Color ToInk(Color color)
    {
        HslColor hsl = color.ToHsl();
        HslColor ink = new(hsl.A, hsl.H, hsl.S, Math.Min(hsl.L, InkLightness));

        return ink.ToRgb();
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new ImmutableSolidColorBrush(ToInk((Color)value!));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
