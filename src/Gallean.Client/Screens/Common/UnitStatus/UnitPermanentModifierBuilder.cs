using System.Collections.Immutable;
using Gallean.Engine;

namespace Gallean.Client;

internal static class UnitPermanentModifierBuilder
{
    private sealed record Stat(
        Func<UnitModifierDefinition, UnitStatModifier> Get,
        Func<UnitModifierDefinition, UnitStatModifier, UnitModifierDefinition> Set)
    {
        public static ImmutableArray<Stat> All { get; } =
        [
            new(modifier => modifier.Effects.Hitpoints, (modifier, value) => modifier with { Effects = modifier.Effects with { Hitpoints = value } }),
            new(modifier => modifier.Effects.Armor, (modifier, value) => modifier with { Effects = modifier.Effects with { Armor = value } }),
            new(modifier => modifier.Effects.Damage, (modifier, value) => modifier with { Effects = modifier.Effects with { Damage = value } }),
            new(modifier => modifier.Effects.Accuracy, (modifier, value) => modifier with { Effects = modifier.Effects with { Accuracy = value } }),
            new(modifier => modifier.Effects.Heal, (modifier, value) => modifier with { Effects = modifier.Effects with { Heal = value } }),
            new(modifier => modifier.Effects.Initiative, (modifier, value) => modifier with { Effects = modifier.Effects with { Initiative = value } }),
            new(modifier => modifier.Effects.ExperienceKilled, (modifier, value) => modifier with { Effects = modifier.Effects with { ExperienceKilled = value } }),
            new(modifier => modifier.Effects.ExperienceNextLevel, (modifier, value) => modifier with { Effects = modifier.Effects with { ExperienceNextLevel = value } }),
            new(modifier => modifier.Effects.Leadership, (modifier, value) => modifier with { Effects = modifier.Effects with { Leadership = value } }),
            new(modifier => modifier.Effects.MaxMovement, (modifier, value) => modifier with { Effects = modifier.Effects with { MaxMovement = value } }),
            new(modifier => modifier.Effects.VisionRadius, (modifier, value) => modifier with { Effects = modifier.Effects with { VisionRadius = value } }),
            new(modifier => modifier.Effects.Negotiate, (modifier, value) => modifier with { Effects = modifier.Effects with { Negotiate = value } })
        ];
    }

    private sealed record Entry(UnitModifierSource Source, UnitModifierDefinition Definition);

    public static UnitPermanentModifierListViewModel Build(
        LeaderAbility baseAbilities,
        UnitMoveAbility baseMoveAbility,
        ImmutableArray<UnitModifier> modifiers,
        ImmutableArray<LeaderUpgradeDefinition> leaderUpgrades,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        List<(LeaderUpgradeDefinition Upgrade, UnitModifier Modifier)> upgradeModifiers = [];
        List<(string? Name, string Description, UnitModifier Modifier)> describedModifiers = [];
        List<Entry> undescribedModifiers = [];
        List<Entry> otherModifiers = [];

        foreach (UnitModifier modifier in modifiers)
        {
            if (modifier.RemainingTurns is null && modifier.Source is not (UnitModifierSource.Scenario or UnitModifierSource.Attack))
            {
                LeaderUpgradeDefinition? upgrade = FindLeaderUpgrade(modifier, leaderUpgrades);

                if (upgrade is not null)
                {
                    upgradeModifiers.Add((upgrade, modifier));
                }
                else
                {
                    UnitModifierDefinition definition = definitions.GetUnitModifier(modifier.DefinitionId) with
                    {
                        Effects = stats.GetModifierEffects(modifier)
                    };
                    string? description = UnitModifierFormatter.FormatDescription(definition, texts);

                    if (description is not null && !HasOnlyStats(definition))
                    {
                        describedModifiers.Add((UnitModifierFormatter.FormatName(definition, texts), description, modifier));
                        otherModifiers.Add(new Entry(modifier.Source, definition));
                    }
                    else
                    {
                        foreach (UnitModifierEffects effects in UnitModifierBuilder.GetUnconditionalEffects(definition))
                        {
                            Entry entry = new(modifier.Source, definition with { Effects = effects });

                            undescribedModifiers.Add(entry);
                            otherModifiers.Add(entry);
                        }
                    }
                }
            }
        }

        List<UnitPermanentModifierViewModel> result = [];

        result.AddRange(BuildLeaderUpgrades(upgradeModifiers, definitions, texts));
        result.AddRange(BuildAbilities(baseAbilities, texts));
        result.AddRange(BuildMoveAbility(baseMoveAbility, texts));
        result.AddRange(BuildDescriptions(describedModifiers, definitions, texts, stats));
        result.AddRange(BuildEffects(undescribedModifiers, definitions, texts));
        result.AddRange(BuildAttackSource(undescribedModifiers, definitions, texts));
        result.AddRange(BuildStats(otherModifiers, definitions, texts));

        return new UnitPermanentModifierListViewModel(result);
    }

