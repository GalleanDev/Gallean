using Avalonia.Media;

namespace Gallean.Client;

internal static partial class Icons
{
    private const string GamepadCircleRimPath = "M 12 1 A 11 11 0 1 0 12 23 A 11 11 0 1 0 12 1 Z";
    private const string GamepadCircleFacePath = "M 12 2.6 A 9.4 9.4 0 1 0 12 21.4 A 9.4 9.4 0 1 0 12 2.6 Z";

    private const string GamepadShoulderRimPath = "M 7 4 H 17 C 20.3 4 23 6.7 23 10 V 17 C 23 18.7 21.7 20 20 20 H 4 C 2.3 20 1 18.7 1 17 V 10 C 1 6.7 3.7 4 7 4 Z";
    private const string GamepadShoulderFacePath = "M 7.2 5.5 H 16.8 C 19.4 5.5 21.5 7.6 21.5 10.2 V 16.5 C 21.5 17.6 20.6 18.5 19.5 18.5 H 4.5 C 3.4 18.5 2.5 17.6 2.5 16.5 V 10.2 C 2.5 7.6 4.6 5.5 7.2 5.5 Z";

    private const string GamepadTriggerRimPath = "M 4 3 H 20 C 21.7 3 23 4.3 23 6 V 16 C 23 19.3 20.3 22 17 22 H 7 C 3.7 22 1 19.3 1 16 V 6 C 1 4.3 2.3 3 4 3 Z";
    private const string GamepadTriggerFacePath = "M 4.5 4.5 H 19.5 C 20.6 4.5 21.5 5.4 21.5 6.5 V 15.8 C 21.5 18.4 19.4 20.5 16.8 20.5 H 7.2 C 4.6 20.5 2.5 18.4 2.5 15.8 V 6.5 C 2.5 5.4 3.4 4.5 4.5 4.5 Z";

    private const string GamepadPillRimPath = "M 7 5 H 17 C 20.3 5 23 7.7 23 11 V 13 C 23 16.3 20.3 19 17 19 H 7 C 3.7 19 1 16.3 1 13 V 11 C 1 7.7 3.7 5 7 5 Z";
    private const string GamepadPillFacePath = "M 7.2 6.5 H 16.8 C 19.4 6.5 21.5 8.6 21.5 11.2 V 12.8 C 21.5 15.4 19.4 17.5 16.8 17.5 H 7.2 C 4.6 17.5 2.5 15.4 2.5 12.8 V 11.2 C 2.5 8.6 4.6 6.5 7.2 6.5 Z";

    private static readonly IImmutableBrush GamepadRimBrush = MakeSolidBrush("#ff6b6052");
    private static readonly IImmutableBrush GamepadFaceBrush = MakeSolidBrush("#ff1d1a17");
    private static readonly IImmutableBrush GamepadLabelBrush = MakeSolidBrush("#ffece3d2");

    private static readonly IconGeometry GamepadAIcon = CreateGamepadFaceIcon(
        "F0 M 10.8 6.4 H 13.2 L 16.9 17.4 H 14.6 L 13.8 14.8 H 10.2 L 9.4 17.4 H 7.1 Z M 12 9.0 L 10.8 12.9 H 13.2 Z",
        "#ff58d66b");

    private static readonly IconGeometry GamepadBIcon = CreateGamepadFaceIcon(
        "F0 M 8.2 6.5 H 12.8 C 14.9 6.5 16.1 7.5 16.1 9.2 C 16.1 10.4 15.4 11.3 14.3 11.7 C 15.7 12.0 16.5 13.0 16.5 14.4 C 16.5 16.3 15.1 17.4 12.9 17.4 H 8.2 Z M 10.4 8.3 V 11.0 H 12.5 C 13.4 11.0 13.9 10.5 13.9 9.65 C 13.9 8.8 13.4 8.3 12.5 8.3 Z M 10.4 12.7 V 15.6 H 12.7 C 13.7 15.6 14.3 15.1 14.3 14.15 C 14.3 13.2 13.7 12.7 12.7 12.7 Z",
        "#fff05a5a");

    private static readonly IconGeometry GamepadXIcon = CreateGamepadFaceIcon(
        "M 7.5 6.6 H 10.0 L 12.0 10.2 L 14.0 6.6 H 16.5 L 13.3 11.9 L 16.7 17.4 H 14.2 L 12.0 13.6 L 9.8 17.4 H 7.3 L 10.7 11.9 Z",
        "#ff4ea6ff");

    private static readonly IconGeometry GamepadYIcon = CreateGamepadFaceIcon(
        "M 7.3 6.6 H 9.8 L 12.0 10.8 L 14.2 6.6 H 16.7 L 13.1 12.9 V 17.4 H 10.9 V 12.9 Z",
        "#fff2c94c");

    private static readonly IconGeometry GamepadCrossIcon = CreateGamepadFaceIcon(
        "M 8.1 6.7 L 12 10.6 L 15.9 6.7 L 17.3 8.1 L 13.4 12 L 17.3 15.9 L 15.9 17.3 L 12 13.4 L 8.1 17.3 L 6.7 15.9 L 10.6 12 L 6.7 8.1 Z",
        "#ff6ba8ff");

