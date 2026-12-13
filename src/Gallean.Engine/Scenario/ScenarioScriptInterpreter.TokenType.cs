namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private enum TokenType
    {
        Name,
        Keyword,
        Number,
        Text,
        Symbol,
        End
    }
}
