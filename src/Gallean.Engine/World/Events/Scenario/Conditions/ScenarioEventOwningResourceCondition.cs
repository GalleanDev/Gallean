namespace Gallean.Engine;

public sealed record ScenarioEventOwningResourceCondition(WorldResourceSet Resources, bool AtLeast) : ScenarioEventCondition;
