using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal static partial class ItemStatRowBuilder
{
    public static IEnumerable<StatRowViewModel> Build(ItemDefinition definition, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        if (definition.EquipmentModifierId is { } modifierId)
        {
            UnitModifierDefinition modifier = definitions.GetUnitModifier(modifierId);

            foreach (StatRowViewModel row in BuildModifierRows(modifier, definitions, texts))
            {
                yield return row;
            }
        }

        if (definition.EquipmentAttackId is { } attackId)
        {
            UnitAttackDefinition attack = definitions.GetAttack(attackId);

            foreach (StatRowViewModel row in BuildAttackRows(attack, Tr("Reduced based on the number of targets"), texts))
            {
                yield return row;
            }
        }

        if (definition.Effect is not null)
        {
            Context context = new(definitions, texts);

            foreach (StatRowViewModel row in definition.Effect.Accept(EffectVisitor.Instance, context))
            {
                yield return row;
            }
        }
    }

    private static StatRowViewModel CreateRow(IconMoniker icon, string label)
    {
        return new StatRowViewModel(icon, null, label, new StatValueViewModel(TextSpans.Empty, 0), null, null, null);
    }

    private static StatRowViewModel CreateRow(IconMoniker icon, AssetIconKey? iconKey, string label)
    {
        return new StatRowViewModel(icon, iconKey, label, new StatValueViewModel(TextSpans.Empty, 0), null, null, null);
    }

    private static StatRowViewModel CreateRow(IconMoniker icon, string label, string value)
    {
        return new StatRowViewModel(icon, null, label, new StatValueViewModel(TextSpans.FromText(value), 0), null, null, null);
    }

    private static IEnumerable<StatRowViewModel> BuildAttackRows(UnitAttackDefinition attack, string? accuracyNote, IGameTextProvider texts)
    {
        if (attack.SummonUnitIds.IsEmpty)
        {
            StatValueViewModel targets = new(UnitAttackFormatter.FormatTargets(attack.Reach, texts), 0);
            string? reachName = UnitAttackFormatter.FormatReachName(attack.Reach, texts);

            yield return new StatRowViewModel(IconMoniker.Target, null, Tr("Targets"), targets, null, reachName, null);
            yield return new StatRowViewModel(IconMoniker.Accuracy, null, Tr("Accuracy"), new StatValueViewModel(TextSpans.FromText($"{attack.Accuracy}%"), 0), null, accuracyNote, null);
        }
    }

    private static IEnumerable<StatRowViewModel> BuildModifierRows(UnitModifierDefinition modifier, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        UnitModifierBuilder builder = new();
        builder.Add(modifier);

        foreach (UnitModifierConditionalEffects conditionalEffects in modifier.ConditionalEffects)
        {
            if (conditionalEffects.Conditions.IsEmpty && !conditionalEffects.IsSecondaryAttack && !conditionalEffects.IsWoundScaled)
            {
                builder.Add(modifier with { Effects = conditionalEffects.Effects });
            }
        }

        if (builder.TryBuild(out UnitModifierDefinition? unconditional))
        {
            return BuildEffectRows(unconditional, definitions, texts);
        }
        else
        {
            return [];
        }
    }

    private static IEnumerable<StatRowViewModel> BuildEffectRows(UnitModifierDefinition modifier, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.Hitpoints))
        {
            yield return CreateRow(IconMoniker.Hitpoint, Tr("Hit points"), value);
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.Armor))
        {
            yield return CreateRow(IconMoniker.Armor, Tr("Armor"), value);
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.Damage))
        {
            yield return CreateRow(IconMoniker.Damage, Tr("Damage"), value);
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.Accuracy))
        {
            yield return CreateRow(IconMoniker.Accuracy, Tr("Accuracy"), value);
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.Heal))
        {
            yield return CreateRow(IconMoniker.Heal, Tr("Heal"), value);
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.Initiative))
        {
            yield return CreateRow(IconMoniker.Initiative, Tr("Initiative"), value);
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.ExperienceKilled))
        {
            yield return CreateRow(IconMoniker.Experience, Tr("{0} experience for killing this unit", value));
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.ExperienceNextLevel))
        {
            yield return CreateRow(IconMoniker.Experience, Tr("{0} experience to the next level", value));
        }

        if (modifier.Effects.RegenerationPercent != 0)
        {
            yield return CreateRow(IconMoniker.Heal, Tr("Regeneration"), $"{modifier.Effects.RegenerationPercent:+0;-0}%");
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.Leadership))
        {
            yield return CreateRow(IconMoniker.Leadership, Tr("Leadership"), value);
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.MaxMovement))
        {
            yield return CreateRow(IconMoniker.Movement, Tr("Movement"), value);
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.VisionRadius))
        {
            yield return CreateRow(IconMoniker.Vision, Tr("Vision"), value);
        }

        foreach (string value in UnitModifierFormatter.FormatValues(modifier.Effects.Negotiate))
        {
            yield return CreateRow(IconMoniker.ThiefSpy, Tr("Thief protection"), value);
        }

        string? moveAbility = UnitMoveAbilityFormatter.Format(modifier.Effects.MoveAbility);

        if (moveAbility is not null)
        {
            yield return CreateRow(UnitMoveAbilityIconResolver.Resolve(modifier.Effects.MoveAbility), moveAbility);
        }

        foreach (UnitWard ward in modifier.Effects.Wards)
        {
            UnitWardItemViewModel item = UnitWardItemBuilder.Build(ward, isActive: true, definitions, texts);

            yield return ward.Category switch
            {
                UnitWardCategory.Once => CreateRow(item.Icon, item.IconKey, Tr("Ward against {0}", item.Text)),
                UnitWardCategory.Always => CreateRow(item.Icon, item.IconKey, Tr("Immune to {0}", item.Text))
            };
        }

        foreach (UnitAttackSource source in modifier.Effects.DowngradedWardSources)
        {
            yield return CreateRow(IconMoniker.Ward, Tr("Reduced ward against {0}", UnitAttackFormatter.FormatSource(source, definitions, texts)));
        }

        if (modifier.Effects.DrainPercent != 0)
        {
            yield return CreateRow(IconMoniker.DrainLife, Tr("Drain life {0}%", modifier.Effects.DrainPercent));
        }

        foreach (string criticalHit in UnitModifierFormatter.FormatCriticalHit(modifier.Effects))
        {
            yield return CreateRow(IconMoniker.AbilityCriticalHit, criticalHit);
        }

        foreach (string reduceLevel in UnitModifierFormatter.FormatReduceLevel(modifier.Effects))
        {
            yield return CreateRow(IconMoniker.ReduceLevel, reduceLevel);
        }

        if (modifier.Effects.AttackSource is not null)
        {
            UnitAttackSourceViewModel source = UnitAttackSourceViewModel.Create(modifier.Effects.AttackSource.Value, definitions, texts);

            yield return CreateRow(source.Icon, source.IconKey, Tr("Attack source: {0}", source.Text));
        }

        if (modifier.Effects.AttackConversion is not null)
        {
            IconMoniker icon = GetAttackConversionIcon(modifier.Effects.AttackConversion.Value);

            yield return CreateRow(icon, UnitModifierFormatter.FormatAttackConversion(modifier.Effects.AttackConversion.Value));
        }

        if (modifier.Effects.AttackReach is not null)
        {
            yield return CreateRow(IconMoniker.Target, UnitModifierFormatter.FormatAttackReach(modifier.Effects.AttackReach, texts));
        }

        if (modifier.Effects.AttackDamageRatioPercent is not null)
        {
            yield return CreateRow(IconMoniker.Damage, Tr("Damage to other targets {0}%", modifier.Effects.AttackDamageRatioPercent.Value));
        }

        if (modifier.Effects.AttackDamageRatioBonus != 0)
        {
            yield return CreateRow(IconMoniker.Damage, Tr("{0}% damage to other targets", $"{modifier.Effects.AttackDamageRatioBonus:+0;-0}"));
        }

        if (modifier.Effects.RepeatAttackDamageRatio)
        {
            yield return CreateRow(IconMoniker.Damage, Tr("Damage to other targets changes with each target"));
        }

        if (modifier.Effects.AttackIsInfinite is not null)
        {
            yield return CreateRow(IconMoniker.Damage, UnitModifierFormatter.FormatAttackIsInfinite(modifier.Effects.AttackIsInfinite.Value));
        }

        if (modifier.Effects.AttackInfiniteChancePercent != 0)
        {
            yield return CreateRow(
                IconMoniker.Damage,
                Tr("{0}% chance that the attack effect lasts until the battle ends", $"{modifier.Effects.AttackInfiniteChancePercent:+0;-0}"));
        }

        if (modifier.Effects.AttackLevelBonus != 0)
        {
            yield return CreateRow(IconMoniker.Damage, Tr("{0} to increase and reduce damage level", $"{modifier.Effects.AttackLevelBonus:+0;-0}"));
        }

        if (modifier.Effects.AttacksTwice is not null)
        {
            yield return CreateRow(IconMoniker.Damage, UnitModifierFormatter.FormatAttacksTwice(modifier.Effects.AttacksTwice.Value));
        }

        if (modifier.Effects.AttackProtectionPercent != 0)
        {
            yield return CreateRow(IconMoniker.Armor, Tr("{0}% chance to cover the unit behind", $"{modifier.Effects.AttackProtectionPercent:+0;-0}"));
        }

        if (modifier.Effects.IgnoreAttackProtection)
        {
            yield return CreateRow(IconMoniker.Target, Tr("Attacks ignore cover"));
        }

        if (modifier.Effects.CanBeIntimidated)
        {
            yield return CreateRow(IconMoniker.Target, Tr("Cannot attack while a large unit stands opposite"));
        }

        foreach (UnitAttackStatusUnits statusUnits in modifier.Effects.AttackStatusUnits)
        {
            yield return CreateRow(IconMoniker.Target, UnitModifierFormatter.FormatAttackStatusUnits(statusUnits));
        }

        if (!modifier.Effects.AttackWardModifierIds.IsEmpty)
        {
            yield return CreateRow(IconMoniker.Ward, Tr("Attack grants extra protection"));
        }

        foreach (UnitModifierChance modifierChance in modifier.Effects.ModifierChances)
        {
            yield return CreateRow(IconMoniker.Target, Tr("{0}% chance each turn of an extra effect", $"{modifierChance.Percent:+0;-0}"));
        }

        if (!modifier.Effects.PickModifierIds.IsEmpty)
        {
            yield return CreateRow(IconMoniker.Target, Tr("One of several extra effects each round"));
        }

        if (modifier.Effects.AttackChancePickPercent != 0)
        {
            yield return CreateRow(IconMoniker.Target, Tr("{0}% chance of a random extra target", $"{modifier.Effects.AttackChancePickPercent:+0;-0}"));
        }

        if (modifier.Effects.AttackWoundChancePickPercent != 0)
        {
            yield return CreateRow(
                IconMoniker.Target,
                Tr("{0}% chance of a random extra target per 1% of hit points lost", $"{modifier.Effects.AttackWoundChancePickPercent:+0;-0}"));
        }

        if (modifier.Effects.ExperienceGainedPercent != 0)
        {
            yield return CreateRow(IconMoniker.Experience, Tr("{0}% to experience gained", $"{modifier.Effects.ExperienceGainedPercent:+0;-0}"));
        }

        if (modifier.Effects.SummonLevelBonus != 0)
        {
            yield return CreateRow(IconMoniker.Experience, Tr("{0} to summon level", $"{modifier.Effects.SummonLevelBonus:+0;-0}"));
        }

        if (modifier.Effects.DoppelgangerLevelBonus != 0)
        {
            yield return CreateRow(IconMoniker.Experience, Tr("{0} to doppelganger level", $"{modifier.Effects.DoppelgangerLevelBonus:+0;-0}"));
        }

        if (modifier.Effects.TransformSelfLevelBonus != 0)
        {
            yield return CreateRow(IconMoniker.Experience, Tr("{0} to transform self level", $"{modifier.Effects.TransformSelfLevelBonus:+0;-0}"));
        }

        if (modifier.Effects.SummonExperiencePercent != 0)
        {
            yield return CreateRow(IconMoniker.Experience, Tr("{0}% to summon experience", $"{modifier.Effects.SummonExperiencePercent:+0;-0}"));
        }

        if (modifier.Effects.DoppelgangerExperiencePercent != 0)
        {
            yield return CreateRow(IconMoniker.Experience, Tr("{0}% to doppelganger experience", $"{modifier.Effects.DoppelgangerExperiencePercent:+0;-0}"));
        }

        if (modifier.Effects.TransformSelfExperiencePercent != 0)
        {
            yield return CreateRow(IconMoniker.Experience, Tr("{0}% to transform self experience", $"{modifier.Effects.TransformSelfExperiencePercent:+0;-0}"));
        }

        if (modifier.Effects.WeakenSpellResistancePercent != 0)
        {
            yield return CreateRow(IconMoniker.Ward, Tr("Weaken spell resistance {0}%", modifier.Effects.WeakenSpellResistancePercent));
        }

        if (modifier.Effects.BoostSpellStrengthPercent != 0)
        {
            yield return CreateRow(IconMoniker.AbilityWandScrollUse, Tr("{0}% to the effect of strengthening spells", $"{modifier.Effects.BoostSpellStrengthPercent:+0;-0}"));
        }

        if (modifier.Effects.FastRetreat)
        {
            yield return CreateRow(IconMoniker.Retreat, Tr("Instant retreat"));
        }

        if (modifier.Effects.PurchaseDiscountPercent != 0)
        {
            yield return CreateRow(IconMoniker.Coins, Tr("{0}% lower prices", modifier.Effects.PurchaseDiscountPercent));
        }

        if (modifier.Effects.HealDiscountPercent != 0)
        {
            yield return CreateRow(IconMoniker.Coins, Tr("{0}% lower healing cost", modifier.Effects.HealDiscountPercent));
        }

        if (modifier.Effects.ReviveDiscountPercent != 0)
        {
            yield return CreateRow(IconMoniker.Coins, Tr("{0}% lower resurrection cost", modifier.Effects.ReviveDiscountPercent));
        }

        foreach (LeaderAbility ability in Enum.GetValues<LeaderAbility>())
        {
            if (ability != LeaderAbility.None && modifier.Effects.LeaderAbilities.HasFlag(ability))
            {
                yield return CreateRow(LeaderAbilityIconResolver.Resolve(ability), LeaderAbilityFormatter.FormatName(ability, texts));
            }
        }
    }

    private static IconMoniker GetAttackConversionIcon(UnitAttackConversionType type)
    {
        return type switch
        {
            UnitAttackConversionType.Damage => IconMoniker.Damage,
            UnitAttackConversionType.DrainLife => IconMoniker.DrainLife,
            UnitAttackConversionType.DrainLifeOverflow => IconMoniker.DrainLifeOverflow,
            UnitAttackConversionType.Heal => IconMoniker.Damage,
            UnitAttackConversionType.Curse => IconMoniker.Damage
        };
    }
}
