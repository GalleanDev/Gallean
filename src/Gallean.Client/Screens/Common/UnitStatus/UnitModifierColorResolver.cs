using Avalonia.Media;

namespace Gallean.Client;

internal static class UnitModifierColorResolver
{
    public static Color Resolve(IconMoniker icon)
    {
        return icon switch
        {
            IconMoniker.Hitpoint => Theme.UnitModifier.HitpointColor,
            IconMoniker.Damage => Theme.UnitModifier.DamageColor,
            IconMoniker.AbilityCriticalHit => Theme.UnitModifier.DamageColor,
            IconMoniker.AbilityWeaponMaster => Theme.UnitModifier.DamageColor,
            IconMoniker.Armor => Theme.UnitModifier.ArmorColor,
            IconMoniker.AbilityWeaponArmorUse => Theme.UnitModifier.ArmorColor,
            IconMoniker.Ward => Theme.UnitModifier.WardColor,
            IconMoniker.Immunity => Theme.UnitModifier.WardColor,
            IconMoniker.AbilityIncorruptible => Theme.UnitModifier.WardColor,
            IconMoniker.Leadership => Theme.UnitModifier.LeadershipColor,
            IconMoniker.AbilityBannerUse => Theme.UnitModifier.LeadershipColor,
            IconMoniker.Coins => Theme.UnitModifier.LeadershipColor,
            IconMoniker.Experience => Theme.UnitModifier.LeadershipColor,
            IconMoniker.Heal => Theme.UnitModifier.HealColor,
            IconMoniker.MoveAbilityForest => Theme.UnitModifier.HealColor,
            IconMoniker.Movement => Theme.UnitModifier.MovementColor,
            IconMoniker.MoveAbilityFlying => Theme.UnitModifier.MovementColor,
            IconMoniker.MoveAbilityWater => Theme.UnitModifier.MovementColor,
            IconMoniker.AbilityTravelItemUse => Theme.UnitModifier.MovementColor,
            IconMoniker.Initiative => Theme.UnitModifier.MovementColor,
            IconMoniker.Retreat => Theme.UnitModifier.MovementColor,
            IconMoniker.Vision => Theme.UnitModifier.AccuracyColor,
            IconMoniker.Accuracy => Theme.UnitModifier.AccuracyColor,
            IconMoniker.Target => Theme.UnitModifier.AccuracyColor,
            IconMoniker.ReduceLevel => Theme.UnitModifier.WardColor,
            _ => Theme.UnitModifier.SkillColor
        };
    }
}
