namespace Gallean.Engine;

public sealed record ScenarioEventVariableComparisonCondition(
    ScenarioVariableId Variable1,
    ScenarioVariableId Variable2,
    ScenarioVariableComparisonType Comparison) : ScenarioEventCondition;
