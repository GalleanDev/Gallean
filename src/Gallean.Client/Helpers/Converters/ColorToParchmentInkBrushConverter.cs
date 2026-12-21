using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Gallean.Client;

internal sealed class ColorToParchmentInkBrushConverter : IValueConverter
{
    private const double ParchmentInkLightness = 0.25;

    public static ColorToParchmentInkBrushConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        Color color = (Color)value!;
        HslColor hsl = color.ToHsl();
        HslColor parchmentInk = new(hsl.A, hsl.H, hsl.S, Math.Min(hsl.L, ParchmentInkLightness));

        return new ImmutableSolidColorBrush(parchmentInk.ToRgb());
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
