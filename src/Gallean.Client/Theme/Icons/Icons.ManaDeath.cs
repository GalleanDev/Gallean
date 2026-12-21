using Avalonia;

namespace Gallean.Client;

internal static partial class Icons
{
    private static readonly IconGeometry ManaDeathIcon = CreateColored(
        viewBox: 100,
        CreateManaShapes(),
        MakeSolidBrush("#ff07040b"),
        MakeSolidBrush("#ff120a1c"),
        MakeLinearGradientBrush(
            new Point(38.0, 34.0),
            new Point(62.0, 65.0),
            [
                MakeGradientStop("#ff2f1a4d", 0.0),
                MakeGradientStop("#ff533385", 0.38),
                MakeGradientStop("#ff2f1a4d", 0.72),
                MakeGradientStop("#ff120a1c", 1.0)
            ]),
        MakeSolidBrush("#ff26153d"),
        MakeSolidBrush("#ff5c3993"),
        MakeRadialGradientBrush(
            new Point(22.0, 77.0),
            37.0,
            37.0,
            [
                MakeGradientStop("#ff8663c1", 0.0),
                MakeGradientStop("#ff6a43a8", 0.4),
                MakeGradientStop("#ff341d54", 0.87),
                MakeGradientStop("#ff25143b", 1.0)
            ]),
        MakeSolidBrush("#94211235"),
        MakeSolidBrush("#619371cc"),
        MakeSolidBrush("#ff7954b5"),
        MakeSolidBrush("#ffa688dd"),
        MakeSolidBrush("#ff201234"),
        MakeLinearGradientBrush(
            new Point(40.0, 34.0),
            new Point(53.0, 53.0),
            [
                MakeGradientStop("#ff8460bf", 0.0),
                MakeGradientStop("#ff6a43a8", 0.24),
                MakeGradientStop("#ff44286d", 0.66),
                MakeGradientStop("#ff7c57b7", 1.0)
            ]),
        MakeSolidBrush("#709d7dd5"),
        MakeSolidBrush("#912b1846"),
        MakeSolidBrush("#ff8a68c4"),
        MakeRadialGradientBrush(
            new Point(43.0, 47.0),
            13.0,
            13.0,
            [
                MakeGradientStop("#8cae91e4", 0.0),
                MakeGradientStop("#00a181d8", 1.0)
            ]),
        MakeSolidBrush("#ff25153c"),
        MakeRadialGradientBrush(
            new Point(73.0, 24.0),
            26.0,
            26.0,
            [
                MakeGradientStop("#ff7e5aba", 0.0),
                MakeGradientStop("#ff57368a", 0.55),
                MakeGradientStop("#ff2c1847", 1.0)
            ]),
        MakeSolidBrush("#8f9979d1"),
        MakeSolidBrush("#ff2f1a4d"),
        MakeSolidBrush("#ff825fbd"),
        MakeSolidBrush("#ffaf92e5"),
        MakeSolidBrush("#ff9a7ad2"),
        MakeSolidBrush("#ffcdb4ff"),
        MakeSolidBrush("#ffbea2f1"),
        MakeSolidBrush("#ffb194e6"),
        MakeSolidBrush("#ffae90e4"));
}
