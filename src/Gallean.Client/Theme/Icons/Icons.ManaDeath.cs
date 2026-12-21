using Avalonia;

namespace Gallean.Client;

internal static partial class Icons
{
    private static readonly IconGeometry ManaDeathIcon = CreateColored(
        viewBox: 100,
        CreateManaShapes(),
        MakeSolidBrush("#ff070509"),
        MakeSolidBrush("#ff120e16"),
        MakeLinearGradientBrush(
            new Point(38.0, 34.0),
            new Point(62.0, 65.0),
            [
                MakeGradientStop("#ff2f253e", 0.0),
                MakeGradientStop("#ff52436a", 0.38),
                MakeGradientStop("#ff2f253e", 0.72),
                MakeGradientStop("#ff120e16", 1.0)
            ]),
        MakeSolidBrush("#ff261e31"),
        MakeSolidBrush("#ff5b4a76"),
        MakeRadialGradientBrush(
            new Point(22.0, 77.0),
            37.0,
            37.0,
            [
                MakeGradientStop("#ff7e6d9a", 0.0),
                MakeGradientStop("#ff695686", 0.4),
                MakeGradientStop("#ff342943", 0.87),
                MakeGradientStop("#ff251c2f", 1.0)
            ]),
        MakeSolidBrush("#94211a2a"),
        MakeSolidBrush("#618878a3"),
        MakeSolidBrush("#ff746291"),
        MakeSolidBrush("#ff9688b1"),
        MakeSolidBrush("#ff20192a"),
        MakeLinearGradientBrush(
            new Point(40.0, 34.0),
            new Point(53.0, 53.0),
            [
                MakeGradientStop("#ff7c6b99", 0.0),
                MakeGradientStop("#ff695686", 0.24),
                MakeGradientStop("#ff443657", 0.66),
                MakeGradientStop("#ff766492", 1.0)
            ]),
        MakeSolidBrush("#709080aa"),
        MakeSolidBrush("#912b2238"),
        MakeSolidBrush("#ff81719d"),
        MakeRadialGradientBrush(
            new Point(43.0, 47.0),
            13.0,
            13.0,
            [
                MakeGradientStop("#8c9c8fb6", 0.0),
                MakeGradientStop("#009283ad", 1.0)
            ]),
        MakeSolidBrush("#ff251d30"),
        MakeRadialGradientBrush(
            new Point(73.0, 24.0),
            26.0,
            26.0,
            [
                MakeGradientStop("#ff786795", 0.0),
                MakeGradientStop("#ff56466e", 0.55),
                MakeGradientStop("#ff2c2239", 1.0)
            ]),
        MakeSolidBrush("#8f8c7da7"),
        MakeSolidBrush("#ff2f253e"),
        MakeSolidBrush("#ff7b6a97"),
        MakeSolidBrush("#ff9d8fb7"),
        MakeSolidBrush("#ff8d7ea8"),
        MakeSolidBrush("#ffb4a8cc"),
        MakeSolidBrush("#ffa89bc1"),
        MakeSolidBrush("#ff9f91b8"),
        MakeSolidBrush("#ff9c8eb6"));
}
