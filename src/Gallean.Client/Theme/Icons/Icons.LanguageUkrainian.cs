using Avalonia.Media;

namespace Gallean.Client;

internal static partial class Icons
{
    private static readonly IconGeometry LanguageUkrainianIcon = CreateColored(
        viewBox: 1000,
        [
            Geometry.Parse("F1 M 60 180 C 270 105 430 140 600 170 C 760 200 850 190 940 130 L 940 490 C 850 530 760 535 600 505 C 430 475 270 450 60 540 Z"),
            Geometry.Parse("F1 M 60 540 C 270 450 430 475 600 505 C 760 535 850 530 940 490 L 940 850 C 850 900 760 905 600 865 C 430 825 270 810 60 900 Z")
        ],
        MakeSolidBrush("#ff0057b7"),
        MakeSolidBrush("#ffffd700"));
}
