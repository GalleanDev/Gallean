using System.Collections.Immutable;
using Avalonia.Media;
using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Entities.GameData;

namespace Gallean.Client.Tests;

public sealed class UnitDetailsViewModelTests
{
    [Test]
    public void ExtraWardsTest()
    {
        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards =
                [
                    new UnitAttackClassWard(UnitAttackType.Blister, UnitWardCategory.Once),
                    new UnitAttackClassWard(UnitAttackType.Fear, UnitWardCategory.Always),
                    new UnitAttackClassWard(UnitAttackType.Frostbite, UnitWardCategory.Once)
                ]
            }
        };
        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Wards =
                [
                    new UnitAttackClassWard(UnitAttackType.Petrify, UnitWardCategory.Once),
                    new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once),
                    new UnitAttackSourceWard(new UnitAttackSource(8), UnitWardCategory.Once),
                    new UnitAttackClassWard(UnitAttackType.Paralyze, UnitWardCategory.Once)
                ]
            }
        };
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("guardian", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("guardian"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Adjacent) with
            {
                Type = UnitAttackType.GiveProtection,
                WardModifierIds = [blessing.Id]
            },
            Wards =
            [
                new UnitAttackClassWard(UnitAttackType.TransformEnemy, UnitWardCategory.Always),
                new UnitAttackClassWard(UnitAttackType.Doppelganger, UnitWardCategory.Always),
                new UnitAttackClassWard(UnitAttackType.Fear, UnitWardCategory.Always),
                new UnitAttackClassWard(UnitAttackType.DrainLifeOverflow, UnitWardCategory.Once),
                new UnitAttackClassWard(UnitAttackType.DrainLife, UnitWardCategory.Once),
                new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Once),
                new UnitAttackSourceWard(new UnitAttackSource(8), UnitWardCategory.Always)
            ]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddAttackSource(new UnitAttackSourceDefinition(new UnitAttackSource(8), new GlobalTextId("Magic"), new GameTextColor(192, 140, 240), new GameTextColor(60, 10, 100)))
            .AddUnitModifier(shield)
            .AddUnitModifier(blessing)
            .AddUnit(definition)
            .Build();
        IUnitStatsProvider stats = new UnitStatsProvider(definitions, new GlobalVariables(), GameScenarioProvider.Empty.Definition);
        WorldUnit unit = new(new WorldUnitId("guardian"), definition.Id, 100, 0, definition.Level, [UnitModifier.FromEquipment(shield.Id)], null, false);

        UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(unit, null, definitions, TestGameTextProvider.Instance, stats);

        Assert.That(details, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(definition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            0,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), null, false, null, null),
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Melee)", TextStyle.Italic)]), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            new UnitWardGridViewModel(
            [
                new UnitWardItemViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceDeath, new AssetIconKey.AttackSource(UnitAttackSource.Death) { ModId = null }, "Death", Theme.AttackSource.DeathColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceEarth, new AssetIconKey.AttackSource(UnitAttackSource.Earth) { ModId = null }, "Earth", Theme.AttackSource.EarthColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceAir, new AssetIconKey.AttackSource(UnitAttackSource.Air) { ModId = null }, "Air", Theme.AttackSource.AirColor, false),
                new UnitWardItemViewModel(IconMoniker.Poison, null, "Poison", Theme.Battle.StatusEffect.PoisonColor, false),
                new UnitWardItemViewModel(IconMoniker.ShatterArmor, null, "Shatter", Theme.Battle.StatusEffect.ShatterArmorColor, false)
            ],
            [
                new UnitWardItemViewModel(IconMoniker.Damage, new AssetIconKey.AttackSource(new UnitAttackSource(8)) { ModId = null }, "Magic", Color.FromRgb(60, 10, 100), true),
                new UnitWardItemViewModel(IconMoniker.Retreat, null, "Fear", Theme.Battle.StatusEffect.RetreatColor, true),
                new UnitWardItemViewModel(IconMoniker.Transform, null, "Doppelganger", Theme.Battle.StatusEffect.TransformColor, true),
                new UnitWardItemViewModel(IconMoniker.Transform, null, "Transform enemy", Theme.Battle.StatusEffect.TransformColor, true)
            ]),
            new UnitWardGridViewModel(
            [
                new UnitWardItemViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceDeath, new AssetIconKey.AttackSource(UnitAttackSource.Death) { ModId = null }, "Death", Theme.AttackSource.DeathColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceEarth, new AssetIconKey.AttackSource(UnitAttackSource.Earth) { ModId = null }, "Earth", Theme.AttackSource.EarthColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceAir, new AssetIconKey.AttackSource(UnitAttackSource.Air) { ModId = null }, "Air", Theme.AttackSource.AirColor, false),
                new UnitWardItemViewModel(IconMoniker.Poison, null, "Poison", Theme.Battle.StatusEffect.PoisonColor, true),
                new UnitWardItemViewModel(IconMoniker.ShatterArmor, null, "Shatter", Theme.Battle.StatusEffect.ShatterArmorColor, false)
            ],
            [
                new UnitWardItemViewModel(IconMoniker.DrainLife, null, "Drain life", Theme.Common.PrimaryTextColor, true),
                new UnitWardItemViewModel(IconMoniker.Frostbite, null, "Frostbite", Theme.Battle.StatusEffect.FrostbiteColor, true),
                new UnitWardItemViewModel(IconMoniker.DrainLifeOverflow, null, "Drain overflow", Theme.Common.PrimaryTextColor, true),
                new UnitWardItemViewModel(IconMoniker.Blister, null, "Blister", Theme.Battle.StatusEffect.BlisterColor, true)
            ]),
            null,
            [],
            new UnitPermanentModifierListViewModel([new UnitPermanentModifierViewModel(IconMoniker.ModifierImmunity, new AssetIconKey.Modifier(shield.Id) { ModId = null }, "description", null, "From equipment", "Ward against Blister, Immune to Fear, Ward against Frostbite", 1)]),
            Summons: null,
            GrantedWards: new UnitWardGridViewModel(
            [
                new UnitWardItemViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceDeath, new AssetIconKey.AttackSource(UnitAttackSource.Death) { ModId = null }, "Death", Theme.AttackSource.DeathColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor, true),
                new UnitWardItemViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceEarth, new AssetIconKey.AttackSource(UnitAttackSource.Earth) { ModId = null }, "Earth", Theme.AttackSource.EarthColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceAir, new AssetIconKey.AttackSource(UnitAttackSource.Air) { ModId = null }, "Air", Theme.AttackSource.AirColor, false),
                new UnitWardItemViewModel(IconMoniker.Poison, null, "Poison", Theme.Battle.StatusEffect.PoisonColor, false),
                new UnitWardItemViewModel(IconMoniker.ShatterArmor, null, "Shatter", Theme.Battle.StatusEffect.ShatterArmorColor, false)
            ],
            [
                new UnitWardItemViewModel(IconMoniker.Damage, new AssetIconKey.AttackSource(new UnitAttackSource(8)) { ModId = null }, "Magic", Color.FromRgb(60, 10, 100), true),
                new UnitWardItemViewModel(IconMoniker.Paralyze, null, "Paralyze", Theme.Battle.StatusEffect.ParalyzeColor, true),
                new UnitWardItemViewModel(IconMoniker.Petrify, null, "Petrify", Theme.Battle.StatusEffect.PetrifyColor, true)
            ]),
            BattleItems: [])));
    }

    [Test]
    public void OriginalUnitTest()
    {
        GameLoader loader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (_, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = loader.LoadCampaigns(Language.English);
        UnitDefinition definition = definitions.GetUnit(new UnitDefinitionId("G000UU0055"));
        WorldUnit unit = new(new WorldUnitId("unit"), definition.Id, definition.MaxHitpoints, 0, definition.Level, [], null, false);

        UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(unit, null, definitions, texts, stats);

        Assert.That(details.Immunities, Is.EqualTo(new UnitWardGridViewModel(
            [
                new UnitWardItemViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceDeath, new AssetIconKey.AttackSource(UnitAttackSource.Death) { ModId = null }, "Death", Theme.AttackSource.DeathColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceEarth, new AssetIconKey.AttackSource(UnitAttackSource.Earth) { ModId = null }, "Earth", Theme.AttackSource.EarthColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceAir, new AssetIconKey.AttackSource(UnitAttackSource.Air) { ModId = null }, "Air", Theme.AttackSource.AirColor, false),
                new UnitWardItemViewModel(IconMoniker.Poison, null, "Poison", Theme.Battle.StatusEffect.PoisonColor, true),
                new UnitWardItemViewModel(IconMoniker.ShatterArmor, null, "Shatter", Theme.Battle.StatusEffect.ShatterArmorColor, false)
            ], [])));
        Assert.That(details.Wards, Is.EqualTo(new UnitWardGridViewModel(
            [
                new UnitWardItemViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor, true),
                new UnitWardItemViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceDeath, new AssetIconKey.AttackSource(UnitAttackSource.Death) { ModId = null }, "Death", Theme.AttackSource.DeathColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceEarth, new AssetIconKey.AttackSource(UnitAttackSource.Earth) { ModId = null }, "Earth", Theme.AttackSource.EarthColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceAir, new AssetIconKey.AttackSource(UnitAttackSource.Air) { ModId = null }, "Air", Theme.AttackSource.AirColor, false),
                new UnitWardItemViewModel(IconMoniker.Poison, null, "Poison", Theme.Battle.StatusEffect.PoisonColor, false),
                new UnitWardItemViewModel(IconMoniker.ShatterArmor, null, "Shatter", Theme.Battle.StatusEffect.ShatterArmorColor, false)
            ], [])));
        Assert.That(details.GrantedWards, Is.Null);
    }

    [Test]
    public void PermanentModifierHintTest()
    {
        GameLoader loader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (_, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = loader.LoadCampaigns(Language.English);
        UnitDefinition definition = definitions.GetUnit(new UnitDefinitionId("G000UU0019"));
        ImmutableArray<UnitModifier> modifiers =
        [
            UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4006")),
            UnitModifier.Permanent(new UnitModifierDefinitionId("g000um0001")),
            UnitModifier.Permanent(new UnitModifierDefinitionId("g000um0012")),
            UnitModifier.Permanent(new UnitModifierDefinitionId("g000um0002")),
            UnitModifier.Permanent(new UnitModifierDefinitionId("g000um0003")),
            UnitModifier.Permanent(new UnitModifierDefinitionId("g000um2002"))
        ];
        WorldUnit unit = new(new WorldUnitId("unit"), definition.Id, definition.MaxHitpoints, 0, definition.Level, [modifiers[0]], null, false);

        UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(unit, null, definitions, texts, stats);
        UnitDetailsViewModel overflowDetails = UnitDetailsViewModel.CreateFromWorld(unit with { Modifiers = modifiers }, null, definitions, texts, stats);
        UnitDetailsViewModel hoverDetails = details with { CanHover = false };
        UnitDetailsViewModel hoverOverflowDetails = overflowDetails with { CanHover = false };

        Assert.That(details.PermanentModifierOverflowText, Is.EqualTo("Hover to see details"));
        Assert.That(overflowDetails.PermanentModifierOverflowText, Is.EqualTo("Hover to see 3 more"));
        Assert.That(hoverDetails.PermanentModifierOverflowText, Is.Null);
        Assert.That(hoverOverflowDetails.PermanentModifierOverflowText, Is.EqualTo("3 more"));
    }

    [Test]
    public void ModifierMultiplierTest()
    {
        GameLoader loader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (_, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = loader.LoadCampaigns(Language.English);
        UnitDefinition definition = definitions.GetUnit(new UnitDefinitionId("G000UU0001"));
        UnitModifier modifier = UnitModifier.FromWorld(new UnitModifierDefinitionId("g000um0012")) with { Multiplier = -2 };
        WorldUnit unit = new(new WorldUnitId("unit"), definition.Id, definition.MaxHitpoints, 0, definition.Level, [modifier], null, false);

        UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(unit, null, definitions, texts, stats);

        Assert.That(details.PermanentModifiers.Modifiers, Is.EqualTo([
            new UnitPermanentModifierViewModel(IconMoniker.ModifierArmor, null, "-40 armor", null, "Conditional", null, 1)
        ]));
    }

    [Test]
    public void CityArmorTest()
    {
        GameLoader loader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (_, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = loader.LoadCampaigns(Language.English);
        UnitDefinition definition = definitions.GetUnit(new UnitDefinitionId("G000UU0001"));
        ImmutableArray<UnitModifier> modifiers =
        [
            UnitModifier.FromFortification(new UnitModifierDefinitionId("g000um6001")),
            UnitModifier.FromEquipment(new UnitModifierDefinitionId("g000um0012"))
        ];
        WorldUnit unit = new(new WorldUnitId("unit"), definition.Id, definition.MaxHitpoints, 0, definition.Level, modifiers, null, false);

        UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(unit, null, definitions, texts, stats);

        Assert.That(details.PermanentModifiers.Modifiers, Is.EqualTo([
            new UnitPermanentModifierViewModel(IconMoniker.ModifierArmor, null, "+70 armor", "City walls increase this unit's armor.", "From equipment +20, From city +50", null, 1)
        ]));
    }

    [Test]
    public void SecondaryDamageTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 100, initiative: 50, damage: 45) with
        {
            SecondaryAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("arrow"), initiative: 50, damage: 10, accuracy: 60, reach: UnitAttackReach.Any) with
            {
                Source = UnitAttackSource.Air
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .Build();
        IUnitStatsProvider stats = new UnitStatsProvider(definitions, new GlobalVariables(), GameScenarioProvider.Empty.Definition);
        WorldUnit unit = new(new WorldUnitId("archer"), definition.Id, 100, 0, definition.Level, [], null, false);

        UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(unit, null, definitions, TestGameTextProvider.Instance, stats);

        Assert.That(details, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(definition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            0,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), new UnitAttackAmountViewModel(new StatValueViewModel(TextSpans.FromText("45"), 0), false, null), false, null, null),
            new UnitAttackViewModel("Damage", new UnitAttackSourceViewModel(IconMoniker.AttackSourceAir, new AssetIconKey.AttackSource(UnitAttackSource.Air) { ModId = null }, "Air", Theme.AttackSource.AirColor), new UnitAttackAmountViewModel(new StatValueViewModel(TextSpans.FromText("10"), 0), false, null), false, null, null),
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), new StatValueViewModel(TextSpans.FromText("60%"), 0), null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            null,
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void ExperienceKilledTest()
    {
        UnitModifierDefinition trophy = TestHelpers.SimpleModifier("trophy") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                ExperienceKilled = new UnitStatModifier(10, 0, 0)
            }
        };
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 50, damage: 45) with
        {
            ExperienceKilled = 40
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnitModifier(trophy)
            .AddUnit(definition)
            .Build();
        IUnitStatsProvider stats = new UnitStatsProvider(definitions, new GlobalVariables(), GameScenarioProvider.Empty.Definition);
        WorldUnit unit = new(new WorldUnitId("soldier"), definition.Id, 100, 0, definition.Level, [UnitModifier.FromEquipment(trophy.Id)], null, false);

        UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(unit, null, definitions, TestGameTextProvider.Instance, stats);

        Assert.That(details, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(definition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            50,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), new UnitAttackAmountViewModel(new StatValueViewModel(TextSpans.FromText("45"), 0), false, null), false, null, null),
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            null,
            [],
            new UnitPermanentModifierListViewModel([new UnitPermanentModifierViewModel(IconMoniker.ModifierExperience, null, "+10 experience for killing this unit", null, "From equipment", null, 1)]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void DamageRatioTest()
    {
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 100, initiative: 50, damage: 55) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("lightning"), initiative: 50, damage: 55, accuracy: 80, reach: UnitAttackReach.All) with
            {
                DamageRatio = new UnitAttackDamageRatio.Additional(50)
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(definition)
            .Build();
        IUnitStatsProvider stats = new UnitStatsProvider(definitions, new GlobalVariables(), GameScenarioProvider.Empty.Definition);
        WorldUnit unit = new(new WorldUnitId("giant"), definition.Id, 100, 0, definition.Level, [], null, false);

        UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(unit, null, definitions, TestGameTextProvider.Instance, stats);

        Assert.That(details.Stats, Is.EqualTo([
            new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("6", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(All)", TextStyle.Italic)]), 0), null, null, null),
            new StatRowViewModel(IconMoniker.Damage, null, "Damage to other targets 50%", new StatValueViewModel(TextSpans.Empty, 0), null, null, null),
            new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
            new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("80%"), 0), null, null, null),
            new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
        ]));
    }

    [Test]
    public void PreviewTest()
    {
        UnitModifierDefinition vigor = TestHelpers.SimpleModifier("vigor") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(50, 0, 0) }
        };
        UnitDefinition definition = TestHelpers.SimpleUnitDefinition("hag", maxHitpoints: 100, initiative: 50, damage: 45) with
        {
            NativeModifierIds = [vigor.Id]
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnitModifier(vigor)
            .AddUnit(definition)
            .Build();
        IUnitStatsProvider stats = new UnitStatsProvider(definitions, new GlobalVariables(), GameScenarioProvider.Empty.Definition);

        UnitDetailsViewModel details = UnitDetailsViewModel.CreatePreview(definition.Id, definition.Level, definitions, TestGameTextProvider.Instance, stats);

        Assert.That(details, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(definition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            150,
            0,
            1000,
            0,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), new UnitAttackAmountViewModel(new StatValueViewModel(TextSpans.FromText("45"), 0), false, null), false, null, null),
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            null,
            [],
            new UnitPermanentModifierListViewModel([new UnitPermanentModifierViewModel(IconMoniker.ModifierHitpoint, null, "+50 hit points", null, "Innate", null, 1)]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }
}
