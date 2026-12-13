using System.Collections.Immutable;

namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    public static bool Run(string code, ScenarioEventConditionContext context)
    {
        try
        {
            Lexer lexer = new(code);
            Parser parser = new(lexer.ReadTokens());
            ImmutableArray<Statement> program = parser.ParseProgram();
            Evaluator evaluator = new(new Library(context));
            Value result = evaluator.Run(program);

            return IsTrue(result);
        }
        catch (ScriptException)
        {
            return false;
        }
    }

    private static bool IsTrue(Value value)
    {
        return value is not (Value.Nil or Value.Boolean { IsTrue: false });
    }

    private static Value GetOrNil(ImmutableArray<Value> values, int index)
    {
        return index < values.Length ? values[index] : new Value.Nil();
    }
}
