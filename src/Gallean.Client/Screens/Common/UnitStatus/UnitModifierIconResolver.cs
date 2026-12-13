using Gallean.Engine;

namespace Gallean.Client;

internal static class UnitModifierIconResolver
{
    public static IconMoniker Resolve(UnitModifierDefinition modifier)
    {
        LeaderAbility? ability = FindFirstAbility(modifier.Effects.LeaderAbilities);

        if (ability is not null)
        {
            return LeaderAbilityIconResolver.Resolve(ability.Value);
        }
        else if (modifier.Effects.Wards.Any(ward => ward.Category is UnitWardCategory.Always))
        {
            return IconMoniker.Immunity;
        }
        else if (modifier.Effects.Wards.Length > 0)
        {
            return IconMoniker.Ward;
        }
        else if (modifier.Effects.MoveAbility != UnitMoveAbility.None)
        {
            return UnitMoveAbilityIconResolver.Resolve(modifier.Effects.MoveAbility);
        }
        else if (HasValue(modifier.Effects.Leadership))
        {
            return IconMoniker.Leadership;
        }
        else if (HasValue(modifier.Effects.MaxMovement))
        {
            return IconMoniker.Movement;
        }
        else if (HasValue(modifier.Effects.VisionRadius))
        {
            return IconMoniker.Vision;
        }
        else if (HasValue(modifier.Effects.Negotiate))
        {
            return IconMoniker.ThiefSpy;
        }
        else if (HasValue(modifier.Effects.Hitpoints) || modifier.Effects.DrainPercent > 0)
        {
            return IconMoniker.Hitpoint;
        }
        else if (modifier.Effects.RegenerationPercent > 0)
        {
            return IconMoniker.Heal;
        }
        else if (HasValue(modifier.Effects.Armor))
        {
            return IconMoniker.Armor;
        }
        else if (HasValue(modifier.Effects.Damage))
        {
            return IconMoniker.Damage;
        }
        else if (HasValue(modifier.Effects.Accuracy))
        {
            return IconMoniker.Accuracy;
        }
        else if (HasValue(modifier.Effects.Heal))
        {
            return IconMoniker.Heal;
        }
        else if (HasCriticalHit(modifier.Effects))
        {
            return IconMoniker.AbilityCriticalHit;
        }
        else if (HasReduceLevel(modifier.Effects))
        {
            return IconMoniker.ReduceLevel;
        }
        else if (modifier.Effects.AttackSource is not null)
        {
            return IconMoniker.Damage;
        }
        else if (modifier.Effects.AttackReach is not null)
        {
            return IconMoniker.Target;
        }
        else if (modifier.Effects.AttackDamageRatioPercent is not null ||
                 modifier.Effects.AttackDamageRatioBonus != 0 ||
                 modifier.Effects.RepeatAttackDamageRatio)
        {
            return IconMoniker.Damage;
        }
        else if (modifier.Effects.AttackIsInfinite is not null ||
                 modifier.Effects.AttackInfiniteChancePercent != 0 ||
                 modifier.Effects.AttackLevelBonus != 0 ||
                 modifier.Effects.AttacksTwice is not null)
        {
            return IconMoniker.Damage;
        }
        else if (modifier.Effects.AttackProtectionPercent != 0)
        {
            return IconMoniker.Armor;
        }
        else if (modifier.Effects.IgnoreAttackProtection)
        {
            return IconMoniker.Target;
        }
        else if (modifier.Effects.CanBeIntimidated)
        {
            return IconMoniker.Target;
        }
        else if (!modifier.Effects.AttackStatusUnits.IsEmpty ||
                 !modifier.Effects.ModifierChances.IsEmpty ||
                 !modifier.Effects.PickModifierIds.IsEmpty ||
                 modifier.Effects.AttackChancePickPercent != 0 ||
                 modifier.Effects.AttackWoundChancePickPercent != 0)
        {
            return IconMoniker.Target;
        }
        else if (modifier.Effects.SummonLevelBonus != 0 ||
                 modifier.Effects.DoppelgangerLevelBonus != 0 ||
                 modifier.Effects.TransformSelfLevelBonus != 0 ||
                 modifier.Effects.SummonExperiencePercent != 0 ||
                 modifier.Effects.DoppelgangerExperiencePercent != 0 ||
                 modifier.Effects.TransformSelfExperiencePercent != 0)
        {
            return IconMoniker.Experience;
        }
        else if (modifier.Effects.WeakenSpellResistancePercent != 0)
        {
            return IconMoniker.Ward;
        }
        else if (!modifier.Effects.AttackWardModifierIds.IsEmpty)
        {
            return IconMoniker.Ward;
        }
        else if (HasValue(modifier.Effects.Initiative))
        {
            return IconMoniker.Initiative;
        }
        else if (HasValue(modifier.Effects.ExperienceKilled) || HasValue(modifier.Effects.ExperienceNextLevel))
        {
            return IconMoniker.Experience;
        }
        else if (modifier.Effects.FastRetreat)
        {
            return IconMoniker.Retreat;
        }
        else if (modifier.Effects.PurchaseDiscountPercent > 0)
        {
            return IconMoniker.Coins;
        }
        else
        {
            return IconMoniker.LearnAbility;
        }
    }

    private static LeaderAbility? FindFirstAbility(LeaderAbility abilities)
    {
        foreach (LeaderAbility ability in Enum.GetValues<LeaderAbility>())
        {
            if (ability != LeaderAbility.None && abilities.HasFlag(ability))
            {
                return ability;
            }
        }

        return null;
    }

    private static bool HasValue(UnitStatModifier stat)
    {
        return stat.Flat > 0 || stat.Percent > 0 || stat.CompoundPercent > 0;
    }

    private static bool HasCriticalHit(UnitModifierEffects effects)
    {
        return effects.CriticalHit is not null ||
            effects.CriticalHitDamagePercent > 0 ||
            effects.CriticalHitAccuracy > 0 ||
            effects.MaxCriticalHitDamagePercent > 0;
    }

    private static bool HasReduceLevel(UnitModifierEffects effects)
    {
        return effects.ReduceLevelExperience > 0 || effects.ReduceLevelCount > 0 || effects.ReduceLevelResistancePercent > 0;
    }
}
