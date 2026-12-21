using Avalonia;

namespace Gallean.Client;

internal static partial class Icons
{
    private static readonly IconGeometry ManaGroveIcon = CreateColored(
        viewBox: 100,
        CreateManaShapes(),
        MakeSolidBrush("#ff061407"),
        MakeSolidBrush("#ff0f3311"),
        MakeLinearGradientBrush(
            new Point(38.0, 34.0),
            new Point(62.0, 65.0),
            [
                MakeGradientStop("#ff2f7a2b", 0.0),
                MakeGradientStop("#ff54a440", 0.38),
                MakeGradientStop("#ff2f7a2b", 0.72),
                MakeGradientStop("#ff0f3311", 1.0)
            ]),
        MakeSolidBrush("#ff256323"),
        MakeSolidBrush("#ff5eaf46"),
        MakeRadialGradientBrush(
            new Point(22.0, 77.0),
            37.0,
            37.0,
            [
                MakeGradientStop("#ff8ccf71", 0.0),
                MakeGradientStop("#ff6cbf4e", 0.4),
                MakeGradientStop("#ff34802e", 0.87),
                MakeGradientStop("#ff236022", 1.0)
            ]),
        MakeSolidBrush("#941f571e"),
        MakeSolidBrush("#619ad680"),
        MakeSolidBrush("#ff7dc861"),
        MakeSolidBrush("#ffb0e198"),
        MakeSolidBrush("#ff1e551d"),
        MakeLinearGradientBrush(
            new Point(40.0, 34.0),
            new Point(53.0, 53.0),
            [
                MakeGradientStop("#ff89ce6e", 0.0),
                MakeGradientStop("#ff6cbf4e", 0.24),
                MakeGradientStop("#ff449237", 0.66),
                MakeGradientStop("#ff80c964", 1.0)
            ]),
        MakeSolidBrush("#70a5dc8d"),
        MakeSolidBrush("#912b7027"),
        MakeSolidBrush("#ff90d176"),
        MakeRadialGradientBrush(
            new Point(43.0, 47.0),
            13.0,
            13.0,
            [
                MakeGradientStop("#8cb9e5a2", 0.0),
                MakeGradientStop("#00aade91", 1.0)
            ]),
        MakeSolidBrush("#ff246222"),
        MakeRadialGradientBrush(
            new Point(73.0, 24.0),
            26.0,
            26.0,
            [
                MakeGradientStop("#ff83cb67", 0.0),
                MakeGradientStop("#ff58a943", 0.55),
                MakeGradientStop("#ff2b7228", 1.0)
            ]),
        MakeSolidBrush("#8fa1da88"),
        MakeSolidBrush("#ff2f7a2b"),
        MakeSolidBrush("#ff87cd6c"),
        MakeSolidBrush("#ffbae6a3"),
        MakeSolidBrush("#ffa2da89"),
        MakeSolidBrush("#ffdcf7c8"),
        MakeSolidBrush("#ffcbeeb5"),
        MakeSolidBrush("#ffbce7a5"),
        MakeSolidBrush("#ffb9e5a2"));
}