    private static readonly IconGeometry GamepadCircleIcon = CreateGamepadFaceIcon(
        "F0 M 12 6.4 A 5.6 5.6 0 1 0 12 17.6 A 5.6 5.6 0 1 0 12 6.4 Z M 12 8.3 A 3.7 3.7 0 1 0 12 15.7 A 3.7 3.7 0 1 0 12 8.3 Z",
        "#ffff6e6e");

    private static readonly IconGeometry GamepadSquareIcon = CreateGamepadFaceIcon(
        "F0 M 7.1 7.1 H 16.9 V 16.9 H 7.1 Z M 9.0 9.0 V 15.0 H 15.0 V 9.0 Z",
        "#ffe67cc8");

    private static readonly IconGeometry GamepadTriangleIcon = CreateGamepadFaceIcon(
        "F0 M 12 6.2 L 17.4 16.0 H 6.6 Z M 12 9.7 L 9.5 14.2 H 14.5 Z",
        "#ff4be0a5");

    private static readonly IconGeometry GamepadL1Icon = CreateGamepadBadgeIcon(
        GamepadShoulderRimPath,
        GamepadShoulderFacePath,
        "M 6.0 8.5 H 7.8 V 14.5 H 11.2 V 16.1 H 6.0 Z M 13.3 10.0 L 15.2 8.5 H 16.8 V 16.1 H 15.0 V 10.6 L 13.3 11.7 Z");

    private static readonly IconGeometry GamepadR1Icon = CreateGamepadBadgeIcon(
        GamepadShoulderRimPath,
        GamepadShoulderFacePath,
        "F0 M 5.5 8.5 H 9.1 C 10.6 8.5 11.5 9.3 11.5 10.7 C 11.5 11.7 11.0 12.5 10.1 12.8 L 11.7 16.1 H 9.8 L 8.4 13.1 H 7.3 V 16.1 H 5.5 Z M 7.3 9.9 V 11.8 H 8.8 C 9.4 11.8 9.8 11.4 9.8 10.85 C 9.8 10.3 9.4 9.9 8.8 9.9 Z M 13.5 10.0 L 15.4 8.5 H 17.0 V 16.1 H 15.2 V 10.6 L 13.5 11.7 Z");

    private static readonly IconGeometry GamepadLBIcon = CreateGamepadBadgeIcon(
        GamepadShoulderRimPath,
        GamepadShoulderFacePath,
        "F0 M 5.4 8.5 H 7.2 V 14.5 H 10.6 V 16.1 H 5.4 Z M 12.0 8.5 H 15.4 C 16.9 8.5 17.8 9.2 17.8 10.4 C 17.8 11.2 17.3 11.8 16.5 12.1 C 17.5 12.4 18.1 13.1 18.1 14.1 C 18.1 15.4 17.1 16.1 15.5 16.1 H 12.0 Z M 13.7 9.8 V 11.6 H 15.2 C 15.8 11.6 16.2 11.2 16.2 10.7 C 16.2 10.1 15.8 9.8 15.2 9.8 Z M 13.7 12.8 V 14.8 H 15.3 C 16.0 14.8 16.4 14.4 16.4 13.8 C 16.4 13.2 16.0 12.8 15.3 12.8 Z");

    private static readonly IconGeometry GamepadRBIcon = CreateGamepadBadgeIcon(
        GamepadShoulderRimPath,
        GamepadShoulderFacePath,
        "F0 M 5.0 8.5 H 8.4 C 9.9 8.5 10.8 9.3 10.8 10.7 C 10.8 11.7 10.3 12.5 9.4 12.8 L 11.0 16.1 H 9.1 L 7.7 13.1 H 6.7 V 16.1 H 5.0 Z M 6.7 9.9 V 11.8 H 8.1 C 8.7 11.8 9.1 11.4 9.1 10.85 C 9.1 10.3 8.7 9.9 8.1 9.9 Z M 12.3 8.5 H 15.7 C 17.2 8.5 18.1 9.2 18.1 10.4 C 18.1 11.2 17.6 11.8 16.8 12.1 C 17.8 12.4 18.4 13.1 18.4 14.1 C 18.4 15.4 17.4 16.1 15.8 16.1 H 12.3 Z M 14.0 9.8 V 11.6 H 15.5 C 16.1 11.6 16.5 11.2 16.5 10.7 C 16.5 10.1 16.1 9.8 15.5 9.8 Z M 14.0 12.8 V 14.8 H 15.6 C 16.3 14.8 16.7 14.4 16.7 13.8 C 16.7 13.2 16.3 12.8 15.6 12.8 Z");

    private static readonly IconGeometry GamepadL2Icon = CreateGamepadBadgeIcon(
        GamepadTriggerRimPath,
        GamepadTriggerFacePath,
        "M 5.6 8.3 H 7.4 V 14.8 H 10.8 V 16.4 H 5.6 Z M 12.0 10.7 C 12.1 9.1 13.4 8.1 15.2 8.1 C 17.0 8.1 18.2 9.1 18.2 10.5 C 18.2 11.6 17.6 12.4 16.1 13.5 L 14.3 14.8 H 18.3 V 16.4 H 11.9 V 15.0 L 14.9 12.6 C 15.9 11.8 16.4 11.2 16.4 10.6 C 16.4 10.0 15.9 9.6 15.1 9.6 C 14.3 9.6 13.8 10.0 13.7 10.9 Z");

