using Avalonia;
using Avalonia.Media;

namespace Gallean.Client;

internal static partial class Icons
{
    private static readonly Geometry[] GoldShapes =
    [
        Geometry.Parse(
            "F1 M 34 41 C 33 32 39 23 48 18 Q 53 15 61 15 L 67 14.7 C 78 16 88 22 91 32 L 92 40 Q 93 52 82 60 C 77 " +
            "64 68 67 60 66 L 51 64 Q 33 57 34 41 Z"),
        Geometry.Parse(
            "F1 M 37 38 C 39 26 50 18 64 18 Q 79 18 87 31 L 89 39 C 90 53 76 64 61 63 Q 41 61 37 46 Z"),
        Geometry.Parse(
            "F1 M 37 37 Q 39 27 49 21 L 56 18.5 Q 71 15 81 24 C 86 28 89 35 87 42 Q 85 52 73 57 C 62 62 47 58 40 " +
            "49 Q 36 44 37 37 Z"),
        Geometry.Parse(
            "F1 M 41 35 C 45 23 60 19 70 22 Q 86 27 84 41 C 82 52 67 58 55 54 Q 37 49 41 35 Z"),
        Geometry.Parse(
            "F1 M 42 37 Q 44 27 55 24 L 64 22.8 C 75 23 83 30 83 39 Q 82 49 71 53 C 56 58 40 49 42 37 Z"),
        Geometry.Parse(
            "F1 M 38 36 Q 43 19 61 18 L 67 18.5 Q 58 19 54 22 Q 45 24 38 36 Z"),
        Geometry.Parse(
            "F1 M 46 33 Q 51 23 65 24 L 71 26 Q 61 25 57 30 L 52 30 Z"),
        Geometry.Parse(
            "F1 M 58 32 Q 64 25 73 32 L 76 37 Q 70 29 63 32 L 59 35 Z"),
        Geometry.Parse(
            "F1 M 62 35 Q 69 31 73 37 Q 68 34 65 38 Z"),
        Geometry.Parse(
            "F1 M 73 47 Q 80 41 79 34 Q 83 44 73 47 Z"),
        Geometry.Parse(
            "F1 M 82 27 Q 89 34 86 42 L 85 35 Z"),
        Geometry.Parse(
            "F1 M 79 54 L 85 48 L 83 53 L 78 57 Z"),
        Geometry.Parse(
            "F1 M 39 33 Q 53 27 65 39 Q 73 47 72 61 L 65 62 L 43 47 Z"),
        Geometry.Parse(
            "F1 M 8 59 Q 8 47 18 39 L 23 36 C 28 32 40 31 47 33 Q 61 36 66 48 L 68 55 Q 70 69 59 78 L 52 82 C 43 " +
            "87 29 86 20 81 L 14 76 Q 8 70 8 59 Z"),
        Geometry.Parse(
            "F1 M 11 56 Q 16 36 38 36 C 55 36 65 46 65 59 L 64 65 Q 62 73 50 79 C 42 83 30 83 22 78 Q 10 71 11 56 " +
            "Z"),
        Geometry.Parse(
            "F1 M 14 67 Q 21 78 35 80 L 31 81 Q 18 78 14 67 Z"),
        Geometry.Parse(
            "F1 M 11 56 Q 12 46 23 39 L 31 36 Q 46 33 57 43 L 61 48 Q 67 59 58 69 C 51 77 38 80 27 76 L 20 73 Q 10 " +
            "66 11 56 Z"),
        Geometry.Parse(
            "F1 M 15 56 C 17 43 31 38 41 39 Q 58 41 60 55 C 61 65 49 74 38 74 C 24 74 14 66 15 56 Z"),
        Geometry.Parse(
            "F1 M 16 57 Q 17 47 30 42 L 37 41 C 50 40 60 49 59 58 Q 58 69 42 73 L 33 73 Q 16 70 16 57 Z"),
        Geometry.Parse(
            "F1 M 12 55 Q 14 44 27 38 L 35 36 Q 28 39 25 42 L 21 43 Z"),
        Geometry.Parse(
            "F1 M 18 55 Q 22 44 36 42 L 43 43 Q 35 44 31 48 L 25 49 Z"),
        Geometry.Parse(
            "F1 M 20 61 Q 23 52 39 47 L 45 48 Q 38 49 34 54 L 27 55 Z"),
        Geometry.Parse(
            "F1 M 23 59 Q 23 51 34 48 L 36 49 Q 28 52 26 59 L 27 63 Z"),
        Geometry.Parse(
            "F1 M 40 48 Q 52 48 52 57 L 50 60 Q 51 53 43 51 Z"),
        Geometry.Parse(
            "F1 M 31 58 Q 34 51 44 53 L 46 56 Q 38 53 31 58 Z"),
        Geometry.Parse(
            "F1 M 29 61 Q 36 66 46 60 Q 39 69 29 61 Z"),
        Geometry.Parse(
            "F1 M 29 66 Q 40 70 51 61 Q 44 72 32 69 Z"),
        Geometry.Parse(
            "F1 M 15 62 Q 19 72 35 75 L 28 75 Q 17 72 15 62 Z"),
        Geometry.Parse(
            "F1 M 49 73 Q 58 67 60 61 L 59 66 Q 55 72 49 73 Z")
    ];

