namespace Gallean.Engine;

public closed record UnitAttackDamageRatio
{
    public sealed record Additional(int Percent) : UnitAttackDamageRatio;

    public sealed record Repeat(int Percent) : UnitAttackDamageRatio;

    public sealed record Split : UnitAttackDamageRatio;
}