    private static IEnumerable<UnitPermanentModifierViewModel> BuildDescriptions(
        IReadOnlyList<(string? Name, string Description, UnitModifier Modifier)> modifiers,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        ILookup<(string? Name, string Description), UnitModifier> groups = modifiers.ToLookup(
            entry => (entry.Name, entry.Description),
            entry => entry.Modifier);

        foreach (IGrouping<(string? Name, string Description), UnitModifier> group in groups)
        {
            UnitModifierBuilder builder = new();

            foreach (UnitModifier modifier in group)
            {
                builder.Add(definitions.GetUnitModifier(modifier.DefinitionId) with { Effects = stats.GetModifierEffects(modifier) });
            }

            if (builder.TryBuild(out UnitModifierDefinition? definition))
            {
                string effects = FormatEffects(WithoutStats(definition), definitions, texts);
                string name;
                string? description;

                if (group.Key.Name is not null)
                {
                    name = group.Key.Name;
                    description = group.Key.Description;
                }
                else
                {
                    name = group.Key.Description;
                    description = null;
                }

                yield return new UnitPermanentModifierViewModel(
                    UnitModifierIconResolver.Resolve(definition, definitions),
                    new AssetIconKey.Modifier(definition.Id) { ModId = definitions.ModId },
                    name,
                    description,
                    FormatSources(group),
                    effects.Length > 0 ? effects : null,
                    GetCount(group));
            }
        }
    }

    private static IEnumerable<UnitPermanentModifierViewModel> BuildAbilities(LeaderAbility abilities, IGameTextProvider texts)
    {
        foreach (LeaderAbility ability in Enum.GetValues<LeaderAbility>())
        {
            if (ability != LeaderAbility.None && abilities.HasFlag(ability))
            {
                yield return new UnitPermanentModifierViewModel(
                    UnitModifierIconResolver.Resolve(ability),
                    null,
                    LeaderAbilityFormatter.FormatName(ability, texts),
                    LeaderAbilityFormatter.FormatDescription(ability, texts),
                    Tr("Innate"),
                    null,
                    1);
            }
        }
    }

    private static IEnumerable<UnitPermanentModifierViewModel> BuildMoveAbility(UnitMoveAbility ability, IGameTextProvider texts)
    {
        string? name = UnitMoveAbilityFormatter.Format(ability);
        string? description = UnitMoveAbilityFormatter.FormatDescription(ability, texts);

        if (name is not null && description is not null)
        {
            yield return new UnitPermanentModifierViewModel(
                UnitModifierIconResolver.Resolve(ability),
                null,
                name,
                description,
                Tr("Innate"),
                null,
                1);
        }
    }

