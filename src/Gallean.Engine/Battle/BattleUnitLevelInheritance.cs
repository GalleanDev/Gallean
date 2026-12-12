namespace Gallean.Engine;

internal closed record BattleUnitLevelInheritance
{
    public sealed record None : BattleUnitLevelInheritance;

    public sealed record Level : BattleUnitLevelInheritance;

    public sealed record Experience(int Percent, int MaxLevel) : BattleUnitLevelInheritance;

    public sealed record ScaledExperience(
        int Percent,
        int MaxLevel,
        int NextLevelOffset,
        int NextLevelDivisor) : BattleUnitLevelInheritance;
}
