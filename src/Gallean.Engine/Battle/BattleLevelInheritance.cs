namespace Gallean.Engine;

internal closed record BattleLevelInheritance
{
    public sealed record None : BattleLevelInheritance;

    public sealed record Level : BattleLevelInheritance;

    public sealed record Experience(int Percent, int MaxLevel) : BattleLevelInheritance;
}