    private static IEnumerable<UnitPermanentModifierViewModel> BuildLeaderUpgrades(
        IReadOnlyList<(LeaderUpgradeDefinition Upgrade, UnitModifier Modifier)> modifiers,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        ILookup<(string Name, string Description), UnitModifierDefinition> groups = modifiers.ToLookup(
            entry => FormatLeaderUpgrade(entry.Upgrade, texts),
            entry => definitions.GetUnitModifier(entry.Modifier.DefinitionId));

        foreach (IGrouping<(string Name, string Description), UnitModifierDefinition> group in groups)
        {
            UnitModifierBuilder builder = new();

            foreach (UnitModifierDefinition modifier in group)
            {
                builder.AddUnconditional(modifier);
            }

            if (builder.TryBuild(out UnitModifierDefinition? definition))
            {
                string effects = FormatEffects(definition, definitions, texts);

                yield return new UnitPermanentModifierViewModel(
                    UnitModifierIconResolver.Resolve(definition, definitions),
                    new AssetIconKey.Modifier(definition.Id) { ModId = definitions.ModId },
                    group.Key.Name,
                    group.Key.Description,
                    FormatSource(UnitModifierSource.Unit),
                    effects.Length > 0 && effects != group.Key.Name ? effects : null,
                    group.Count());
            }
        }
    }

    private static IEnumerable<UnitPermanentModifierViewModel> BuildEffects(
        IReadOnlyList<Entry> modifiers,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        ILookup<(string Effects, UnitModifierSource Source), UnitModifierDefinition> groups = modifiers.ToLookup(
            modifier => (FormatEffects(WithoutAttackSource(WithoutStats(modifier.Definition)), definitions, texts), modifier.Source),
            modifier => WithoutAttackSource(WithoutStats(modifier.Definition)));

        foreach (IGrouping<(string Effects, UnitModifierSource Source), UnitModifierDefinition> group in groups)
        {
            UnitModifierBuilder builder = new UnitModifierBuilder().AddRange(group);

            if (group.Key.Effects.Length > 0 && builder.TryBuild(out UnitModifierDefinition? definition))
            {
                yield return new UnitPermanentModifierViewModel(
                    UnitModifierIconResolver.Resolve(definition, definitions),
                    new AssetIconKey.Modifier(definition.Id) { ModId = definitions.ModId },
                    FormatEffects(definition, definitions, texts),
                    null,
                    FormatSource(group.Key.Source),
                    null,
                    group.Count());
            }
        }
    }

    private static IEnumerable<UnitPermanentModifierViewModel> BuildAttackSource(
        IReadOnlyList<Entry> modifiers,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        Entry? last = null;

        foreach (Entry modifier in modifiers)
        {
            if (modifier.Definition.Effects.AttackSource is not null)
            {
                last = modifier;
            }
        }

        if (last is not null)
        {
            UnitModifierDefinition definition = WithOnlyAttackSource(last.Definition);

            yield return new UnitPermanentModifierViewModel(
                UnitModifierIconResolver.Resolve(definition, definitions),
                new AssetIconKey.Modifier(definition.Id) { ModId = definitions.ModId },
                FormatEffects(definition, definitions, texts),
                null,
                FormatSource(last.Source),
                null,
                1);
        }
    }

    private static IEnumerable<UnitPermanentModifierViewModel> BuildStats(
        IReadOnlyList<Entry> modifiers,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        foreach (Stat stat in Stat.All)
        {
            UnitModifierBuilder builder = new();

            foreach (Entry modifier in modifiers)
            {
                builder.Add(WithOnlyStat(modifier.Definition, stat));
            }

            if (builder.TryBuild(out UnitModifierDefinition? total) && stat.Get(total) != default)
            {
                yield return new UnitPermanentModifierViewModel(
                    UnitModifierIconResolver.Resolve(total, definitions),
                    null,
                    FormatEffects(total, definitions, texts),
                    FormatStatDescription(stat, modifiers),
                    FormatStatSources(stat, modifiers),
                    null,
                    1);
            }
        }
    }

