namespace Gallean.Entities;

public static partial class Db
{
    public record GlobalsModifierStacking(
        GlobalsModifierStackingType MaxMovement,
        GlobalsModifierStackingType VisionRadius,
        GlobalsModifierStackingType Hitpoints,
        GlobalsModifierStackingType RegenerationPercent,
        GlobalsModifierStackingType Armor,
        GlobalsModifierStackingType Initiative,
        GlobalsModifierStackingType Damage,
        GlobalsModifierStackingType Accuracy,
        GlobalsModifierStackingType DrainPercent,
        GlobalsModifierStackingType PurchaseDiscountPercent,
        GlobalsModifierStackingType? Heal = null,
        GlobalsModifierStackingType? ExperienceKilled = null,
        GlobalsModifierStackingType? ExperienceNextLevel = null
    );
}
