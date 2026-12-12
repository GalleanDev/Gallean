namespace Gallean.Client.Texts;

[Flags]
public enum TextStyle
{
    None = 0,
    Highlight = 1 << 0,
    Bold = 1 << 1,
    Italic = 1 << 2,
    Red = 1 << 3,
    Orange = 1 << 4,
    Yellow = 1 << 5,
    Green = 1 << 6,
    Teal = 1 << 7,
    Blue = 1 << 8,
    Purple = 1 << 9
}
