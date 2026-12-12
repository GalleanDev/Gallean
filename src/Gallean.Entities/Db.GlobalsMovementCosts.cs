namespace Gallean.Entities;

public static partial class Db
{
    public record GlobalsMovementCosts(
        int Plain,
        int PlainLeaderDead,
        int Road,
        int Forest,
        int ForestLeaderDead,
        int ForestWithAbility,
        int Water,
        int WaterLeaderDead,
        int WaterWithAbility,
        int WaterOnly
    );
}
