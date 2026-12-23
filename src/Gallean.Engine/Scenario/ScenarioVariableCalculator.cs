namespace Gallean.Engine;

internal static class ScenarioVariableCalculator
{
    public static int GetValue(ScenarioVariableId variable, WorldState state, IGameScenarioProvider scenario)
    {
        if (state.ScenarioState.Variables.TryGetValue(variable, out int value))
        {
            return value;
        }
        else
        {
            return scenario.GetVariable(variable).InitialValue;
        }
    }

    public static int? FindValue(string name, WorldState state, IGameScenarioProvider scenario)
    {
        if (scenario.TryGetVariable(name, out ScenarioVariableDefinition? variable))
        {
            return GetValue(variable.Id, state, scenario);
        }
        else
        {
            return null;
        }
    }

    public static int? FindRaceValue(WorldRace race, string name, WorldState state, IGameScenarioProvider scenario)
    {
        if (scenario.TryGetRaceVariable(race, name, out ScenarioVariableDefinition? variable))
        {
            return GetValue(variable.Id, state, scenario);
        }
        else
        {
            return null;
        }
    }

    public static bool IsInRange(
        ScenarioEventVariableInRangeCondition condition,
        WorldState state,
        IGameScenarioProvider scenario)
    {
        bool first = IsInRange(condition.Range, state, scenario);

        if (condition.Second is null)
        {
            return first;
        }

        bool second = IsInRange(condition.Second.Range, state, scenario);

        return condition.Second.Operator switch
        {
            ScenarioVariableOperator.And => first && second,
            ScenarioVariableOperator.Or => first || second
        };
    }

    public static bool Compare(
        ScenarioEventVariableComparisonCondition condition,
        WorldState state,
        IGameScenarioProvider scenario)
    {
        int value1 = GetValue(condition.Variable1, state, scenario);
        int value2 = GetValue(condition.Variable2, state, scenario);

        return condition.Comparison switch
        {
            ScenarioVariableComparisonType.Equal => value1 == value2,
            ScenarioVariableComparisonType.NotEqual => value1 != value2,
            ScenarioVariableComparisonType.Greater => value1 > value2,
            ScenarioVariableComparisonType.GreaterOrEqual => value1 >= value2,
            ScenarioVariableComparisonType.Less => value1 < value2,
            ScenarioVariableComparisonType.LessOrEqual => value1 <= value2
        };
    }

    public static int Modify(int value, ScenarioVariableOperation operation, int operand)
    {
        return operation switch
        {
            ScenarioVariableOperation.Add => value + operand,
            ScenarioVariableOperation.Subtract => value - operand,
            ScenarioVariableOperation.Multiply => value * operand,
            ScenarioVariableOperation.Divide => value / operand,
            ScenarioVariableOperation.Replace => operand
        };
    }

    private static bool IsInRange(ScenarioVariableRange range, WorldState state, IGameScenarioProvider scenario)
    {
        int value = GetValue(range.Variable, state, scenario);

        return value >= range.Min && value <= range.Max;
    }
}
