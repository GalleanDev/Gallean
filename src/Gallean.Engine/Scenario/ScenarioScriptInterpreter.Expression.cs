using System.Collections.Immutable;

namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private closed record Expression
    {
        public sealed record Constant(Value Value) : Expression;

        public sealed record Name(string Text) : Expression;

        public sealed record Index(Expression Target, Expression Key) : Expression;

        public sealed record Call(Expression Callee, ImmutableArray<Expression> Arguments) : Expression;

        public sealed record Function(ImmutableArray<string> Parameters, ImmutableArray<Statement> Body) : Expression;

        public sealed record List(ImmutableArray<Expression> Items) : Expression;

        public sealed record Unary(string Operator, Expression Operand) : Expression;

        public sealed record Binary(string Operator, Expression Left, Expression Right) : Expression;
    }
}
