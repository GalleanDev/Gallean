using Avalonia;

namespace Gallean.Client;

internal static partial class Icons
{
    private static readonly IconGeometry ManaInfernalIcon = CreateColored(
        viewBox: 100,
        CreateManaShapes(),
        MakeSolidBrush("#ff19090b"),
        MakeSolidBrush("#ff3a070a"),
        MakeLinearGradientBrush(
            new Point(38.0, 34.0),
            new Point(62.0, 65.0),
            [
                MakeGradientStop("#ff8e1418", 0.0),
                MakeGradientStop("#ffbd201c", 0.38),
                MakeGradientStop("#ff8e1418", 0.72),
                MakeGradientStop("#ff3a070a", 1.0)
            ]),
        MakeSolidBrush("#ff71101a"),
        MakeSolidBrush("#ffc52b23"),
        MakeRadialGradientBrush(
            new Point(22.0, 77.0),
            37.0,
            37.0,
            [
                MakeGradientStop("#ffef5a41", 0.0),
                MakeGradientStop("#ffd8301f", 0.4),
                MakeGradientStop("#ff961018", 0.87),
                MakeGradientStop("#ff700b12", 1.0)
            ]),
        MakeSolidBrush("#94640b13"),
        MakeSolidBrush("#61fb694a"),
        MakeSolidBrush("#ffeb402d"),
        MakeSolidBrush("#ffff896d"),
        MakeSolidBrush("#ff630810"),
        MakeLinearGradientBrush(
            new Point(40.0, 34.0),
            new Point(53.0, 53.0),
            [
                MakeGradientStop("#ffed5740", 0.0),
                MakeGradientStop("#ffd8301f", 0.24),
                MakeGradientStop("#ffac1117", 0.66),
                MakeGradientStop("#ffeb4631", 1.0)
            ]),
        MakeSolidBrush("#70ff7955"),
        MakeSolidBrush("#91850916"),
        MakeSolidBrush("#fffb5738"),
        MakeRadialGradientBrush(
            new Point(43.0, 47.0),
            13.0,
            13.0,
            [
                MakeGradientStop("#8cff9672", 0.0),
                MakeGradientStop("#00ff805b", 1.0)
            ]),
        MakeSolidBrush("#ff720a13"),
        MakeRadialGradientBrush(
            new Point(73.0, 24.0),
            26.0,
            26.0,
            [
                MakeGradientStop("#ffed4b32", 0.0),
                MakeGradientStop("#ffc2211c", 0.55),
                MakeGradientStop("#ff850e16", 1.0)
            ]),
        MakeSolidBrush("#8fff7251"),
        MakeSolidBrush("#ff8e1418"),
        MakeSolidBrush("#fff24e36"),
        MakeSolidBrush("#ffff9779"),
        MakeSolidBrush("#ffff735d"),
        MakeSolidBrush("#ffffc2b4"),
        MakeSolidBrush("#ffffad92"),
        MakeSolidBrush("#ffff9a7d"),
        MakeSolidBrush("#ffff9579"));
}
