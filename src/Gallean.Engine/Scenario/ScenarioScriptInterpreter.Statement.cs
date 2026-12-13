using System.Collections.Immutable;

namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private closed record Statement
    {
        public sealed record Local(ImmutableArray<string> Names, ImmutableArray<Expression> Values) : Statement;

        public sealed record Assign(string Name, Expression Value) : Statement;

        public sealed record AssignMember(Expression Target, Expression Key, Expression Value) : Statement;

        public sealed record Call(Expression.Call Invocation) : Statement;

        public sealed record If(Expression Condition, ImmutableArray<Statement> Then, ImmutableArray<Statement> Otherwise) : Statement;

        public sealed record NumericFor(
            string Name,
            Expression Start,
            Expression Limit,
            Expression Step,
            ImmutableArray<Statement> Body) : Statement;

        public sealed record GenericFor(ImmutableArray<string> Names, Expression Source, ImmutableArray<Statement> Body) : Statement;

        public sealed record Return(Expression? Value) : Statement;

        public sealed record Break : Statement;
    }
}
