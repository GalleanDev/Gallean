namespace Gallean.Engine;

internal closed record LevelInheritance
{
    public sealed record None : LevelInheritance;

    public sealed record Level : LevelInheritance;

    public sealed record Experience(int Percent, int MaxLevel) : LevelInheritance;
}