    private static readonly IconGeometry GamepadR2Icon = CreateGamepadBadgeIcon(
        GamepadTriggerRimPath,
        GamepadTriggerFacePath,
        "F0 M 5.2 8.3 H 8.6 C 10.1 8.3 11.0 9.1 11.0 10.5 C 11.0 11.5 10.5 12.3 9.6 12.7 L 11.2 16.4 H 9.3 L 7.9 13.1 H 6.9 V 16.4 H 5.2 Z M 6.9 9.7 V 11.7 H 8.3 C 8.9 11.7 9.3 11.3 9.3 10.7 C 9.3 10.1 8.9 9.7 8.3 9.7 Z M 12.3 10.7 C 12.4 9.1 13.7 8.1 15.5 8.1 C 17.3 8.1 18.5 9.1 18.5 10.5 C 18.5 11.6 17.9 12.4 16.4 13.5 L 14.6 14.8 H 18.6 V 16.4 H 12.2 V 15.0 L 15.2 12.6 C 16.2 11.8 16.7 11.2 16.7 10.6 C 16.7 10.0 16.2 9.6 15.4 9.6 C 14.6 9.6 14.1 10.0 14.0 10.9 Z");

    private static readonly IconGeometry GamepadLTIcon = CreateGamepadBadgeIcon(
        GamepadTriggerRimPath,
        GamepadTriggerFacePath,
        "M 5.6 8.3 H 7.4 V 14.8 H 10.9 V 16.4 H 5.6 Z M 11.8 8.3 H 18.4 V 9.9 H 16.0 V 16.4 H 14.2 V 9.9 H 11.8 Z");

    private static readonly IconGeometry GamepadRTIcon = CreateGamepadBadgeIcon(
        GamepadTriggerRimPath,
        GamepadTriggerFacePath,
        "F0 M 5.1 8.3 H 8.6 C 10.1 8.3 11.0 9.1 11.0 10.5 C 11.0 11.5 10.5 12.3 9.6 12.7 L 11.2 16.4 H 9.3 L 7.9 13.1 H 6.8 V 16.4 H 5.1 Z M 6.8 9.7 V 11.7 H 8.3 C 8.9 11.7 9.3 11.3 9.3 10.7 C 9.3 10.1 8.9 9.7 8.3 9.7 Z M 12.0 8.3 H 18.6 V 9.9 H 16.2 V 16.4 H 14.4 V 9.9 H 12.0 Z");

    private static readonly IconGeometry GamepadSelectIcon = CreateGamepadBadgeIcon(
        GamepadPillRimPath,
        GamepadPillFacePath,
        "F0 M 6.5 9.0 H 13.5 V 13.5 H 6.5 Z M 8.0 10.5 V 12.0 H 12.0 V 10.5 Z M 10.5 11.0 H 17.5 V 15.5 H 10.5 Z M 12.0 12.5 V 14.0 H 16.0 V 12.5 Z");

    private static readonly IconGeometry GamepadStartIcon = CreateGamepadBadgeIcon(
        GamepadPillRimPath,
        GamepadPillFacePath,
        "M 7.0 9.2 H 17.0 V 10.6 H 7.0 Z M 7.0 11.3 H 17.0 V 12.7 H 7.0 Z M 7.0 13.4 H 17.0 V 14.8 H 7.0 Z");

    private static readonly IconGeometry GamepadDpadLeftIcon = CreateGamepadBadgeIcon(
        GamepadCircleRimPath,
        GamepadCircleFacePath,
        "M 6.0 12.0 L 12.0 7.2 V 10.2 H 17.6 V 13.8 H 12.0 V 16.8 Z");

    private static readonly IconGeometry GamepadDpadRightIcon = CreateGamepadBadgeIcon(
        GamepadCircleRimPath,
        GamepadCircleFacePath,
        "M 18.0 12.0 L 12.0 7.2 V 10.2 H 6.4 V 13.8 H 12.0 V 16.8 Z");

    private static IconGeometry CreateGamepadFaceIcon(string glyphPath, string glyphColor)
    {
        return CreateColored(
            viewBox: 24,
            [
                Geometry.Parse(GamepadCircleRimPath),
                Geometry.Parse(GamepadCircleFacePath),
                Geometry.Parse(glyphPath)
            ],
            GamepadRimBrush,
            GamepadFaceBrush,
            MakeSolidBrush(glyphColor));
    }

    private static IconGeometry CreateGamepadBadgeIcon(string rimPath, string facePath, string glyphPath)
    {
        return CreateColored(
            viewBox: 24,
            [
                Geometry.Parse(rimPath),
                Geometry.Parse(facePath),
                Geometry.Parse(glyphPath)
            ],
            GamepadRimBrush,
            GamepadFaceBrush,
            GamepadLabelBrush);
    }
}
