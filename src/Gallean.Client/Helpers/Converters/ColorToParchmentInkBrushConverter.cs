using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Gallean.Client;

internal sealed class ColorToParchmentInkBrushConverter : IValueConverter
{
    private const double Gamma = 2.2;
    private const double ParchmentInkLightness = 0.25;
    private const double ParchmentInkLuminance = 0.024;

    public static ColorToParchmentInkBrushConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        Color color = (Color)value!;
        HslColor hsl = color.ToHsl();
        double lightness = Math.Min(hsl.L, ParchmentInkLightness);
        HslColor shade = new(hsl.A, hsl.H, hsl.S, lightness);
        double luminance = GetLuminance(shade.ToRgb());
        double scale = Math.Min(Math.Pow(ParchmentInkLuminance / luminance, 1.0 / Gamma), 1);
        HslColor parchmentInk = new(hsl.A, hsl.H, hsl.S, lightness * scale);

        return new ImmutableSolidColorBrush(parchmentInk.ToRgb());
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    private static double GetLuminance(Color color)
    {
        double red = Math.Pow(color.R / 255.0, Gamma);
        double green = Math.Pow(color.G / 255.0, Gamma);
        double blue = Math.Pow(color.B / 255.0, Gamma);

        return (0.2126 * red) + (0.7152 * green) + (0.0722 * blue);
    }
}
