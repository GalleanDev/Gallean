namespace Gallean.Engine;

public sealed record UnitAttackReach(bool IsMelee, UnitAttackArea Area)
{
    public static UnitAttackReach All { get; } = new(false, UnitAttackArea.All);
    public static UnitAttackReach Any { get; } = new(false, UnitAttackArea.Target);
    public static UnitAttackReach Adjacent { get; } = new(true, UnitAttackArea.Target);
}
