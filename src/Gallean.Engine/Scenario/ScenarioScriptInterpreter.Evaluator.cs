using System.Collections.Immutable;

namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private sealed class Evaluator(Library library)
    {
        private const int StepLimit = 1000000;
        private const int DepthLimit = 100;

        private static readonly Completion Normal = new Completion.Normal();

        private int steps;
        private int depth;

        public Value Run(ImmutableArray<Statement> program)
        {
            Scope globals = new(parent: null);
            globals.Declare("require", new Value.Function(arguments => Require(arguments, globals)));

            Completion completion = ExecuteBlock(program, globals);

            if (completion is Completion.Return result)
            {
                return result.Value;
            }
            else
            {
                return new Value.Nil();
            }
        }

        private static double ToNumber(Value value)
        {
            if (value is Value.Number number)
            {
                return number.Amount;
            }
            else
            {
                throw new ScriptException("Not a number.");
            }
        }

        private static int Compare(Value left, Value right)
        {
            return (left, right) switch
            {
                (Value.Number first, Value.Number second) => first.Amount.CompareTo(second.Amount),
                (Value.Text first, Value.Text second) => string.CompareOrdinal(first.Content, second.Content),
                _ => throw new ScriptException("Not comparable.")
            };
        }

        private static Value GetLength(Value value)
        {
            return value switch
            {
                Value.List list => new Value.Number(list.Items.Length),
                Value.Text text => new Value.Number(text.Content.Length),
                Value.Nil or Value.Boolean or Value.Number or Value.Id or Value.Function or Value.Object =>
                    throw new ScriptException("No length.")
            };
        }

        private static Value GetItem(Value.List list, double number)
        {
            int index = (int)number;

            if (index == number && index >= 1 && index <= list.Items.Length)
            {
                return list.Items[index - 1];
            }
            else
            {
                return new Value.Nil();
            }
        }

        private static Value Operate(string operation, Value left, Value right)
        {
            return operation switch
            {
                "==" => new Value.Boolean(left.Equals(right)),
                "~=" => new Value.Boolean(!left.Equals(right)),
                "<" => new Value.Boolean(Compare(left, right) < 0),
                "<=" => new Value.Boolean(Compare(left, right) <= 0),
                ">" => new Value.Boolean(Compare(left, right) > 0),
                ">=" => new Value.Boolean(Compare(left, right) >= 0),
                "+" => new Value.Number(ToNumber(left) + ToNumber(right)),
                "-" => new Value.Number(ToNumber(left) - ToNumber(right)),
                "*" => new Value.Number(ToNumber(left) * ToNumber(right)),
                "/" => new Value.Number(ToNumber(left) / ToNumber(right)),
                _ => throw new InvalidOperationException($"Unknown binary operator '{operation}'.")
            };
        }

        private Value Require(ImmutableArray<Value> arguments, Scope globals)
        {
            string code = library.GetModuleCode(arguments);
            Lexer lexer = new(code);
            Parser parser = new(lexer.ReadTokens());
            Completion completion = ExecuteBlock(parser.ParseProgram(), new Scope(globals));

            if (completion is Completion.Return result)
            {
                return result.Value;
            }
            else
            {
                return new Value.Boolean(true);
            }
        }

        private void CountStep()
        {
            steps++;

            if (steps > StepLimit)
            {
                throw new ScriptException("Too many steps.");
            }
        }

        private Completion ExecuteBlock(ImmutableArray<Statement> statements, Scope scope)
        {
            foreach (Statement statement in statements)
            {
                Completion completion = Execute(statement, scope);

                if (completion is not Completion.Normal)
                {
                    return completion;
                }
            }

            return Normal;
        }

        private Completion Execute(Statement statement, Scope scope)
        {
            return statement switch
            {
                Statement.Local local => ExecuteLocal(local, scope),
                Statement.Assign assign => ExecuteAssign(assign, scope),
                Statement.AssignMember assign => ExecuteAssignMember(assign, scope),
                Statement.Call call => ExecuteCall(call, scope),
                Statement.If condition => ExecuteIf(condition, scope),
                Statement.NumericFor loop => ExecuteNumericFor(loop, scope),
                Statement.GenericFor loop => ExecuteGenericFor(loop, scope),
                Statement.Return result => ExecuteReturn(result, scope),
                Statement.Break => new Completion.Break()
            };
        }

        private Completion ExecuteLocal(Statement.Local local, Scope scope)
        {
            ImmutableArray<Value> values = EvaluateAll(local.Values, scope);

            for (int i = 0; i < local.Names.Length; i++)
            {
                scope.Declare(local.Names[i], GetOrNil(values, i));
            }

            return Normal;
        }

        private Completion ExecuteAssign(Statement.Assign assign, Scope scope)
        {
            Value value = Evaluate(assign.Value, scope);

            scope.Assign(assign.Name, value);

            return Normal;
        }

        private Completion ExecuteAssignMember(Statement.AssignMember assign, Scope scope)
        {
            Value target = Evaluate(assign.Target, scope);
            Value key = Evaluate(assign.Key, scope);
            Evaluate(assign.Value, scope);

            library.SetMember(target, key);

            return Normal;
        }

        private Completion ExecuteCall(Statement.Call call, Scope scope)
        {
            Evaluate(call.Invocation, scope);

            return Normal;
        }

        private Completion ExecuteIf(Statement.If condition, Scope scope)
        {
            Value value = Evaluate(condition.Condition, scope);

            if (IsTrue(value))
            {
                return ExecuteBlock(condition.Then, new Scope(scope));
            }
            else
            {
                return ExecuteBlock(condition.Otherwise, new Scope(scope));
            }
        }

        private Completion ExecuteNumericFor(Statement.NumericFor loop, Scope scope)
        {
            double start = ToNumber(Evaluate(loop.Start, scope));
            double limit = ToNumber(Evaluate(loop.Limit, scope));
            double step = ToNumber(Evaluate(loop.Step, scope));

            if (step == 0)
            {
                throw new ScriptException("Zero step.");
            }

            for (double index = start; (step > 0 && index <= limit) || (step < 0 && index >= limit); index += step)
            {
                Completion completion = ExecuteIteration(loop.Body, scope, [loop.Name], [new Value.Number(index)]);

                if (completion is Completion.Return)
                {
                    return completion;
                }

                if (completion is Completion.Break)
                {
                    break;
                }
            }

            return Normal;
        }

        private Completion ExecuteGenericFor(Statement.GenericFor loop, Scope scope)
        {
            if (Evaluate(loop.Source, scope) is not Value.List list)
            {
                throw new ScriptException("Not a list.");
            }

            for (int index = 0; index < list.Items.Length; index++)
            {
                Completion completion = ExecuteIteration(loop.Body, scope, loop.Names, [new Value.Number(index + 1), list.Items[index]]);

                if (completion is Completion.Return)
                {
                    return completion;
                }

                if (completion is Completion.Break)
                {
                    break;
                }
            }

            return Normal;
        }

        private Completion ExecuteIteration(
            ImmutableArray<Statement> body,
            Scope scope,
            ImmutableArray<string> names,
            ImmutableArray<Value> values)
        {
            Scope iteration = new(scope);

            CountStep();

            for (int i = 0; i < names.Length; i++)
            {
                iteration.Declare(names[i], GetOrNil(values, i));
            }

            return ExecuteBlock(body, iteration);
        }

        private Completion ExecuteReturn(Statement.Return result, Scope scope)
        {
            if (result.Value is not null)
            {
                return new Completion.Return(Evaluate(result.Value, scope));
            }
            else
            {
                return new Completion.Return(new Value.Nil());
            }
        }

        private ImmutableArray<Value> EvaluateAll(ImmutableArray<Expression> expressions, Scope scope)
        {
            ImmutableArray<Value>.Builder values = ImmutableArray.CreateBuilder<Value>(expressions.Length);

            foreach (Expression expression in expressions)
            {
                values.Add(Evaluate(expression, scope));
            }

            return values.MoveToImmutable();
        }

        private Value Evaluate(Expression expression, Scope scope)
        {
            depth++;

            if (depth > DepthLimit)
            {
                throw new ScriptException("Too deep.");
            }

            Value value = expression switch
            {
                Expression.Constant constant => constant.Value,
                Expression.Name name => EvaluateName(name, scope),
                Expression.Index index => EvaluateIndex(index, scope),
                Expression.Call call => EvaluateCall(call, scope),
                Expression.Function function => new Value.Function(arguments => Invoke(function, scope, arguments)),
                Expression.List list => new Value.List(EvaluateAll(list.Items, scope)),
                Expression.Unary unary => EvaluateUnary(unary, scope),
                Expression.Binary binary => EvaluateBinary(binary, scope)
            };

            depth--;

            return value;
        }

        private Value EvaluateName(Expression.Name name, Scope scope)
        {
            if (scope.TryGet(name.Text, out Value? value))
            {
                return value;
            }
            else
            {
                return library.GetGlobal(name.Text);
            }
        }

        private Value EvaluateIndex(Expression.Index index, Scope scope)
        {
            Value target = Evaluate(index.Target, scope);
            Value key = Evaluate(index.Key, scope);

            return (target, key) switch
            {
                (Value.List list, Value.Number number) => GetItem(list, number.Amount),
                (Value.List, Value.Text) => new Value.Nil(),
                (_, Value.Text name) => library.GetMember(target, name.Content),
                _ => throw new ScriptException("Bad index.")
            };
        }

        private Value EvaluateCall(Expression.Call call, Scope scope)
        {
            if (Evaluate(call.Callee, scope) is not Value.Function function)
            {
                throw new ScriptException("Not a function.");
            }

            ImmutableArray<Value> arguments = EvaluateAll(call.Arguments, scope);

            CountStep();

            return function.Invoke(arguments);
        }

        private Value Invoke(Expression.Function function, Scope closure, ImmutableArray<Value> arguments)
        {
            Scope scope = new(closure);

            for (int i = 0; i < function.Parameters.Length; i++)
            {
                scope.Declare(function.Parameters[i], GetOrNil(arguments, i));
            }

            if (ExecuteBlock(function.Body, scope) is Completion.Return result)
            {
                return result.Value;
            }
            else
            {
                return new Value.Nil();
            }
        }

        private Value EvaluateUnary(Expression.Unary unary, Scope scope)
        {
            Value operand = Evaluate(unary.Operand, scope);

            return unary.Operator switch
            {
                "not" => new Value.Boolean(!IsTrue(operand)),
                "-" => new Value.Number(-ToNumber(operand)),
                "#" => GetLength(operand),
                _ => throw new InvalidOperationException($"Unknown unary operator '{unary.Operator}'.")
            };
        }

        private Value EvaluateBinary(Expression.Binary binary, Scope scope)
        {
            Value left = Evaluate(binary.Left, scope);

            if (binary.Operator == "and")
            {
                if (IsTrue(left))
                {
                    return Evaluate(binary.Right, scope);
                }
                else
                {
                    return left;
                }
            }
            else if (binary.Operator == "or")
            {
                if (IsTrue(left))
                {
                    return left;
                }
                else
                {
                    return Evaluate(binary.Right, scope);
                }
            }
            else
            {
                Value right = Evaluate(binary.Right, scope);

                return Operate(binary.Operator, left, right);
            }
        }
    }
}
