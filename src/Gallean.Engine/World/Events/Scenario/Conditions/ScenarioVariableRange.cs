namespace Gallean.Engine;

public sealed record ScenarioVariableRange(
    ScenarioVariableId Variable,
    int Min,
    int Max);
