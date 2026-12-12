namespace Gallean.Engine;

public closed record UnitModifierCondition
{
    public enum ComparisonType
    {
        Less,
        LessOrEqual,
        Greater,
        GreaterOrEqual
    }

    public sealed record HitpointsPercent(ComparisonType Comparison, int Percent) : UnitModifierCondition;

    public sealed record Level(ComparisonType Comparison, int Value) : UnitModifierCondition;
}