    private static LeaderUpgradeDefinition? FindLeaderUpgrade(UnitModifier modifier, ImmutableArray<LeaderUpgradeDefinition> leaderUpgrades)
    {
        if (modifier.Source is UnitModifierSource.Unit)
        {
            foreach (LeaderUpgradeDefinition upgrade in leaderUpgrades)
            {
                if (upgrade.ModifierId == modifier.DefinitionId)
                {
                    return upgrade;
                }
            }
        }

        return null;
    }

    private static bool HasOnlyStats(UnitModifierDefinition modifier)
    {
        return modifier.Effects != WithoutEffects(modifier).Effects &&
               WithoutStats(modifier).Effects == WithoutEffects(modifier).Effects &&
               modifier.ConditionalEffects.IsEmpty &&
               modifier.GroupModifiers.IsEmpty &&
               modifier.WorldModifiers.IsEmpty;
    }

    private static UnitModifierDefinition WithOnlyAttackSource(UnitModifierDefinition modifier)
    {
        UnitModifierDefinition withoutEffects = WithoutEffects(modifier);

        return withoutEffects with { Effects = withoutEffects.Effects with { AttackSource = modifier.Effects.AttackSource } };
    }

    private static UnitModifierDefinition WithoutAttackSource(UnitModifierDefinition modifier)
    {
        return modifier with { Effects = modifier.Effects with { AttackSource = null } };
    }

    private static UnitModifierDefinition WithOnlyStat(UnitModifierDefinition modifier, Stat stat)
    {
        return stat.Set(WithoutEffects(modifier), stat.Get(modifier));
    }

    private static UnitModifierDefinition WithoutEffects(UnitModifierDefinition modifier)
    {
        UnitModifierDefinition withoutStats = WithoutStats(modifier);

        return withoutStats with
        {
            Effects = withoutStats.Effects with
            {
                MoveAbility = UnitMoveAbility.None,
                RemovedMoveAbility = UnitMoveAbility.None,
                RegenerationPercent = 0,
                ExperienceGainedPercent = 0,
                DrainPercent = 0,
                CriticalHit = null,
                CriticalHitDamagePercent = 0,
                CriticalHitAccuracy = 0,
                MaxCriticalHitDamagePercent = 0,
                ReduceLevelExperience = 0,
                ReduceLevelCount = 0,
                ReduceLevelResistancePercent = 0,
                AttackId = null,
                RemoveSecondaryAttack = false,
                AttackType = null,
                AttackConversion = null,
                AttackSource = null,
                AttackReach = null,
                AttackDamageRatioPercent = null,
                AttackDamageRatioBonus = 0,
                RepeatAttackDamageRatio = false,
                AttackIsInfinite = null,
                AttackInfiniteChancePercent = 0,
                AttackLevelBonus = 0,
                AttacksTwice = null,
                AttackProtectionPercent = 0,
                IgnoreAttackProtection = false,
                CanBeIntimidated = false,
                AttackStatusUnits = [],
                AttackWardModifierIds = [],
                ModifierChances = [],
                PickModifierIds = [],
                AttackChancePickPercent = 0,
                AttackWoundChancePickPercent = 0,
                SummonLevelBonus = 0,
                DoppelgangerLevelBonus = 0,
                TransformSelfLevelBonus = 0,
                SummonExperiencePercent = 0,
                DoppelgangerExperiencePercent = 0,
                TransformSelfExperiencePercent = 0,
                WeakenSpellResistancePercent = 0,
                BoostSpellStrengthPercent = 0,
                FastRetreat = false,
                PurchaseDiscountPercent = 0,
                HealDiscountPercent = 0,
                ReviveDiscountPercent = 0,
                LeaderAbilities = LeaderAbility.None,
                DowngradedWardSources = [],
                Wards = []
            }
        };
    }

    private static UnitModifierDefinition WithoutStats(UnitModifierDefinition modifier)
    {
        UnitModifierDefinition result = modifier with { ConditionalEffects = [], GroupModifiers = [], WorldModifiers = [] };

        foreach (Stat stat in Stat.All)
        {
            result = stat.Set(result, default);
        }

        return result;
    }

