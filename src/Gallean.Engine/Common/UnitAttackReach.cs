namespace Gallean.Engine;

public sealed record UnitAttackReach(bool IsMelee, UnitAttackRange Range, UnitAttackArea Area)
{
    public static UnitAttackReach All { get; } = new(false, UnitAttackRange.Any, new UnitAttackArea.All());
    public static UnitAttackReach Any { get; } = new(false, UnitAttackRange.Any, UnitAttackArea.Target);
    public static UnitAttackReach Adjacent { get; } = new(true, UnitAttackRange.Adjacent, UnitAttackArea.Target);
}
