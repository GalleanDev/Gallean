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

    public sealed record Hitpoints(ComparisonType Comparison, int Value) : UnitModifierCondition;

    public sealed record Level(ComparisonType Comparison, int Value) : UnitModifierCondition;

    public sealed record Size(bool IsLarge) : UnitModifierCondition;

    public sealed record LeaderCategory(UnitLeaderCategory Category) : UnitModifierCondition;

    public sealed record Unit(UnitDefinitionId UnitId) : UnitModifierCondition;

    public sealed record Modifier(UnitModifierDefinitionId ModifierId) : UnitModifierCondition;
}
