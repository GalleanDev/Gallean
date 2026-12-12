namespace Gallean.Engine;

internal sealed record UnitModifierStacking(
    UnitModifierStackingType MaxMovement,
    UnitModifierStackingType VisionRadius,
    UnitModifierStackingType Hitpoints,
    UnitModifierStackingType RegenerationPercent,
    UnitModifierStackingType Armor,
    UnitModifierStackingType Initiative,
    UnitModifierStackingType ExperienceKilled,
    UnitModifierStackingType ExperienceNextLevel,
    UnitModifierStackingType Damage,
    UnitModifierStackingType Accuracy,
    UnitModifierStackingType Heal,
    UnitModifierStackingType DrainPercent,
    UnitModifierStackingType PurchaseDiscountPercent);
