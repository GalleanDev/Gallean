namespace Gallean.Engine;

internal static partial class GameTextMarkupDecoder
{
    private sealed record Token(TokenType Type, string Text);
}
