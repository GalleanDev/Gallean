namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private readonly record struct Token(TokenType Type, string Text);
}
