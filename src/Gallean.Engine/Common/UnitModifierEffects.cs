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
    bool FastRetreat,
    int PurchaseDiscountPercent,
    LeaderAbility LeaderAbilities,
    ImmutableArray<UnitWard> Wards);
