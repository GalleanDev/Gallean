using Gallean.Engine;

namespace Gallean.Client;

internal static class UnitModifierFormatter
{
    private static readonly GlobalTextId MissingDescriptionTextId = new("x000tg6000");

    public static string FormatSummary(UnitModifierDefinition modifier, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        UnitModifierDefinition unconditional = new UnitModifierBuilder().AddUnconditional(modifier).Build();
        string effects = string.Join(", ", FormatEffects(unconditional, definitions, texts));

        if (effects.Length > 0)
        {
            return effects;
        }
        else
        {
            string? name = FormatName(modifier, texts);
            string description = FormatDescription(modifier, texts) ?? Tr("Special effect");

            return name is not null ? $"{name}: {description}" : description;
        }
    }

    public static string? FormatName(UnitModifierDefinition modifier, IGameTextProvider texts)
    {
        if (modifier.NameTextId is { } nameTextId)
        {
            GlobalText name = texts.GetGlobalText(nameTextId);

            return name.Text;
        }
        else
        {
            return null;
        }
    }

    public static string? FormatDescription(UnitModifierDefinition modifier, IGameTextProvider texts)
    {
        if (modifier.DescriptionTextId != MissingDescriptionTextId)
        {
            GlobalText description = texts.GetGlobalText(modifier.DescriptionTextId);
            string text = description.Text.Trim();
            return text.Length > 0 ? text : null;
        }
        else
        {
            return null;
        }
    }