    private static readonly IconGeometry GoldIcon = CreateColored(
        viewBox: 100,
        GoldShapes,
        MakeSolidBrush("#ff2e1a08"),
        MakeLinearGradientBrush(
            new Point(36.0, 36.0),
            new Point(89.0, 49.0),
            [
                MakeGradientStop("#ff573210", 0.0),
                MakeGradientStop("#ff6b4518", 0.62),
                MakeGradientStop("#ffac7c3b", 0.84),
                MakeGradientStop("#ff593414", 1.0)
            ]),
        MakeLinearGradientBrush(
            new Point(50.0, 18.0),
            new Point(74.0, 59.0),
            [
                MakeGradientStop("#fff1dfae", 0.0),
                MakeGradientStop("#ffc9a25e", 0.28),
                MakeGradientStop("#ff93652d", 0.68),
                MakeGradientStop("#ffc09956", 1.0)
            ]),
        MakeSolidBrush("#ff785023"),
        MakeRadialGradientBrush(
            new Point(55.0, 28.0),
            32.0,
            32.0,
            [
                MakeGradientStop("#ffe9d29b", 0.0),
                MakeGradientStop("#ffc9a25e", 0.43),
                MakeGradientStop("#ffa97c3a", 0.81),
                MakeGradientStop("#ff80511e", 1.0)
            ]),
        MakeSolidBrush("#fff1dfae"),
        MakeSolidBrush("#9ef1dfae"),
        MakeSolidBrush("#576b4518"),
        MakeSolidBrush("#73f1dfae"),
        MakeSolidBrush("#6174491c"),
        MakeSolidBrush("#94edd49c"),
        MakeSolidBrush("#7ae0b878"),
        MakeSolidBrush("#8c4a290e"),
        MakeSolidBrush("#ff2e1a08"),
        MakeLinearGradientBrush(
            new Point(11.0, 69.0),
            new Point(63.0, 71.0),
            [
                MakeGradientStop("#ff805022", 0.0),
                MakeGradientStop("#ffc09855", 0.24),
                MakeGradientStop("#ff91622c", 0.48),
                MakeGradientStop("#ff6b4518", 0.88),
                MakeGradientStop("#ff492a0d", 1.0)
            ]),
        MakeSolidBrush("#8fe5be78"),
        MakeLinearGradientBrush(
            new Point(26.0, 36.0),
            new Point(47.0, 79.0),
            [
                MakeGradientStop("#ffdac084", 0.0),
                MakeGradientStop("#fff1dfae", 0.19),
                MakeGradientStop("#ffc9a25e", 0.44),
                MakeGradientStop("#ff97662d", 0.8),
                MakeGradientStop("#ffc39855", 1.0)
            ]),
        MakeSolidBrush("#ff815626"),
        MakeRadialGradientBrush(
            new Point(30.0, 46.0),
            37.0,
            37.0,
            [
                MakeGradientStop("#ffedd59c", 0.0),
                MakeGradientStop("#ffd1ac67", 0.42),
                MakeGradientStop("#ffb2803e", 0.76),
                MakeGradientStop("#ff855322", 1.0)
            ]),
        MakeSolidBrush("#fff1dfae"),
        MakeSolidBrush("#b0f1dfae"),
        MakeSolidBrush("#52f5deb1"),
        MakeSolidBrush("#5275451b"),
        MakeSolidBrush("#5985531e"),
        MakeSolidBrush("#6ef1dfae"),
        MakeSolidBrush("#5987521d"),
        MakeSolidBrush("#63e3bc78"),
        MakeSolidBrush("#75f1dfae"),
        MakeSolidBrush("#96eac887"));
}
