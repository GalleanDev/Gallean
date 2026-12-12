using System.Collections.Immutable;

namespace Gallean.Engine;

public sealed record UnitModifierEffects(
    UnitMoveAbility MoveAbility,
    UnitStatModifier MaxMovement,
    UnitStatModifier Leadership,
    UnitStatModifier VisionRadius,
    UnitStatModifier Hitpoints,
    int RegenerationPercent,
    UnitStatModifier Armor,
    UnitStatModifier Initiative,
    UnitStatModifier ExperienceKilled,
    UnitStatModifier ExperienceNextLevel,
    UnitStatModifier Damage,
    UnitStatModifier Accuracy,
    UnitStatModifier Heal,
    int DrainPercent,
    UnitCriticalHit? CriticalHit,
    int CriticalHitDamagePercent,
    int CriticalHitAccuracy,
    int ReduceLevelExperience,
    int ReduceLevelCount,
    int ReduceLevelResistancePercent,
    UnitAttackSource? AttackSource,
    UnitAttackReach? AttackReach,
    int? AttackDamageRatioPercent,
    bool? AttackIsInfinite,
    bool? AttacksTwice,
    bool FastRetreat,
    int PurchaseDiscountPercent,
    LeaderAbility LeaderAbilities,
    ImmutableArray<UnitWard> Wards);