    public static IEnumerable<string> FormatEffects(UnitModifierDefinition modifier, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        foreach (string value in FormatValues(modifier.Effects.Hitpoints))
        {
            yield return Tr("{0} hit points", value);
        }

        foreach (string value in FormatValues(modifier.Effects.Armor))
        {
            yield return Tr("{0} armor", value);
        }

        foreach (string value in FormatValues(modifier.Effects.Damage))
        {
            yield return Tr("{0} damage", value);
        }

        foreach (string value in FormatValues(modifier.Effects.Accuracy))
        {
            yield return Tr("{0} accuracy", value);
        }

        foreach (string value in FormatValues(modifier.Effects.Heal))
        {
            yield return Tr("{0} healing", value);
        }

        foreach (string value in FormatValues(modifier.Effects.Initiative))
        {
            yield return Tr("{0} initiative", value);
        }

        foreach (string value in FormatValues(modifier.Effects.ExperienceKilled))
        {
            yield return Tr("{0} experience for killing this unit", value);
        }

        foreach (string value in FormatValues(modifier.Effects.ExperienceNextLevel))
        {
            yield return Tr("{0} experience to the next level", value);
        }

        if (modifier.Effects.ExperienceGainedPercent != 0)
        {
            yield return Tr("{0}% to experience gained", $"{modifier.Effects.ExperienceGainedPercent:+0;-0}");
        }

        if (modifier.Effects.RegenerationPercent != 0)
        {
            yield return Tr("{0} regeneration", $"{modifier.Effects.RegenerationPercent:+0;-0}%");
        }

        foreach (string value in FormatValues(modifier.Effects.Leadership))
        {
            yield return Tr("{0} leadership", value);
        }

        foreach (string value in FormatValues(modifier.Effects.MaxMovement))
        {
            yield return Tr("{0} movement", value);
        }

        foreach (string value in FormatValues(modifier.Effects.VisionRadius))
        {
            yield return Tr("{0} vision", value);
        }

        foreach (string value in FormatValues(modifier.Effects.Negotiate))
        {
            yield return Tr("{0} thief protection", value);
        }

        string? moveAbility = UnitMoveAbilityFormatter.Format(modifier.Effects.MoveAbility);

        if (moveAbility is not null)
        {
            yield return moveAbility;
        }

        foreach (UnitWard ward in modifier.Effects.Wards)
        {
            yield return FormatWard(ward, definitions, texts);
        }

        foreach (UnitAttackSource source in modifier.Effects.DowngradedWardSources)
        {
            yield return Tr("Reduced ward against {0}", UnitAttackFormatter.FormatSource(source, definitions, texts));
        }

        if (modifier.Effects.DrainPercent != 0)
        {
            yield return Tr("Drain life {0}%", modifier.Effects.DrainPercent);
        }

        foreach (string criticalHit in FormatCriticalHit(modifier.Effects))
        {
            yield return criticalHit;
        }

        foreach (string reduceLevel in FormatReduceLevel(modifier.Effects))
        {
            yield return reduceLevel;
        }

        if (modifier.Effects.AttackSource is not null)
        {
            string source = UnitAttackFormatter.FormatSource(modifier.Effects.AttackSource.Value, definitions, texts);

            yield return Tr("Attack source: {0}", source);
        }

        if (modifier.Effects.AttackConversion is not null)
        {
            yield return FormatAttackConversion(modifier.Effects.AttackConversion.Value);
        }

        if (modifier.Effects.AttackReach is not null)
        {
            yield return FormatAttackReach(modifier.Effects.AttackReach, texts);
        }

        if (modifier.Effects.AttackDamageRatioPercent is not null)
        {
            yield return Tr("Damage to other targets {0}%", modifier.Effects.AttackDamageRatioPercent.Value);
        }

        if (modifier.Effects.AttackDamageRatioBonus != 0)
        {
            yield return Tr("{0}% damage to other targets", $"{modifier.Effects.AttackDamageRatioBonus:+0;-0}");
        }

        if (modifier.Effects.RepeatAttackDamageRatio)
        {
            yield return Tr("Damage to other targets changes with each target");
        }

        if (modifier.Effects.AttackIsInfinite is not null)
        {
            yield return FormatAttackIsInfinite(modifier.Effects.AttackIsInfinite.Value);
        }

        if (modifier.Effects.AttackInfiniteChancePercent != 0)
        {
            yield return Tr("{0}% chance that the attack effect lasts until the battle ends", $"{modifier.Effects.AttackInfiniteChancePercent:+0;-0}");
        }

        if (modifier.Effects.AttackLevelBonus != 0)
        {
            yield return Tr("{0} to increase and reduce damage level", $"{modifier.Effects.AttackLevelBonus:+0;-0}");
        }

        if (modifier.Effects.AttacksTwice is not null)
        {
            yield return FormatAttacksTwice(modifier.Effects.AttacksTwice.Value);
        }

        if (modifier.Effects.AttackProtectionPercent != 0)
        {
            yield return Tr("{0}% chance to cover the unit behind", $"{modifier.Effects.AttackProtectionPercent:+0;-0}");
        }

        if (modifier.Effects.IgnoreAttackProtection)
        {
            yield return Tr("Attacks ignore cover");
        }

        if (modifier.Effects.CanBeIntimidated)
        {
            yield return Tr("Cannot attack while a large unit stands opposite");
        }

        foreach (UnitAttackStatusUnits statusUnits in modifier.Effects.AttackStatusUnits)
        {
            yield return FormatAttackStatusUnits(statusUnits);
        }

        if (!modifier.Effects.AttackWardModifierIds.IsEmpty)
        {
            yield return Tr("Attack grants extra protection");
        }

        foreach (UnitModifierChance modifierChance in modifier.Effects.ModifierChances)
        {
            yield return Tr("{0}% chance each turn of an extra effect", $"{modifierChance.Percent:+0;-0}");
        }

        if (!modifier.Effects.PickModifierIds.IsEmpty)
        {
            yield return Tr("One of several extra effects each round");
        }

        if (modifier.Effects.AttackChancePickPercent != 0)
        {
            yield return Tr("{0}% chance of a random extra target", $"{modifier.Effects.AttackChancePickPercent:+0;-0}");
        }

        if (modifier.Effects.AttackWoundChancePickPercent != 0)
        {
            yield return Tr("{0}% chance of a random extra target per 1% of hit points lost", $"{modifier.Effects.AttackWoundChancePickPercent:+0;-0}");
        }

        if (modifier.Effects.SummonLevelBonus != 0)
        {
            yield return Tr("{0} to summon level", $"{modifier.Effects.SummonLevelBonus:+0;-0}");
        }

        if (modifier.Effects.DoppelgangerLevelBonus != 0)
        {
            yield return Tr("{0} to doppelganger level", $"{modifier.Effects.DoppelgangerLevelBonus:+0;-0}");
        }

        if (modifier.Effects.TransformSelfLevelBonus != 0)
        {
            yield return Tr("{0} to transform self level", $"{modifier.Effects.TransformSelfLevelBonus:+0;-0}");
        }

        if (modifier.Effects.SummonExperiencePercent != 0)
        {
            yield return Tr("{0}% to summon experience", $"{modifier.Effects.SummonExperiencePercent:+0;-0}");
        }

        if (modifier.Effects.DoppelgangerExperiencePercent != 0)
        {
            yield return Tr("{0}% to doppelganger experience", $"{modifier.Effects.DoppelgangerExperiencePercent:+0;-0}");
        }

        if (modifier.Effects.TransformSelfExperiencePercent != 0)
        {
            yield return Tr("{0}% to transform self experience", $"{modifier.Effects.TransformSelfExperiencePercent:+0;-0}");
        }

        if (modifier.Effects.WeakenSpellResistancePercent != 0)
        {
            yield return Tr("Weaken spell resistance {0}%", modifier.Effects.WeakenSpellResistancePercent);
        }

        if (modifier.Effects.BoostSpellStrengthPercent != 0)
        {
            yield return Tr("{0}% to the effect of strengthening spells", $"{modifier.Effects.BoostSpellStrengthPercent:+0;-0}");
        }

        if (modifier.Effects.FastRetreat)
        {
            yield return Tr("Instant retreat");
        }

        if (modifier.Effects.PurchaseDiscountPercent != 0)
        {
            yield return Tr("{0}% lower prices", modifier.Effects.PurchaseDiscountPercent);
        }

        if (modifier.Effects.HealDiscountPercent != 0)
        {
            yield return Tr("{0}% lower healing cost", modifier.Effects.HealDiscountPercent);
        }

        if (modifier.Effects.ReviveDiscountPercent != 0)
        {
            yield return Tr("{0}% lower resurrection cost", modifier.Effects.ReviveDiscountPercent);
        }

        foreach (string ability in LeaderAbilityFormatter.Format(modifier.Effects.LeaderAbilities, texts))
        {
            yield return ability;
        }
    }

