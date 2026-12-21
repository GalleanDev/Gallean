using Avalonia;

namespace Gallean.Client;

internal static partial class Icons
{
    private static readonly IconGeometry ManaRuneIcon = CreateColored(
        viewBox: 100,
        CreateManaShapes(),
        MakeSolidBrush("#ff1c1d21"),
        MakeSolidBrush("#ff454952"),
        MakeLinearGradientBrush(
            new Point(38.0, 34.0),
            new Point(62.0, 65.0),
            [
                MakeGradientStop("#ffa4a9b3", 0.0),
                MakeGradientStop("#ffcaced5", 0.38),
                MakeGradientStop("#ffa4a9b3", 0.72),
                MakeGradientStop("#ff454952", 1.0)
            ]),
        MakeSolidBrush("#ff858a94"),
        MakeSolidBrush("#ffd3d7dd"),
        MakeRadialGradientBrush(
            new Point(22.0, 77.0),
            37.0,
            37.0,
            [
                MakeGradientStop("#ffeaecf0", 0.0),
                MakeGradientStop("#ffe2e5ea", 0.4),
                MakeGradientStop("#ffa9aeb7", 0.87),
                MakeGradientStop("#ff828690", 1.0)
            ]),
        MakeSolidBrush("#94757a83"),
        MakeSolidBrush("#61eef0f3"),
        MakeSolidBrush("#ffe6e9ed"),
        MakeSolidBrush("#fff4f5f7"),
        MakeSolidBrush("#ff737781"),
        MakeLinearGradientBrush(
            new Point(40.0, 34.0),
            new Point(53.0, 53.0),
            [
                MakeGradientStop("#ffeaecef", 0.0),
                MakeGradientStop("#ffe2e5ea", 0.24),
                MakeGradientStop("#ffbabec6", 0.66),
                MakeGradientStop("#ffe7eaee", 1.0)
            ]),
        MakeSolidBrush("#70f1f2f5"),
        MakeSolidBrush("#91979ca6"),
        MakeSolidBrush("#ffebedf1"),
        MakeRadialGradientBrush(
            new Point(43.0, 47.0),
            13.0,
            13.0,
            [
                MakeGradientStop("#8cf6f7f8", 0.0),
                MakeGradientStop("#00f2f3f6", 1.0)
            ]),
        MakeSolidBrush("#ff838892"),
        MakeRadialGradientBrush(
            new Point(73.0, 24.0),
            26.0,
            26.0,
            [
                MakeGradientStop("#ffe8eaee", 0.0),
                MakeGradientStop("#ffced1d8", 0.55),
                MakeGradientStop("#ff999ea7", 1.0)
            ]),
        MakeSolidBrush("#8ff0f1f4"),
        MakeSolidBrush("#ffa4a9b3"),
        MakeSolidBrush("#ffe9ebef"),
        MakeSolidBrush("#fff6f7f9"),
        MakeSolidBrush("#fff0f2f4"),
        MakeSolidBrush("#ffffffff"),
        MakeSolidBrush("#fffafbfc"),
        MakeSolidBrush("#fff7f8f9"),
        MakeSolidBrush("#fff6f7f8"));
}
