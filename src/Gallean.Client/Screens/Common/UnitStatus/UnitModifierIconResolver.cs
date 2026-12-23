using Gallean.Engine;

namespace Gallean.Client;

internal static class UnitModifierIconResolver
{
    public static IconMoniker Resolve(UnitModifierDefinition modifier, IGameDefinitionProvider definitions)
    {
        foreach (UnitModifierEffects effects in GetAllEffects(modifier, definitions))
        {
            IconMoniker? icon = FindIcon(effects);

            if (icon is not null)
            {
                return icon.Value;
            }
        }

        return IconMoniker.LearnAbility;
    }

    private static IReadOnlyList<UnitModifierEffects> GetAllEffects(UnitModifierDefinition modifier, IGameDefinitionProvider definitions)
    {
        List<UnitModifierEffects> result = [];

        result.AddRange(GetGroupEffects(modifier, definitions));

        foreach (UnitWorldModifier worldModifier in modifier.WorldModifiers)
        {
            UnitModifierDefinition definition = definitions.GetUnitModifier(worldModifier.ModifierId);

            result.AddRange(GetGroupEffects(definition, definitions));
            result.AddRange(GetEffects(definition));
        }

        result.AddRange(GetEffects(modifier));

        return result;
    }

    private static IReadOnlyList<UnitModifierEffects> GetGroupEffects(UnitModifierDefinition modifier, IGameDefinitionProvider definitions)
    {
        List<UnitModifierEffects> result = [];

        foreach (UnitGroupModifier groupModifier in modifier.GroupModifiers)
        {
            result.AddRange(GetEffects(definitions.GetUnitModifier(groupModifier.ModifierId)));
        }

        return result;
    }

    private static IReadOnlyList<UnitModifierEffects> GetEffects(UnitModifierDefinition modifier)
    {
        List<UnitModifierEffects> result = [modifier.Effects];

        foreach (UnitModifierConditionalEffects conditionalEffects in modifier.ConditionalEffects)
        {
            result.Add(conditionalEffects.Effects);
        }

        return result;
    }

    private static IconMoniker? FindIcon(UnitModifierEffects effects)
    {
        LeaderAbility? ability = FindFirstAbility(effects.LeaderAbilities);

        if (ability is not null)
        {
            return LeaderAbilityIconResolver.Resolve(ability.Value);
        }
        else if (effects.Wards.Any(ward => ward.Category is UnitWardCategory.Always))
        {
            return IconMoniker.Immunity;
        }
        else if (effects.Wards.Length > 0)
        {
            return IconMoniker.Ward;
        }
        else if (effects.MoveAbility != UnitMoveAbility.None)
        {
            return UnitMoveAbilityIconResolver.Resolve(effects.MoveAbility);
        }
        else if (HasValue(effects.Leadership))
        {
            return IconMoniker.Leadership;
        }
        else if (HasValue(effects.MaxMovement))
        {
            return IconMoniker.Movement;
        }
        else if (HasValue(effects.VisionRadius))
        {
            return IconMoniker.Vision;
        }
        else if (HasValue(effects.Negotiate))
        {
            return IconMoniker.ThiefSpy;
        }
        else if (HasValue(effects.Hitpoints) || effects.DrainPercent > 0)
        {
            return IconMoniker.Hitpoint;
        }
        else if (effects.RegenerationPercent > 0)
        {
            return IconMoniker.Heal;
        }
        else if (HasValue(effects.Armor))
        {
            return IconMoniker.Armor;
        }
        else if (HasValue(effects.Damage))
        {
            return IconMoniker.Damage;
        }
        else if (HasValue(effects.Accuracy))
        {
            return IconMoniker.Accuracy;
        }
        else if (HasValue(effects.Heal))
        {
            return IconMoniker.Heal;
        }
        else if (HasCriticalHit(effects))
        {
            return IconMoniker.AbilityCriticalHit;
        }
        else if (HasReduceLevel(effects))
        {
            return IconMoniker.ReduceLevel;
        }
        else if (effects.AttackSource is not null)
        {
            return IconMoniker.Damage;
        }
        else if (effects.AttackReach is not null)
        {
            return IconMoniker.Target;
        }
        else if (effects.AttackDamageRatioPercent is not null ||
                 effects.AttackDamageRatioBonus != 0 ||
                 effects.RepeatAttackDamageRatio)
        {
            return IconMoniker.Damage;
        }
        else if (effects.AttackIsInfinite is not null ||
                 effects.AttackInfiniteChancePercent != 0 ||
                 effects.AttackLevelBonus != 0 ||
                 effects.AttacksTwice is not null)
        {
            return IconMoniker.Damage;
        }
        else if (effects.AttackProtectionPercent != 0)
        {
            return IconMoniker.Armor;
        }
        else if (effects.IgnoreAttackProtection)
        {
            return IconMoniker.Target;
        }
        else if (effects.CanBeIntimidated)
        {
            return IconMoniker.Target;
        }
        else if (!effects.AttackStatusUnits.IsEmpty ||
                 !effects.ModifierChances.IsEmpty ||
                 !effects.PickModifierIds.IsEmpty ||
                 effects.AttackChancePickPercent != 0 ||
                 effects.AttackWoundChancePickPercent != 0)
        {
            return IconMoniker.Target;
        }
        else if (effects.SummonLevelBonus != 0 ||
                 effects.DoppelgangerLevelBonus != 0 ||
                 effects.TransformSelfLevelBonus != 0 ||
                 effects.SummonExperiencePercent != 0 ||
                 effects.DoppelgangerExperiencePercent != 0 ||
                 effects.TransformSelfExperiencePercent != 0)
        {
            return IconMoniker.Experience;
        }
        else if (effects.WeakenSpellResistancePercent != 0)
        {
            return IconMoniker.Ward;
        }
        else if (!effects.AttackWardModifierIds.IsEmpty)
        {
            return IconMoniker.Ward;
        }
        else if (HasValue(effects.Initiative))
        {
            return IconMoniker.Initiative;
        }
        else if (HasValue(effects.ExperienceKilled) || HasValue(effects.ExperienceNextLevel))
        {
            return IconMoniker.Experience;
        }
        else if (effects.FastRetreat)
        {
            return IconMoniker.Retreat;
        }
        else if (effects.PurchaseDiscountPercent > 0)
        {
            return IconMoniker.Coins;
        }
        else
        {
            return null;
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
        return stat != default;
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