    private static int GetCount(IEnumerable<UnitModifier> modifiers)
    {
        int ownCount = 0;
        int groupCount = 0;
        int worldCount = 0;

        foreach (UnitModifier modifier in modifiers)
        {
            if (modifier.Source is UnitModifierSource.Group)
            {
                groupCount++;
            }
            else if (modifier.Source is UnitModifierSource.World)
            {
                worldCount++;
            }
            else
            {
                ownCount++;
            }
        }

        return Math.Max(ownCount, Math.Max(groupCount, worldCount));
    }

    private static (string Name, string Description) FormatLeaderUpgrade(LeaderUpgradeDefinition upgrade, IGameTextProvider texts)
    {
        GlobalText name = texts.GetGlobalText(upgrade.NameTextId);
        GlobalText description = texts.GetGlobalText(upgrade.DescriptionTextId);

        return (name.Text, description.Text);
    }

    private static string FormatEffects(UnitModifierDefinition modifier, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        return string.Join(", ", UnitModifierFormatter.FormatEffects(modifier, definitions, texts));
    }

    private static string FormatSources(IEnumerable<UnitModifier> modifiers)
    {
        List<string> sources = [];

        foreach (UnitModifier modifier in modifiers)
        {
            string source = FormatSource(modifier.Source);

            if (!sources.Contains(source))
            {
                sources.Add(source);
            }
        }

        return string.Join(", ", sources);
    }

    private static string? FormatStatDescription(Stat stat, IReadOnlyList<Entry> modifiers)
    {
        foreach (Entry modifier in modifiers)
        {
            UnitModifierDefinition definition = WithOnlyStat(modifier.Definition, stat);

            if (modifier.Source is UnitModifierSource.Fortification && definition.Effects.Armor != default)
            {
                return Tr("City walls increase this unit's armor.");
            }
        }

        return null;
    }

    private static string FormatStatSources(Stat stat, IReadOnlyList<Entry> modifiers)
    {
        List<string> sources = [];
        List<string> sourcesWithValues = [];

        foreach (UnitModifierSource source in Enum.GetValues<UnitModifierSource>())
        {
            UnitModifierBuilder builder = new();

            foreach (Entry modifier in modifiers)
            {
                if (modifier.Source == source)
                {
                    builder.Add(WithOnlyStat(modifier.Definition, stat));
                }
            }

            if (builder.TryBuild(out UnitModifierDefinition? total) && stat.Get(total) != default)
            {
                string text = FormatSource(source);
                string values = string.Join(", ", UnitModifierFormatter.FormatValues(stat.Get(total)));

                sources.Add(text);
                sourcesWithValues.Add($"{text} {values}");
            }
        }

        if (sources.Count == 1)
        {
            return sources[0];
        }
        else
        {
            return string.Join(", ", sourcesWithValues);
        }
    }

    private static string FormatSource(UnitModifierSource source)
    {
        return source switch
        {
            UnitModifierSource.Unit => Tr("Permanent"),
            UnitModifierSource.Equipment => Tr("From equipment"),
            UnitModifierSource.Scenario => Tr("Permanent"),
            UnitModifierSource.Fortification => Tr("From city"),
            UnitModifierSource.Potion => Tr("Potion"),
            UnitModifierSource.Spell => Tr("Spell"),
            UnitModifierSource.Native => Tr("Innate"),
            UnitModifierSource.Attack => Tr("Until the caster's next turn"),
            UnitModifierSource.Group => Tr("From the party"),
            UnitModifierSource.World => Tr("Conditional"),
            UnitModifierSource.WeakenSpell => Tr("Spell"),
            UnitModifierSource.Chance => Tr("Until the end of its turn in battle"),
            UnitModifierSource.Pick => Tr("Until the end of the round in battle")
        };
    }
}
