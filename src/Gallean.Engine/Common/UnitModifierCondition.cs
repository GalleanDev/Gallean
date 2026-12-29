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

    public sealed record HasModifier(UnitModifierDefinitionId ModifierId) : UnitModifierCondition;

    public sealed record NoModifier(UnitModifierDefinitionId ModifierId) : UnitModifierCondition;

    public sealed record NoLeaderAbility(LeaderAbility Ability) : UnitModifierCondition;

    public sealed record Armor(ComparisonType Comparison, int Value) : UnitModifierCondition;

    public sealed record Initiative(ComparisonType Comparison, int Value) : UnitModifierCondition;

    public sealed record Damage(ComparisonType Comparison, int Value) : UnitModifierCondition;

    public sealed record Accuracy(ComparisonType Comparison, int Value) : UnitModifierCondition;

    public sealed record Leadership(ComparisonType Comparison, int Value) : UnitModifierCondition;

    public sealed record AttackClass(UnitAttackType Type) : UnitModifierCondition;

    public sealed record AttackReach(UnitAttackReach Reach) : UnitModifierCondition;

    public sealed record AttackSource(UnitAttackSource Source) : UnitModifierCondition;

    public sealed record SecondaryAttackClass(UnitAttackType Type) : UnitModifierCondition;

    public sealed record NoSecondaryAttack : UnitModifierCondition;

    public sealed record BehindFrontLine : UnitModifierCondition;

    public sealed record Transformed : UnitModifierCondition;
}