    public static string FormatAttackReach(UnitAttackReach reach, IGameTextProvider texts)
    {
        string? name = UnitAttackFormatter.FormatReachName(reach, texts);

        if (name is not null)
        {
            return Tr("Attack reach: {0}", name);
        }
        else
        {
            TextSpans targets = UnitAttackFormatter.FormatTargets(reach, texts);

            return Tr("Targets: {0}", targets.Text);
        }
    }

    public static string FormatAttackConversion(UnitAttackConversionType conversion)
    {
        return conversion switch
        {
            UnitAttackConversionType.Damage => Tr("Attack type: {0}", UnitAttackFormatter.FormatType(UnitAttackType.Damage)),
            UnitAttackConversionType.DrainLife => Tr("Attack type: {0}", UnitAttackFormatter.FormatType(UnitAttackType.DrainLife)),
            UnitAttackConversionType.DrainLifeOverflow => Tr("Attack type: {0}", UnitAttackFormatter.FormatType(UnitAttackType.DrainLifeOverflow)),
            UnitAttackConversionType.Heal => Tr("Attack type: {0}", UnitAttackFormatter.FormatType(UnitAttackType.Heal)),
            UnitAttackConversionType.Curse => Tr("Attack type: {0}", Tr("Curse"))
        };
    }

    public static string FormatAttackIsInfinite(bool isInfinite)
    {
        if (isInfinite)
        {
            return Tr("Attack effect lasts until the battle ends");
        }
        else
        {
            return Tr("Attack effect is temporary");
        }
    }

    public static string FormatAttacksTwice(bool attacksTwice)
    {
        if (attacksTwice)
        {
            return Tr("Attacks twice");
        }
        else
        {
            return Tr("Attacks once");
        }
    }

    public static string FormatAttackStatusUnits(UnitAttackStatusUnits statusUnits)
    {
        string type = UnitAttackFormatter.FormatType(statusUnits.Type);

        if (statusUnits.ChancePercent >= 100)
        {
            return Tr("Also attacks units affected by {0}", type);
        }
        else
        {
            return Tr("{0}% chance to also attack each unit affected by {1}", statusUnits.ChancePercent, type);
        }
    }

    public static IEnumerable<string> FormatValues(UnitStatModifier stat)
    {
        if (stat.Flat != 0)
        {
            yield return $"{stat.Flat:+0;-0}";
        }

        if (stat.Percent != 0)
        {
            yield return $"{stat.Percent:+0.##;-0.##}%";
        }

        if (stat.CompoundPercent != 0)
        {
            yield return $"×{(100 + stat.CompoundPercent) / 100.0:0.##}";
        }
    }

    public static IEnumerable<string> FormatCriticalHit(UnitModifierEffects effects)
    {
        if (effects.CriticalHit is not null)
        {
            yield return Tr("Critical hit");

            if (effects.CriticalHit.DamagePercent > 0)
            {
                yield return Tr("Critical damage {0}%", effects.CriticalHit.DamagePercent);
            }

            if (effects.CriticalHit.Accuracy > 0)
            {
                yield return Tr("Critical chance {0}%", effects.CriticalHit.Accuracy);
            }
        }

        if (effects.CriticalHitDamagePercent != 0)
        {
            yield return Tr("{0} critical damage", $"{effects.CriticalHitDamagePercent:+0;-0}%");
        }

        if (effects.CriticalHitAccuracy != 0)
        {
            yield return Tr("{0} critical chance", $"{effects.CriticalHitAccuracy:+0;-0}%");
        }

        if (effects.MaxCriticalHitDamagePercent != 0)
        {
            yield return Tr("{0} maximum critical damage", $"{effects.MaxCriticalHitDamagePercent:+0;-0}%");
        }
    }

    public static IEnumerable<string> FormatReduceLevel(UnitModifierEffects effects)
    {
        if (effects.ReduceLevelExperience != 0)
        {
            yield return Tr("{0} reduce level experience", $"{effects.ReduceLevelExperience:+0;-0}");
        }

        if (effects.ReduceLevelCount != 0)
        {
            yield return Tr("{0} to reduce level", $"{effects.ReduceLevelCount:+0;-0}");
        }

        if (effects.ReduceLevelResistancePercent != 0)
        {
            yield return Tr("Reduce level resistance {0}%", effects.ReduceLevelResistancePercent);
        }
    }

    private static string FormatWard(UnitWard ward, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        string name = UnitWardFormatter.FormatName(ward, definitions, texts);

        return ward.Category switch
        {
            UnitWardCategory.Once => Tr("Ward against {0}", name),
            UnitWardCategory.Always => Tr("Immune to {0}", name)
        };
    }
}
