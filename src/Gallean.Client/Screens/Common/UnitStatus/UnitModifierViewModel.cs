using Avalonia.Media;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record UnitModifierViewModel(string Effects, TextSpans? Duration, UnitModifierCategory Category, UnitModifierType Type)
{
    public Color Color => Type switch
    {
        UnitModifierType.Boost => Theme.Battle.StatusEffect.BoostModifierColor,
        UnitModifierType.Weaken => Theme.Battle.StatusEffect.WeakenModifierColor
    };

    public static IReadOnlyList<UnitModifierViewModel> CreateAll(WorldUnit unit, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        List<UnitModifierViewModel> result = [];

        foreach (UnitModifier modifier in unit.Modifiers)
        {
            if (modifier.RemainingTurns is { } remainingTurns)
            {
                result.Add(Create(
                    definitions.GetUnitModifier(modifier.DefinitionId),
                    TrSpans("turns left: {0:*}", remainingTurns),
                    ResolveCategory(modifier),
                    definitions,
                    texts));
            }
        }

        return result;
    }

    public static IReadOnlyList<UnitModifierViewModel> CreateAll(BattleUnit unit, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        List<UnitModifierViewModel> result = [];

        foreach (UnitModifier modifier in unit.Modifiers)
        {
            if (modifier.RemainingTurns is not null)
            {
                result.Add(Create(definitions.GetUnitModifier(modifier.DefinitionId), null, ResolveCategory(modifier), definitions, texts));
            }
        }

        foreach (BattleUnitWardModifier wardModifier in unit.WardModifiers)
        {
            result.Add(Create(definitions.GetUnitModifier(wardModifier.ModifierId), TrSpans("until the caster's next turn"), UnitModifierCategory.Magic, definitions, texts));
        }

        return result;
    }

    private static UnitModifierViewModel Create(
        UnitModifierDefinition definition,
        TextSpans? duration,
        UnitModifierCategory category,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        UnitModifierDefinition unconditional = new UnitModifierBuilder().AddUnconditional(definition).Build();

        return new UnitModifierViewModel(
            UnitModifierFormatter.FormatSummary(definition, definitions, texts),
            duration,
            category,
            ResolveType(unconditional));
    }

    private static UnitModifierCategory ResolveCategory(UnitModifier modifier)
    {
        return modifier.Source switch
        {
            UnitModifierSource.Unit => UnitModifierCategory.Magic,
            UnitModifierSource.Equipment => UnitModifierCategory.Magic,
            UnitModifierSource.Scenario => UnitModifierCategory.Magic,
            UnitModifierSource.Fortification => UnitModifierCategory.Magic,
            UnitModifierSource.Potion => UnitModifierCategory.Potion,
            UnitModifierSource.Spell => UnitModifierCategory.Magic,
            UnitModifierSource.Native => UnitModifierCategory.Magic,
            UnitModifierSource.Attack => UnitModifierCategory.Magic,
            UnitModifierSource.Group => UnitModifierCategory.Magic,
            UnitModifierSource.World => UnitModifierCategory.Magic,
            UnitModifierSource.WeakenSpell => UnitModifierCategory.Magic,
            UnitModifierSource.Chance => UnitModifierCategory.Magic,
            UnitModifierSource.Pick => UnitModifierCategory.Magic
        };
    }

    private static UnitModifierType ResolveType(UnitModifierDefinition definition)
    {
        UnitStatModifier[] stats =
        [
            definition.Effects.Hitpoints,
            definition.Effects.Armor,
            definition.Effects.Damage,
            definition.Effects.Accuracy,
            definition.Effects.Heal,
            definition.Effects.Initiative,
            definition.Effects.Leadership,
            definition.Effects.MaxMovement,
            definition.Effects.VisionRadius,
            definition.Effects.Negotiate
        ];
        UnitStatModifier[] experienceStats =
        [
            definition.Effects.ExperienceKilled,
            definition.Effects.ExperienceNextLevel
        ];

        if (stats.Any(stat => stat.Flat < 0 || stat.Percent < 0 || stat.CompoundPercent < 0) ||
            experienceStats.Any(stat => stat.Flat > 0 || stat.Percent > 0 || stat.CompoundPercent > 0) ||
            definition.Effects.RegenerationPercent < 0 ||
            definition.Effects.ExperienceGainedPercent < 0 ||
            definition.Effects.CriticalHitDamagePercent < 0 ||
            definition.Effects.CriticalHitAccuracy < 0 ||
            definition.Effects.MaxCriticalHitDamagePercent < 0 ||
            definition.Effects.ReduceLevelExperience < 0 ||
            definition.Effects.ReduceLevelCount < 0 ||
            definition.Effects.ReduceLevelResistancePercent < 0 ||
            definition.Effects.BoostSpellStrengthPercent < 0 ||
            !definition.Effects.DowngradedWardSources.IsEmpty)
        {
            return UnitModifierType.Weaken;
        }
        else
        {
            return UnitModifierType.Boost;
        }
    }
}
