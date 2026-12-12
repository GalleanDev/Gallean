namespace Gallean.Engine;

internal static partial class GameTextMarkupDecoder
{
    private enum TokenType
    {
        Text,
        Color,
        BackgroundColor,
        HorizontalAlignment,
        VerticalAlignment,
        LineBreak,
        Font,
        TabStop,
        Tab,
        Margin,
        WrapIndent,
        Literal,
        OutlineColor
    }
}
