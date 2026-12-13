using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private sealed class Parser(ImmutableArray<Token> tokens)
    {
        private const int DepthLimit = 200;

        private static readonly ImmutableArray<ImmutableArray<string>> BinaryOperators =
        [
            ["or"],
            ["and"],
            ["<", ">", "<=", ">=", "==", "~="],
            ["+", "-"],
            ["*", "/"]
        ];

        private static readonly ImmutableArray<string> UnaryOperators = ["not", "-", "#"];

        private int position;
        private int depth;

        private Token Current => tokens[position];

        public ImmutableArray<Statement> ParseProgram()
        {
            ImmutableArray<Statement> program = ParseBlock();

            if (Current.Type != TokenType.End)
            {
                throw MakeUnexpectedError();
            }

            return program;
        }

        private ScriptException MakeUnexpectedError()
        {
            return new ScriptException($"Unexpected '{Current.Text}'.");
        }

        private void Enter()
        {
            depth++;

            if (depth > DepthLimit)
            {
                throw new ScriptException("Too deep.");
            }
        }

        private bool Check(string text)
        {
            return Current.Type is TokenType.Keyword or TokenType.Symbol && Current.Text == text;
        }

        private bool TryConsume(string text)
        {
            if (Check(text))
            {
                position++;

                return true;
            }
            else
            {
                return false;
            }
        }

        private bool TryConsumeAny(ImmutableArray<string> texts, [NotNullWhen(true)] out string? consumed)
        {
            foreach (string text in texts)
            {
                if (TryConsume(text))
                {
                    consumed = text;

                    return true;
                }
            }

            consumed = null;

            return false;
        }

        private void Expect(string text)
        {
            if (!TryConsume(text))
            {
                throw MakeUnexpectedError();
            }
        }

        private string ExpectName()
        {
            if (Current.Type != TokenType.Name)
            {
                throw MakeUnexpectedError();
            }

            string name = Current.Text;
            position++;

            return name;
        }

        private bool IsBlockEnd()
        {
            return Current.Type == TokenType.End || Check("end") || Check("else") || Check("elseif");
        }

        private ImmutableArray<Statement> ParseBlock()
        {
            ImmutableArray<Statement>.Builder statements = ImmutableArray.CreateBuilder<Statement>();

            Enter();

            while (!IsBlockEnd())
            {
                statements.Add(ParseStatement());
            }

            depth--;

            return statements.ToImmutable();
        }

        private ImmutableArray<Statement> ParseBody()
        {
            ImmutableArray<Statement> body = ParseBlock();

            Expect("end");

            return body;
        }

        private Statement ParseStatement()
        {
            if (TryConsume("local"))
            {
                return ParseLocal();
            }
            else if (TryConsume("if"))
            {
                return ParseIf();
            }
            else if (TryConsume("for"))
            {
                return ParseFor();
            }
            else if (TryConsume("function"))
            {
                return ParseFunction();
            }
            else if (TryConsume("return"))
            {
                return ParseReturn();
            }
            else if (TryConsume("break"))
            {
                return new Statement.Break();
            }
            else
            {
                return ParseAssignOrCall();
            }
        }

        private Statement.Local ParseLocal()
        {
            ImmutableArray<string> names = ParseNames();
            ImmutableArray<Expression> values = [];

            if (TryConsume("="))
            {
                values = ParseExpressions();
            }

            return new Statement.Local(names, values);
        }

        private Statement.If ParseIf()
        {
            Expression condition = ParseExpression();

            Expect("then");

            ImmutableArray<Statement> then = ParseBlock();
            ImmutableArray<Statement> otherwise;

            if (TryConsume("elseif"))
            {
                otherwise = [ParseIf()];
            }
            else if (TryConsume("else"))
            {
                otherwise = ParseBody();
            }
            else
            {
                Expect("end");

                otherwise = [];
            }

            return new Statement.If(condition, then, otherwise);
        }

        private Statement ParseFor()
        {
            ImmutableArray<string> names = ParseNames();

            if (names.Length == 1 && TryConsume("="))
            {
                Expression start = ParseExpression();

                Expect(",");

                Expression limit = ParseExpression();
                Expression step = new Expression.Constant(new Value.Number(1));

                if (TryConsume(","))
                {
                    step = ParseExpression();
                }

                Expect("do");

                return new Statement.NumericFor(names[0], start, limit, step, ParseBody());
            }
            else
            {
                Expect("in");

                Expression source = ParseExpression();

                Expect("do");

                return new Statement.GenericFor(names, source, ParseBody());
            }
        }

        private Statement.Assign ParseFunction()
        {
            string name = ExpectName();
            ImmutableArray<string> parameters = [];

            Expect("(");

            if (!Check(")"))
            {
                parameters = ParseNames();
            }

            Expect(")");

            return new Statement.Assign(name, new Expression.Function(parameters, ParseBody()));
        }

        private Statement.Return ParseReturn()
        {
            Expression? value = null;

            if (!IsBlockEnd())
            {
                value = ParseExpression();
            }

            if (!IsBlockEnd())
            {
                throw MakeUnexpectedError();
            }

            return new Statement.Return(value);
        }

        private Statement ParseAssignOrCall()
        {
            Expression expression = ParseSuffixed();

            if (expression is Expression.Name name && TryConsume("="))
            {
                return new Statement.Assign(name.Text, ParseExpression());
            }
            else if (expression is Expression.Index index && TryConsume("="))
            {
                return new Statement.AssignMember(index.Target, index.Key, ParseExpression());
            }
            else if (expression is Expression.Call call)
            {
                return new Statement.Call(call);
            }
            else
            {
                throw MakeUnexpectedError();
            }
        }

        private ImmutableArray<string> ParseNames()
        {
            ImmutableArray<string>.Builder names = ImmutableArray.CreateBuilder<string>();

            names.Add(ExpectName());

            while (TryConsume(","))
            {
                names.Add(ExpectName());
            }

            return names.ToImmutable();
        }

        private ImmutableArray<Expression> ParseExpressions()
        {
            ImmutableArray<Expression>.Builder expressions = ImmutableArray.CreateBuilder<Expression>();

            expressions.Add(ParseExpression());

            while (TryConsume(","))
            {
                expressions.Add(ParseExpression());
            }

            return expressions.ToImmutable();
        }

        private ImmutableArray<Expression> ParseExpressionsUntil(string close)
        {
            ImmutableArray<Expression> expressions = [];

            if (!Check(close))
            {
                expressions = ParseExpressions();
            }

            Expect(close);

            return expressions;
        }

        private Expression ParseExpression()
        {
            return ParseBinary(level: 0);
        }

        private Expression ParseBinary(int level)
        {
            if (level < BinaryOperators.Length)
            {
                Expression left = ParseBinary(level + 1);

                while (TryConsumeAny(BinaryOperators[level], out string? operation))
                {
                    Expression right = ParseBinary(level + 1);
                    left = new Expression.Binary(operation, left, right);
                }

                return left;
            }
            else
            {
                return ParseUnary();
            }
        }

        private Expression ParseUnary()
        {
            Expression expression;

            Enter();

            if (TryConsumeAny(UnaryOperators, out string? operation))
            {
                expression = new Expression.Unary(operation, ParseUnary());
            }
            else
            {
                expression = ParseSuffixed();
            }

            depth--;

            return expression;
        }

        private Expression ParseSuffixed()
        {
            Expression expression = ParsePrimary();
            bool suffixed = true;

            while (suffixed)
            {
                if (TryConsume("."))
                {
                    expression = new Expression.Index(expression, MakeText(ExpectName()));
                }
                else if (TryConsume("["))
                {
                    Expression key = ParseExpression();

                    Expect("]");

                    expression = new Expression.Index(expression, key);
                }
                else if (TryConsume(":"))
                {
                    Expression.Index method = new(expression, MakeText(ExpectName()));

                    Expect("(");

                    expression = new Expression.Call(method, ParseExpressionsUntil(")"));
                }
                else if (TryConsume("("))
                {
                    expression = new Expression.Call(expression, ParseExpressionsUntil(")"));
                }
                else
                {
                    suffixed = false;
                }
            }

            return expression;
        }

        private Expression ParsePrimary()
        {
            Token token = Current;

            if (token.Type == TokenType.Name)
            {
                position++;

                return new Expression.Name(token.Text);
            }
            else if (token.Type == TokenType.Number)
            {
                position++;

                return new Expression.Constant(new Value.Number(double.Parse(token.Text, CultureInfo.InvariantCulture)));
            }
            else if (token.Type == TokenType.Text)
            {
                position++;

                return MakeText(token.Text);
            }
            else if (TryConsume("nil"))
            {
                return new Expression.Constant(new Value.Nil());
            }
            else if (TryConsume("true"))
            {
                return new Expression.Constant(new Value.Boolean(true));
            }
            else if (TryConsume("false"))
            {
                return new Expression.Constant(new Value.Boolean(false));
            }
            else if (TryConsume("("))
            {
                Expression expression = ParseExpression();

                Expect(")");

                return expression;
            }
            else if (TryConsume("{"))
            {
                return new Expression.List(ParseExpressionsUntil("}"));
            }
            else
            {
                throw MakeUnexpectedError();
            }
        }

        private static Expression.Constant MakeText(string text)
        {
            return new Expression.Constant(new Value.Text(text));
        }
    }
}
