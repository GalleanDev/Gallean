using System.Collections.Immutable;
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

        return IconMoniker.ModifierLearnAbility;
    }

    public static IconMoniker Resolve(LeaderAbility ability)
    {
        return ability switch
        {
            LeaderAbility.Zealot => IconMoniker.ModifierAbilityZealot,
            LeaderAbility.Incorruptible => IconMoniker.ModifierAbilityIncorruptible,
            LeaderAbility.WeaponMaster => IconMoniker.ModifierAbilityWeaponMaster,
            LeaderAbility.WandScrollUse => IconMoniker.ModifierAbilityWandScrollUse,
            LeaderAbility.WeaponArmorUse => IconMoniker.ModifierAbilityWeaponArmorUse,
            LeaderAbility.BannerUse => IconMoniker.ModifierAbilityBannerUse,
            LeaderAbility.JewelryUse => IconMoniker.ModifierAbilityJewelryUse,
            LeaderAbility.Rod => IconMoniker.ModifierAbilityRod,
            LeaderAbility.OrbUse => IconMoniker.ModifierAbilityOrbUse,
            LeaderAbility.TalismanUse => IconMoniker.ModifierAbilityTalismanUse,
            LeaderAbility.TravelItemUse => IconMoniker.ModifierAbilityTravelItemUse,
            LeaderAbility.CriticalHit => IconMoniker.ModifierAbilityCriticalHit,
            _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, null)
        };
    }

    public static IconMoniker Resolve(UnitMoveAbility ability)
    {
        if (ability.HasFlag(UnitMoveAbility.Flying))
        {
            return IconMoniker.ModifierMoveAbilityFlying;
        }
        else if (ability.HasFlag(UnitMoveAbility.Forest))
        {
            return IconMoniker.ModifierMoveAbilityForest;
        }
        else if (ability.HasFlag(UnitMoveAbility.Water))
        {
            return IconMoniker.ModifierMoveAbilityWater;
        }
        else
        {
            return IconMoniker.ModifierMovement;
        }
    }

    private static IconMoniker ResolveWards(ImmutableArray<UnitWard> wards)
    {
        if (wards is [UnitAttackSourceWard ward])
        {
            return ResolveSourceWard(ward);
        }
        else if (wards.Any(unitWard => unitWard.Category is UnitWardCategory.Always))
        {
            return IconMoniker.ModifierImmunity;
        }
        else
        {
            return IconMoniker.ModifierWard;
        }
    }

    private static IconMoniker ResolveSourceWard(UnitAttackSourceWard ward)
    {
        if (ward.Source == UnitAttackSource.Weapon)
        {
            return IconMoniker.ModifierWardWeapon;
        }
        else if (ward.Source == UnitAttackSource.Mind)
        {
            return IconMoniker.ModifierWardMind;
        }
        else if (ward.Source == UnitAttackSource.Life)
        {
            return IconMoniker.ModifierWardLife;
        }
        else if (ward.Source == UnitAttackSource.Death)
        {
            return IconMoniker.ModifierWardDeath;
        }
        else if (ward.Source == UnitAttackSource.Fire)
        {
            return IconMoniker.ModifierWardFire;
        }
        else if (ward.Source == UnitAttackSource.Water)
        {
            return IconMoniker.ModifierWardWater;
        }
        else if (ward.Source == UnitAttackSource.Earth)
        {
            return IconMoniker.ModifierWardEarth;
        }
        else if (ward.Source == UnitAttackSource.Air)
        {
            return IconMoniker.ModifierWardAir;
        }
        else
        {
            return IconMoniker.ModifierWard;
        }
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
            return Resolve(ability.Value);
        }
        else if (!effects.Wards.IsEmpty)
        {
            return ResolveWards(effects.Wards);
        }
        else if (effects.MoveAbility != UnitMoveAbility.None)
        {
            return Resolve(effects.MoveAbility);
        }
        else if (HasValue(effects.Leadership))
        {
            return IconMoniker.ModifierLeadership;
        }
        else if (HasValue(effects.MaxMovement))
        {
            return IconMoniker.ModifierMovement;
        }
        else if (HasValue(effects.VisionRadius))
        {
            return IconMoniker.ModifierVision;
        }
        else if (HasValue(effects.Negotiate))
        {
            return IconMoniker.ModifierThiefSpy;
        }
        else if (HasValue(effects.Hitpoints) || effects.DrainPercent > 0)
        {
            return IconMoniker.ModifierHitpoint;
        }
        else if (effects.RegenerationPercent > 0)
        {
            return IconMoniker.ModifierHeal;
        }
        else if (HasValue(effects.Armor))
        {
            return IconMoniker.ModifierArmor;
        }
        else if (HasValue(effects.Damage))
        {
            return IconMoniker.ModifierDamage;
        }
        else if (HasValue(effects.Accuracy))
        {
            return IconMoniker.ModifierAccuracy;
        }
        else if (HasValue(effects.Heal))
        {
            return IconMoniker.ModifierHeal;
        }
        else if (HasCriticalHit(effects))
        {
            return IconMoniker.ModifierAbilityCriticalHit;
        }
        else if (HasReduceLevel(effects))
        {
            return IconMoniker.ModifierReduceLevel;
        }
        else if (effects.AttackSource is not null)
        {
            return IconMoniker.ModifierDamage;
        }
        else if (effects.AttackReach is not null)
        {
            return IconMoniker.ModifierTarget;
        }
        else if (effects.AttackDamageRatioPercent is not null ||
                 effects.AttackDamageRatioBonus != 0 ||
                 effects.RepeatAttackDamageRatio)
        {
            return IconMoniker.ModifierDamage;
        }
        else if (effects.AttackIsInfinite is not null ||
                 effects.AttackInfiniteChancePercent != 0 ||
                 effects.AttackLevelBonus != 0 ||
                 effects.AttacksTwice is not null)
        {
            return IconMoniker.ModifierDamage;
        }
        else if (effects.AttackProtectionPercent != 0)
        {
            return IconMoniker.ModifierArmor;
        }
        else if (effects.IgnoreAttackProtection)
        {
            return IconMoniker.ModifierTarget;
        }
        else if (effects.CanBeIntimidated)
        {
            return IconMoniker.ModifierTarget;
        }
        else if (!effects.AttackStatusUnits.IsEmpty ||
                 !effects.ModifierChances.IsEmpty ||
                 !effects.PickModifierIds.IsEmpty ||
                 effects.AttackChancePickPercent != 0 ||
                 effects.AttackWoundChancePickPercent != 0)
        {
            return IconMoniker.ModifierTarget;
        }
        else if (effects.SummonLevelBonus != 0 ||
                 effects.DoppelgangerLevelBonus != 0 ||
                 effects.TransformSelfLevelBonus != 0 ||
                 effects.SummonExperiencePercent != 0 ||
                 effects.DoppelgangerExperiencePercent != 0 ||
                 effects.TransformSelfExperiencePercent != 0)
        {
            return IconMoniker.ModifierExperience;
        }
        else if (effects.WeakenSpellResistancePercent != 0)
        {
            return IconMoniker.ModifierWard;
        }
        else if (effects.BoostSpellStrengthPercent != 0)
        {
            return IconMoniker.ModifierAbilityWandScrollUse;
        }
        else if (!effects.AttackWardModifierIds.IsEmpty || !effects.DowngradedWardSources.IsEmpty)
        {
            return IconMoniker.ModifierWard;
        }
        else if (HasValue(effects.Initiative))
        {
            return IconMoniker.ModifierInitiative;
        }
        else if (HasValue(effects.ExperienceKilled) || HasValue(effects.ExperienceNextLevel) || effects.ExperienceGainedPercent != 0)
        {
            return IconMoniker.ModifierExperience;
        }
        else if (effects.FastRetreat)
        {
            return IconMoniker.ModifierRetreat;
        }
        else if (effects.PurchaseDiscountPercent > 0 || effects.HealDiscountPercent > 0 || effects.ReviveDiscountPercent > 0)
        {
            return IconMoniker.ModifierCoins;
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
            effects.CriticalHitDamagePercent != 0 ||
            effects.CriticalHitAccuracy != 0 ||
            effects.MaxCriticalHitDamagePercent > 0;
    }

    private static bool HasReduceLevel(UnitModifierEffects effects)
    {
        return effects.ReduceLevelExperience > 0 || effects.ReduceLevelCount > 0 || effects.ReduceLevelResistancePercent > 0;
    }
}
