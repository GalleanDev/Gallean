namespace Gallean.Engine;

// Percent is the chance of an unblocked hit on this unit. Later rolls are
// conditional on reaching that step. Null means the target count isn't known yet.
public sealed record BattleHitChance(
    BattleUnitId TargetId,
    UnitAttackType Type,
    UnitAttackSource Source,
    decimal? Percent,
    UnitWard? Block,
    int CoverPercent,
    bool IsFollowUp)
{
    // When the protector can also be selected at random, Percent is the lower bound.
    public decimal? UpperPercent { get; init; }

    // Rolled damage on a successful first strike, before clipping to remaining HP.
    public DamageRange? Damage { get; init; }

    public sealed record DamageRange(int Minimum, int Maximum);
}
