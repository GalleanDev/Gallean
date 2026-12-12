namespace Gallean.Engine;

public sealed partial record ScenarioPopupText
{
    private sealed record Token(TokenType Type, int Start, int End);
}
