using Avalonia;

namespace Gallean.Client;

internal static partial class Icons
{
    private static readonly IconGeometry ManaLifeIcon = CreateColored(
        viewBox: 100,
        CreateManaShapes(),
        MakeSolidBrush("#ff051125"),
        MakeSolidBrush("#ff0d2a5c"),
        MakeLinearGradientBrush(
            new Point(38.0, 34.0),
            new Point(62.0, 65.0),
            [
                MakeGradientStop("#ff1f5fa8", 0.0),
                MakeGradientStop("#ff438cca", 0.38),
                MakeGradientStop("#ff1f5fa8", 0.72),
                MakeGradientStop("#ff0d2a5c", 1.0)
            ]),
        MakeSolidBrush("#ff194e8f"),
        MakeSolidBrush("#ff4c97d3"),
        MakeRadialGradientBrush(
            new Point(22.0, 77.0),
            37.0,
            37.0,
            [
                MakeGradientStop("#ff7dbce9", 0.0),
                MakeGradientStop("#ff5aa8e0", 0.4),
                MakeGradientStop("#ff2465ac", 0.87),
                MakeGradientStop("#ff184c8d", 1.0)
            ]),
        MakeSolidBrush("#94164582"),
        MakeSolidBrush("#618cc6ed"),
        MakeSolidBrush("#ff6db3e5"),
        MakeSolidBrush("#ffa4d4f3"),
        MakeSolidBrush("#ff164381"),
        MakeLinearGradientBrush(
            new Point(40.0, 34.0),
            new Point(53.0, 53.0),
            [
                MakeGradientStop("#ff7abbe8", 0.0),
                MakeGradientStop("#ff5aa8e0", 0.24),
                MakeGradientStop("#ff3479bc", 0.66),
                MakeGradientStop("#ff70b5e5", 1.0)
            ]),
        MakeSolidBrush("#7099cdf0"),
        MakeSolidBrush("#911d589e"),
        MakeSolidBrush("#ff82bfea"),
        MakeRadialGradientBrush(
            new Point(43.0, 47.0),
            13.0,
            13.0,
            [
                MakeGradientStop("#8caed9f5", 0.0),
                MakeGradientStop("#009dd0f1", 1.0)
            ]),
        MakeSolidBrush("#ff194d8e"),
        MakeRadialGradientBrush(
            new Point(73.0, 24.0),
            26.0,
            26.0,
            [
                MakeGradientStop("#ff73b7e6", 0.0),
                MakeGradientStop("#ff4790ce", 0.55),
                MakeGradientStop("#ff1d599f", 1.0)
            ]),
        MakeSolidBrush("#8f94caef"),
        MakeSolidBrush("#ff1f5fa8"),
        MakeSolidBrush("#ff78bae8"),
        MakeSolidBrush("#ffafdaf6"),
        MakeSolidBrush("#ff95cbef"),
        MakeSolidBrush("#ffd4f0ff"),
        MakeSolidBrush("#ffc1e5fa"),
        MakeSolidBrush("#ffb1dcf6"),
        MakeSolidBrush("#ffaed9f5"));
}
