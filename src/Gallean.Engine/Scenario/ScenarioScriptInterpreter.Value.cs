using System.Collections.Immutable;

namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private closed record Value
    {
        public sealed record Nil : Value;

        public sealed record Boolean(bool IsTrue) : Value;

        public sealed record Number(double Amount) : Value;

        public sealed record Text(string Content) : Value;

        public sealed record Id(string Code) : Value;

        public sealed record List(ImmutableArray<Value> Items) : Value;

        public sealed record Function(Func<ImmutableArray<Value>, Value> Invoke) : Value;

        public sealed record Object(object Target) : Value;
    }
}
