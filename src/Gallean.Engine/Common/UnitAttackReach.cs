namespace Gallean.Engine;

public sealed record UnitAttackReach(
    bool IsMelee,
    UnitAttackRange Range,
    UnitAttackArea Area,
    GlobalTextId? NameTextId,
    GlobalTextId? TargetsTextId)
{
    public static UnitAttackReach All { get; } = new(false, UnitAttackRange.Any, new UnitAttackArea.All(), null, null);
    public static UnitAttackReach Any { get; } = new(false, UnitAttackRange.Any, UnitAttackArea.Target, null, null);
    public static UnitAttackReach Adjacent { get; } = new(true, UnitAttackRange.Adjacent, UnitAttackArea.Target, null, null);
}
