namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private sealed class ScriptException(string message) : Exception(message);
}
