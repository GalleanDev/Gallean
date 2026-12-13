namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private closed record Completion
    {
        public sealed record Normal : Completion;

        public sealed record Break : Completion;

        public sealed record Return(Value Value) : Completion;
    }
}
