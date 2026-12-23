using Avalonia;
using Avalonia.Media;

namespace Gallean.Client;

internal static partial class Icons
{
    private static readonly IconGeometry ModifierAbilityJewelryUseIcon = CreateColored(
        viewBox: 100,
        [
            Geometry.Parse("F0 M 64.8 4.3 C 50.4 5.8 36.1 7.7 21.6 8.5 C 16 8.8 8.3 8.1 5.6 14.1 C 3.6 18.4 7.6 29.5 8.7 33.8 L 12.2 46.4 L 22.1 83.1 C 23 86.4 24 94.1 27.4 95.6 C 29.1 96.3 31.2 96 32.9 95.9 L 78.1 91.6 C 80 91.4 91.4 91 92.5 89.2 L 92.9 85.3 L 94.9 79.9 C 95.3 77.3 92.2 69.3 91.5 66.7 L 78.8 21.4 C 77.9 18.3 75.5 6.1 72.9 4.6 C 70.7 3.3 67.2 4.1 64.8 4.3 Z"),
            Geometry.Parse("F0 M 29.3 91.6 L 92.2 85.4 L 91.7 87.9 L 31.1 93.8 L 29.3 91.6 Z"),
            Geometry.Parse("F0 M 31.1 87.7 L 93.3 81.6 L 91.6 86.3 L 31.1 92.2 L 30.4 91.8 C 28.9 90.5 30.2 88.8 31.1 87.7 Z"),
            Geometry.Parse("F0 M 30.7 89 L 92.8 82.9 L 92.3 84.2 L 29.9 90.7 L 30.7 89 Z"),
            Geometry.Parse("F0 M 3.5 8.6 L 76.1 1.5 L 97.7 81.2 L 32.4 87.6 C 28.8 88 27.7 90 28.9 93.2 L 26.2 92.3 L 3.5 8.6 Z"),
            Geometry.Parse("F0 M 7.4 7.8 L 75.6 1.2 L 96.9 79.7 C 97.1 80.4 95.4 80.6 95.1 80.7 L 28.9 87.1 L 7.4 7.8 Z"),
            Geometry.Parse("F0 M 3.8 9.8 L 13.1 8.9 L 34.2 86.6 C 30 86.8 26.5 87.5 27.9 92.5 L 26 91.5 L 3.8 9.8 Z"),
            Geometry.Parse("F0 M 11 10.3 L 71.1 4.5 C 72.8 4.3 73.8 5.4 74.3 7 L 92.8 75.2 L 93.6 75.1 L 75.1 6.9 C 74.5 4.9 73.1 3.4 70.9 3.7 L 10.8 9.5 L 11 10.3 Z"),
            Geometry.Parse("F0 M 13.2 9.3 L 34.1 86.2 L 34.9 86.1 L 14 9.2 L 13.2 9.3 Z M 35.3 86.1 L 95 80.3 L 94.8 79.5 L 35.1 85.3 L 35.3 86.1 Z"),
            Geometry.Parse("F0 M 14.2 10 L 15.5 10.3 L 34.3 82.6 L 14.2 10 Z M 8.6 12.2 L 19.6 55.7 L 7.8 16.7 C 7.5 15.8 7.2 12.4 8.6 12.2 Z"),
            Geometry.Parse("F0 M 68.6 1.3 C 70.6 1.2 72.9 1.3 74.7 2.6 C 77.9 4.8 80.1 16.5 81.2 20.5 L 94.2 66.6 C 95.1 70 97.7 76.4 97.6 79.6 C 97.5 81.8 96.1 83.5 95.5 85.5 C 95.1 87.2 95.6 88.8 94.7 90.4 C 92.8 93.8 82.4 93.7 78.9 94.1 L 31.4 98.6 C 21.6 99.1 21.1 89.7 19.1 82.4 L 5.9 33.6 C 4.1 27.6 0.5 17.5 3.7 11.7 C 7.1 5.7 14.9 6.4 20.9 5.9 L 36.7 4.7 L 68.6 1.3 Z M 68.6 4.4 C 70 4.3 71.9 4.2 73.1 5.3 C 75.1 7.1 77.8 19.5 78.7 22.7 L 90.7 65.7 L 94.5 79.4 C 94.6 81.3 93 83.1 92.5 84.9 L 92.1 88.7 C 91.4 90.1 79.5 90.9 77.5 91.1 L 31.4 95.5 C 30 95.6 28.2 95.6 27 94.9 C 24.1 93 22.4 82.8 21.5 79.4 L 8.9 33 C 7.5 28.2 3.9 17.9 6.3 13.4 C 9 8.2 17.8 9.2 22.7 8.9 C 38 7.7 53.3 6 68.6 4.4 Z")
        ],
        MakeSolidBrush("#ff28150e"),
        MakeLinearGradientBrush(
            new Point(29.29, 91.55),
            new Point(29.93, 93.92),
            [
                MakeGradientStop("#ffc48248", 0.0),
                MakeGradientStop("#ff75401e", 0.55),
                MakeGradientStop("#ff38190c", 1.0)
            ]),
        MakeLinearGradientBrush(
            new Point(28.98, 87.94),
            new Point(30.15, 92.28),
            [
                MakeGradientStop("#ff735442", 0.0),
                MakeGradientStop("#ffc9aa87", 0.2),
                MakeGradientStop("#ffffebcd", 0.43),
                MakeGradientStop("#ffdbc2a3", 0.72),
                MakeGradientStop("#ff927055", 1.0)
            ]),
        MakeLinearGradientBrush(
            new Point(29.45, 89.11),
            new Point(92.79, 82.91),
            [
                MakeGradientStop("#ff9e613b", 0.0),
                MakeGradientStop("#ffffe4be", 0.2),
                MakeGradientStop("#ffc19564", 0.45),
                MakeGradientStop("#fffff0d9", 0.77),
                MakeGradientStop("#ff967455", 1.0)
            ]),
        MakeSolidBrush("#ff36190b"),
        MakeRadialGradientBrush(
            new Point(44.33, 43.3),
            48.64,
            58.33,
            [
                MakeGradientStop("#ffc27f46", 0.0),
                MakeGradientStop("#ffab6536", 0.42),
                MakeGradientStop("#ff804321", 0.78),
                MakeGradientStop("#ff542917", 1.0)
            ]),
        MakeLinearGradientBrush(
            new Point(3.82, 9.81),
            new Point(13.1, 8.91),
            [
                MakeGradientStop("#ff21120d", 0.0),
                MakeGradientStop("#ff3b1d10", 0.06),
                MakeGradientStop("#ff754022", 0.22),
                MakeGradientStop("#ff95542d", 0.38),
                MakeGradientStop("#ff61331c", 0.55),
                MakeGradientStop("#ff462011", 0.68),
                MakeGradientStop("#ff653117", 0.73),
                MakeGradientStop("#ffac6739", 0.8),
                MakeGradientStop("#ff995528", 1.0)
            ]),
        MakeSolidBrush("#78f7bd77"),
        MakeSolidBrush("#9956250e"),
        MakeSolidBrush("#8ce1a165"),
        MakeSolidBrush("#ff1e140e"));
}
