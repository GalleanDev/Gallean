namespace Gallean.Engine;

internal sealed record WorldMovementCosts(
    int Plain,
    int PlainLeaderDead,
    int Road,
    int Forest,
    int ForestLeaderDead,
    int ForestWithAbility,
    int Water,
    int WaterLeaderDead,
    int WaterWithAbility,
    int WaterOnly);
