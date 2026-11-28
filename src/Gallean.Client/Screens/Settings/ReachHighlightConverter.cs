using System.Globalization;
using Avalonia.Data.Converters;

namespace Gallean.Client;

internal sealed class ReachHighlightConverter : IValueConverter
{
    public static ReachHighlightConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not bool enabled)
        {
            throw new ArgumentException("Unexpected value type.", nameof(value));
        }

        return ReachHighlightFormatter.Format(enabled);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
