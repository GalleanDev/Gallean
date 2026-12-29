using System.Diagnostics.CodeAnalysis;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed class UnitModifierBuilder
{
    private UnitModifierDefinition? result;

    public UnitModifierBuilder Add(UnitModifierDefinition modifier)
    {
        if (result is null)
        {
            result = modifier;
        }
        else
        {
            UnitModifierEffects effects = result.Effects;
            UnitModifierEffects other = modifier.Effects;

            result = result with
            {
                Effects = effects with
                {
                    MoveAbility = effects.MoveAbility | other.MoveAbility,
                    RemovedMoveAbility = effects.RemovedMoveAbility | other.RemovedMoveAbility,
                    MaxMovement = Add(effects.MaxMovement, other.MaxMovement),
                    Leadership = Add(effects.Leadership, other.Leadership),
                    VisionRadius = Add(effects.VisionRadius, other.VisionRadius),
                    Negotiate = Add(effects.Negotiate, other.Negotiate),
                    Hitpoints = Add(effects.Hitpoints, other.Hitpoints),
                    RegenerationPercent = effects.RegenerationPercent + other.RegenerationPercent,
                    Armor = Add(effects.Armor, other.Armor),
                    Initiative = Add(effects.Initiative, other.Initiative),
                    ExperienceKilled = Add(effects.ExperienceKilled, other.ExperienceKilled),
                    ExperienceNextLevel = Add(effects.ExperienceNextLevel, other.ExperienceNextLevel),
                    ExperienceGainedPercent = effects.ExperienceGainedPercent + other.ExperienceGainedPercent,
                    Damage = Add(effects.Damage, other.Damage),
                    Accuracy = Add(effects.Accuracy, other.Accuracy),
                    Heal = Add(effects.Heal, other.Heal),
                    DrainPercent = effects.DrainPercent + other.DrainPercent,
                    CriticalHit = other.CriticalHit ?? effects.CriticalHit,
                    CriticalHitDamagePercent = effects.CriticalHitDamagePercent + other.CriticalHitDamagePercent,
                    CriticalHitAccuracy = effects.CriticalHitAccuracy + other.CriticalHitAccuracy,
                    MaxCriticalHitDamagePercent = effects.MaxCriticalHitDamagePercent + other.MaxCriticalHitDamagePercent,
                    ReduceLevelExperience = effects.ReduceLevelExperience + other.ReduceLevelExperience,
                    ReduceLevelCount = effects.ReduceLevelCount + other.ReduceLevelCount,
                    ReduceLevelResistancePercent = effects.ReduceLevelResistancePercent + other.ReduceLevelResistancePercent,
                    AttackId = other.AttackId ?? effects.AttackId,
                    RemoveSecondaryAttack = effects.RemoveSecondaryAttack || other.RemoveSecondaryAttack,
                    AttackType = other.AttackType ?? effects.AttackType,
                    AttackConversion = other.AttackConversion ?? effects.AttackConversion,
                    AttackSource = other.AttackSource ?? effects.AttackSource,
                    AttackReach = other.AttackReach ?? effects.AttackReach,
                    AttackDamageRatioPercent = other.AttackDamageRatioPercent ?? effects.AttackDamageRatioPercent,
                    AttackDamageRatioBonus = effects.AttackDamageRatioBonus + other.AttackDamageRatioBonus,
                    RepeatAttackDamageRatio = effects.RepeatAttackDamageRatio || other.RepeatAttackDamageRatio,
                    AttackIsInfinite = other.AttackIsInfinite ?? effects.AttackIsInfinite,
                    AttackInfiniteChancePercent = effects.AttackInfiniteChancePercent + other.AttackInfiniteChancePercent,
                    AttackLevelBonus = effects.AttackLevelBonus + other.AttackLevelBonus,
                    AttacksTwice = other.AttacksTwice ?? effects.AttacksTwice,
                    AttackProtectionPercent = effects.AttackProtectionPercent + other.AttackProtectionPercent,
                    IgnoreAttackProtection = effects.IgnoreAttackProtection || other.IgnoreAttackProtection,
                    CanBeIntimidated = effects.CanBeIntimidated || other.CanBeIntimidated,
                    AttackStatusUnits = [.. effects.AttackStatusUnits, .. other.AttackStatusUnits],
                    AttackWardModifierIds = [.. effects.AttackWardModifierIds, .. other.AttackWardModifierIds],
                    ModifierChances = [.. effects.ModifierChances, .. other.ModifierChances],
                    PickModifierIds = [.. effects.PickModifierIds, .. other.PickModifierIds],
                    AttackChancePickPercent = effects.AttackChancePickPercent + other.AttackChancePickPercent,
                    AttackWoundChancePickPercent = effects.AttackWoundChancePickPercent + other.AttackWoundChancePickPercent,
                    SummonLevelBonus = effects.SummonLevelBonus + other.SummonLevelBonus,
                    DoppelgangerLevelBonus = effects.DoppelgangerLevelBonus + other.DoppelgangerLevelBonus,
                    TransformSelfLevelBonus = effects.TransformSelfLevelBonus + other.TransformSelfLevelBonus,
                    SummonExperiencePercent = effects.SummonExperiencePercent + other.SummonExperiencePercent,
                    DoppelgangerExperiencePercent = effects.DoppelgangerExperiencePercent + other.DoppelgangerExperiencePercent,
                    TransformSelfExperiencePercent = effects.TransformSelfExperiencePercent + other.TransformSelfExperiencePercent,
                    WeakenSpellResistancePercent = effects.WeakenSpellResistancePercent + other.WeakenSpellResistancePercent,
                    BoostSpellStrengthPercent = effects.BoostSpellStrengthPercent + other.BoostSpellStrengthPercent,
                    FastRetreat = effects.FastRetreat || other.FastRetreat,
                    PurchaseDiscountPercent = effects.PurchaseDiscountPercent + other.PurchaseDiscountPercent,
                    HealDiscountPercent = effects.HealDiscountPercent + other.HealDiscountPercent,
                    ReviveDiscountPercent = effects.ReviveDiscountPercent + other.ReviveDiscountPercent,
                    LeaderAbilities = effects.LeaderAbilities | other.LeaderAbilities,
                    DowngradedWardSources = [.. effects.DowngradedWardSources.Union(other.DowngradedWardSources)],
                    Wards = [.. effects.Wards.Union(other.Wards)]
                }
            };
        }

        return this;
    }

    public UnitModifierBuilder AddRange(IEnumerable<UnitModifierDefinition> modifiers)
    {
        foreach (UnitModifierDefinition modifier in modifiers)
        {
            Add(modifier);
        }

        return this;
    }

    public UnitModifierBuilder AddUnconditional(UnitModifierDefinition modifier)
    {
        foreach (UnitModifierEffects effects in GetUnconditionalEffects(modifier))
        {
            Add(modifier with { Effects = effects });
        }

        return this;
    }

    public UnitModifierDefinition Build()
    {
        if (result is null)
        {
            throw new InvalidOperationException();
        }

        return result;
    }

    public bool TryBuild([NotNullWhen(true)] out UnitModifierDefinition? modifier)
    {
        modifier = result;

        return modifier is not null;
    }

    public static IReadOnlyList<UnitModifierEffects> GetUnconditionalEffects(UnitModifierDefinition modifier)
    {
        List<UnitModifierEffects> result = [modifier.Effects];

        foreach (UnitModifierConditionalEffects conditionalEffects in modifier.ConditionalEffects)
        {
            if (conditionalEffects.Conditions.IsEmpty && !conditionalEffects.IsWoundScaled)
            {
                if (!result.Contains(conditionalEffects.Effects))
                {
                    result.Add(conditionalEffects.Effects);
                }
            }
        }

        return result;
    }

    private static UnitStatModifier Add(UnitStatModifier stat, UnitStatModifier other)
    {
        int compoundPercent = ((100 + stat.CompoundPercent) * (100 + other.CompoundPercent) / 100) - 100;

        return new UnitStatModifier(stat.Flat + other.Flat, stat.Percent + other.Percent, compoundPercent);
    }
}
