using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Engine.Tests;

public sealed class GameDefinitionProviderTests
{
    private static GameDefinitionProvider CreateProvider()
    {
        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        return new GameDefinitionProvider(globalDb, modId: null);
    }

    private static IReadOnlyList<string> FormatSpellResearchCosts(IReadOnlyDictionary<WorldSpellDefinitionId, WorldResourceSet> costs)
    {
        List<string> rows = [];

        foreach (KeyValuePair<WorldSpellDefinitionId, WorldResourceSet> pair in costs.OrderBy(pair => pair.Key.ToString(), StringComparer.Ordinal))
        {
            rows.Add($"{pair.Key} {pair.Value}");
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatLeaderUpgrades(IReadOnlyList<LeaderUpgradeDefinition> upgrades)
    {
        List<string> rows = [];

        foreach (LeaderUpgradeDefinition upgrade in upgrades)
        {
            rows.Add($"{upgrade.MinLevel} {upgrade.Priority} {upgrade.ModifierId} {upgrade.NameTextId}");
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatLeaderNameCounts(GameDefinitionProvider provider)
    {
        List<string> rows = [];

        foreach (WorldRace race in Enum.GetValues<WorldRace>())
        {
            WorldRaceDefinition definition = provider.GetRace(race);

            rows.Add($"{race} {definition.MaleLeaderNameCount} male, {definition.FemaleLeaderNameCount} female");
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatThiefActions(GameDefinitionProvider provider)
    {
        List<string> rows = [];

        foreach (WorldThiefActionType type in Enum.GetValues<WorldThiefActionType>())
        {
            WorldThiefActionDefinition? definition = provider.TryGetThiefAction(type);

            if (definition is not null)
            {
                rows.Add($"{definition.Type} {definition.Chance} {definition.NameTextId} {definition.DescriptionTextId}");
            }
        }

        return rows;
    }

    [Test]
    public void GetUnitTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitDefinition actual = provider.GetUnit(new UnitDefinitionId("G000UU0001"));

        UnitDefinition expected = TestHelpers.SimpleUnitDefinition("G000UU0001", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("g000aa0001"), initiative: 50, damage: 25, accuracy: 80, reach: UnitAttackReach.Adjacent) with { NameTextId = new GlobalTextId("x000tg5001") },
            NameTextId = new GlobalTextId("x000tg2001"),
            DescriptionTextId = new GlobalTextId("x000tg2501"),
            AbilityTextId = new GlobalTextId("x000tgb006"),
            Regeneration = 5,
            Subrace = WorldSubraceType.Human,
            DeathAnimation = UnitDeathAnimation.Human,
            TrainingCost = new WorldResourceSet(4, 0, 0, 0, 0, 0),
            ExperienceKilled = 20,
            ExperienceNextLevel = 80
        };

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void GetSummonUnitTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitDefinition actual = provider.GetUnit(new UnitDefinitionId("g000uu0024"));

        UnitDefinition expected = TestHelpers.SimpleUnitDefinition("g000uu0024", maxHitpoints: 175, initiative: 55, damage: 65) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("g000aa0024"), initiative: 55, damage: 65, accuracy: 80, reach: UnitAttackReach.Adjacent) with { NameTextId = new GlobalTextId("x000tg5024") },
            NameTextId = new GlobalTextId("x000tg2024"),
            DescriptionTextId = new GlobalTextId("x000tg2524"),
            AbilityTextId = new GlobalTextId("x000tgb006"),
            Regeneration = 5,
            Category = UnitCategory.Summon,
            Subrace = WorldSubraceType.Human,
            DeathAnimation = UnitDeathAnimation.Human,
            IsLarge = true,
            VisionRadius = 5,
            PurchaseCost = new WorldResourceSet(1700, 0, 0, 0, 0, 0),
            ReviveCost = new WorldResourceSet(200, 0, 0, 0, 0, 0),
            HealCost = new WorldResourceSet(2, 0, 0, 0, 0, 0),
            TrainingCost = new WorldResourceSet(4, 0, 0, 0, 0, 0),
            ExperienceKilled = 95,
            ExperienceNextLevel = 375,
            Leadership = 1,
            Negotiate = 30,
            MovementPoints = 20,
            Lifetime = 1,
            Wards =
            [
                new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always),
                new UnitAttackSourceWard(UnitAttackSource.Mind, UnitWardCategory.Always)
            ]
        };

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void GetUnitSecondaryAttackTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitDefinition actual = provider.GetUnit(new UnitDefinitionId("g000uu0069"));

        Assert.That(actual, Is.EqualTo(new UnitDefinition(
            Id: new UnitDefinitionId("g000uu0069"),
            NameTextId: new GlobalTextId("x000tg2069"),
            DescriptionTextId: new GlobalTextId("x000tg2569"),
            AbilityTextId: new GlobalTextId("x000tgb006"),
            MaxHitpoints: 250,
            Armor: 0,
            Regeneration: 5,
            Attack: new UnitAttackDefinition(
                Id: new UnitAttackDefinitionId("g000aa0069"),
                NameTextId: new GlobalTextId("x000tg5069"),
                Type: UnitAttackType.Damage,
                Source: UnitAttackSource.Weapon,
                Initiative: 50,
                Accuracy: 80,
                Reach: UnitAttackReach.Adjacent,
                Damage: 60,
                Heal: 0,
                Level: 0,
                IsInfinite: false,
                SummonUnitIds: [],
                TransformUnitIds: [],
                HasCriticalHit: false,
                CriticalHitDamagePercent: null,
                CriticalHitAccuracy: null,
                DamageRatio: new UnitAttackDamageRatio.Additional(100),
                AlternativeAttackId: null,
                WardModifierIds: []),
            SecondaryAttack: new UnitAttackDefinition(
                Id: new UnitAttackDefinitionId("g000aa1069"),
                NameTextId: new GlobalTextId("x000tg5569"),
                Type: UnitAttackType.Poison,
                Source: UnitAttackSource.Death,
                Initiative: 50,
                Accuracy: 40,
                Reach: UnitAttackReach.Adjacent,
                Damage: 15,
                Heal: 0,
                Level: 0,
                IsInfinite: true,
                SummonUnitIds: [],
                TransformUnitIds: [],
                HasCriticalHit: false,
                CriticalHitDamagePercent: null,
                CriticalHitAccuracy: null,
                DamageRatio: new UnitAttackDamageRatio.Additional(100),
                AlternativeAttackId: null,
                WardModifierIds: []),
            AttacksTwice: false,
            Category: UnitCategory.Soldier,
            LeaderCategory: null,
            Race: WorldRace.Heretic,
            Subrace: WorldSubraceType.Heretic,
            IsMale: true,
            DeathAnimation: UnitDeathAnimation.Heretic,
            IsLarge: true,
            IsWaterOnly: false,
            MoveAbility: UnitMoveAbility.None,
            VisionRadius: null,
            PurchaseCost: new WorldResourceSet(300, 0, 0, 0, 0, 0),
            ReviveCost: new WorldResourceSet(200, 0, 0, 0, 0, 0),
            HealCost: new WorldResourceSet(2, 0, 0, 0, 0, 0),
            TrainingCost: new WorldResourceSet(4, 0, 0, 0, 0, 0),
            RequiredBuildingId: new WorldPlayerBuildingDefinitionId("g000bb0071"),
            ExperienceKilled: 120,
            ExperienceNextLevel: 475,
            Level: 1,
            Leadership: null,
            Negotiate: null,
            MovementPoints: null,
            Lifetime: null,
            LeaderAbilities: LeaderAbility.None,
            PreviousUnitId: null,
            Wards: [],
            NativeModifierIds: [])));
    }

    [Test]
    public void GetUnitSummonAttackTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitDefinition actual = provider.GetUnit(new UnitDefinitionId("g000uu0153"));

        Assert.That(actual.Attack, Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa0153"),
            NameTextId: new GlobalTextId("x000tg5153"),
            Type: UnitAttackType.Summon,
            Source: UnitAttackSource.Air,
            Initiative: 40,
            Accuracy: 100,
            Reach: UnitAttackReach.Any,
            Damage: 0,
            Heal: 0,
            Level: 0,
            IsInfinite: true,
            SummonUnitIds: [new UnitDefinitionId("g000uu6103")],
            TransformUnitIds: [],
            HasCriticalHit: false,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void GetAttackSummonUnitIdsTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitAttackDefinition actual = provider.GetUnit(new UnitDefinitionId("g000uu6014")).Attack;

        Assert.That(actual, Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa6014"),
            NameTextId: new GlobalTextId("x000tg5314"),
            Type: UnitAttackType.Summon,
            Source: UnitAttackSource.Death,
            Initiative: 90,
            Accuracy: 100,
            Reach: UnitAttackReach.All,
            Damage: 0,
            Heal: 0,
            Level: 0,
            IsInfinite: true,
            SummonUnitIds:
            [
                new UnitDefinitionId("g000uu0083"),
                new UnitDefinitionId("g000uu0084"),
                new UnitDefinitionId("g000uu0085"),
                new UnitDefinitionId("g000uu0178"),
                new UnitDefinitionId("g000uu0174"),
                new UnitDefinitionId("g000uu0095"),
                new UnitDefinitionId("g000uu0181")
            ],
            TransformUnitIds: [],
            HasCriticalHit: false,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void GetGiveProtectionAttackTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitAttackDefinition actual = provider.GetAttack(new UnitAttackDefinitionId("g000aa8133"));

        Assert.That(actual, Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa8133"),
            NameTextId: new GlobalTextId("x160tgc258"),
            Type: UnitAttackType.GiveProtection,
            Source: UnitAttackSource.Life,
            Initiative: 10,
            Accuracy: 100,
            Reach: UnitAttackReach.Any,
            Damage: 0,
            Heal: 0,
            Level: 0,
            IsInfinite: false,
            SummonUnitIds: [],
            TransformUnitIds: [],
            HasCriticalHit: false,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds:
            [
                new UnitModifierDefinitionId("g000um0001"),
                new UnitModifierDefinitionId("g000um0016"),
                new UnitModifierDefinitionId("g000um0010"),
                new UnitModifierDefinitionId("g000um0005")
            ])));
    }

    [Test]
    public void GetCriticalAttackTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitAttackDefinition actual = provider.GetAttack(new UnitAttackDefinitionId("g000aa8017"));

        Assert.That(actual, Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa8017"),
            NameTextId: new GlobalTextId("x160tgc229"),
            Type: UnitAttackType.Damage,
            Source: UnitAttackSource.Weapon,
            Initiative: 35,
            Accuracy: 80,
            Reach: UnitAttackReach.Adjacent,
            Damage: 100,
            Heal: 0,
            Level: 0,
            IsInfinite: false,
            SummonUnitIds: [],
            TransformUnitIds: [],
            HasCriticalHit: true,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void GetUnitTransformOtherAttackTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitAttackDefinition actual = provider.GetUnit(new UnitDefinitionId("g000uu0067")).Attack;

        Assert.That(actual, Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa0067"),
            NameTextId: new GlobalTextId("x000tg5067"),
            Type: UnitAttackType.TransformEnemy,
            Source: UnitAttackSource.Mind,
            Initiative: 20,
            Accuracy: 80,
            Reach: UnitAttackReach.Any,
            Damage: 0,
            Heal: 0,
            Level: 0,
            IsInfinite: true,
            SummonUnitIds: [],
            TransformUnitIds: [new UnitDefinitionId("g000uu5034"), new UnitDefinitionId("g000uu6104")],
            HasCriticalHit: false,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void GetAlternativeAttacksTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitDefinition first = provider.GetUnit(new UnitDefinitionId("g000uu0171"));
        UnitDefinition second = provider.GetUnit(new UnitDefinitionId("g000uu0164"));

        Assert.That(first.Attack.AlternativeAttackId, Is.EqualTo(new UnitAttackDefinitionId("g000aa1171")));
        Assert.That(second.Attack.AlternativeAttackId, Is.EqualTo(new UnitAttackDefinitionId("g000aa1164")));
    }

    [Test]
    public void GetUnitUpgradesTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        IReadOnlyList<UnitUpgradeDefinition> upgrades = provider.GetUnitUpgrades(new UnitDefinitionId("G000UU0001"));

        Assert.That(upgrades, Is.EqualTo([
            new UnitUpgradeDefinition(
                new UnitDefinitionId("g000uu0001"),
                new UnitDefinitionId("g000uu0002"),
                new WorldPlayerBuildingDefinitionId("g000bb0001")),
            new UnitUpgradeDefinition(
                new UnitDefinitionId("g000uu0001"),
                new UnitDefinitionId("g000uu0004"),
                new WorldPlayerBuildingDefinitionId("g000bb0007"))
        ]));

        Assert.That(provider.GetUnitUpgrades(new UnitDefinitionId("g000uu0002")), Is.EqualTo([
            new UnitUpgradeDefinition(
                new UnitDefinitionId("g000uu0002"),
                new UnitDefinitionId("g000uu0003"),
                new WorldPlayerBuildingDefinitionId("g000bb0002"))
        ]));

        Assert.That(provider.GetUnitUpgrades(new UnitDefinitionId("INVALID")), Is.Empty);
    }

    [Test]
    public void GetUnitDynamicUpgradeTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitDynamicUpgradeDefinition dynamicUpgrade = provider.GetUnitDynamicUpgrade(new UnitDefinitionId("G000UU0001"));

        Assert.That(dynamicUpgrade, Is.EqualTo(new UnitDynamicUpgradeDefinition(
            new UnitDefinitionId("G000UU0001"),
            UpgradeChangeLevel: 10,
            new UnitDynamicUpgrade(
                MaxHitpoints: 10,
                Armor: 0,
                Regeneration: 0,
                Initiative: 0,
                Damage: 3,
                Heal: 0,
                Accuracy: 1,
                ExperienceKilled: 2,
                ExperienceNextLevel: 0,
                MovementPoints: 1,
                Negotiate: 0,
                PurchaseCost: new WorldResourceSet(Gold: 5, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
                ReviveCost: WorldResourceSet.Empty,
                HealCost: WorldResourceSet.Empty,
                TrainingCost: WorldResourceSet.Empty),
            new UnitDynamicUpgrade(
                MaxHitpoints: 5,
                Armor: 0,
                Regeneration: 0,
                Initiative: 0,
                Damage: 1,
                Heal: 0,
                Accuracy: 0,
                ExperienceKilled: 1,
                ExperienceNextLevel: 0,
                MovementPoints: 0,
                Negotiate: 0,
                PurchaseCost: new WorldResourceSet(Gold: 3, DeathMana: 0, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
                ReviveCost: WorldResourceSet.Empty,
                HealCost: WorldResourceSet.Empty,
                TrainingCost: WorldResourceSet.Empty))));
    }

    [Test]
    public void GetUnitNotFoundTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.Throws<GameDefinitionNotFoundException>(() => provider.GetUnit(new UnitDefinitionId("INVALID")));
    }

    [Test]
    public void GetUnitModifierTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9036"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6036"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.Forest,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9037")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9037"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6037"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.Water,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9032")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9032"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6032"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: new UnitStatModifier(-1, 0, 0),
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void GetUnitModifierStatsTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM0012")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM0012"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tgc012"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: new UnitStatModifier(20, 0, 0),
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM2007")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM2007"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6000"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: new UnitStatModifier(0, 15, 0),
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM0003")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM0003"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tgc003"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: new UnitStatModifier(0, 10, 0),
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM0002")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM0002"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tgc002"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: new UnitStatModifier(0, 10, 0),
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM0036")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM0036"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tgc036"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: new UnitStatModifier(0, 33, 0),
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM2503")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM2503"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6000"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: new UnitStatModifier(0, 20, 0),
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM7546")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM7546"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x160tgc474"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: true,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM7548")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM7548"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x160tgc488"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 10,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9031")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9031"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6031"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: new UnitStatModifier(1, 0, 0),
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM4015")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM4015"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6000"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: new UnitStatModifier(3, 0, 0),
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9035")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9035"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6035"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 10,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void GetUnitModifierDrainTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM2317")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM2317"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg8817"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 25,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void GetUnitModifierSeveralElementsTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM2306")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM2306"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6000"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: new UnitStatModifier(0, 25, 0),
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: new UnitStatModifier(0, 40, 0),
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void GetUnitModifierHitpointsTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9001")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9001"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6001"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: new UnitStatModifier(0, 20, 0),
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9002")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9002"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6002"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: new UnitStatModifier(0, -20, 0),
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM7545")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM7545"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x160tgc216"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: new UnitStatModifier(50, 0, 0),
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void GetUnitModifierNotFoundTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.Throws<GameDefinitionNotFoundException>(() => provider.GetUnitModifier(new UnitModifierDefinitionId("INVALID")));
    }

    [Test]
    public void GetItemTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        ItemDefinition actual = provider.GetItem(new ItemDefinitionId("G000IG0001"));

        Assert.That(actual, Is.EqualTo(new ItemDefinition(
            new ItemDefinitionId("G000IG0001"),
            new GlobalTextId("x000tg8001"),
            new GlobalTextId("x000tg8051"),
            ItemCategory.PotionRevive,
            new WorldResourceSet(400, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new ReviveItemEffect(),
            AnimationUnitId: new UnitDefinitionId("g000uu0150"))));
    }

    [Test]
    public void GetOrbItemTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        ItemDefinition actual = provider.GetItem(new ItemDefinitionId("G000IG9016"));

        Assert.That(actual, Is.EqualTo(new ItemDefinition(
            new ItemDefinitionId("G000IG9016"),
            new GlobalTextId("x000tg9116"),
            new GlobalTextId("x000tg9216"),
            ItemCategory.Orb,
            new WorldResourceSet(400, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new AttackItemEffect(new UnitAttackDefinitionId("g000aa9116")),
            AnimationUnitId: new UnitDefinitionId("g000uu0012"))));

        UnitAttackDefinition attack = provider.GetAttack(new UnitAttackDefinitionId("g000aa9116"));

        Assert.That(attack, Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa9116"),
            NameTextId: new GlobalTextId("x000tg9116"),
            Type: UnitAttackType.Heal,
            Source: UnitAttackSource.Life,
            Initiative: 50,
            Accuracy: 100,
            Reach: UnitAttackReach.Any,
            Damage: 0,
            Heal: 100,
            Level: 0,
            IsInfinite: true,
            SummonUnitIds: [],
            TransformUnitIds: [],
            HasCriticalHit: false,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void GetSummonTalismanItemTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        ItemDefinition actual = provider.GetItem(new ItemDefinitionId("G000IG9101"));

        Assert.That(actual, Is.EqualTo(new ItemDefinition(
            new ItemDefinitionId("G000IG9101"),
            new GlobalTextId("x000tg9301"),
            new GlobalTextId("x000tg9201"),
            ItemCategory.Talisman,
            new WorldResourceSet(200, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new AttackItemEffect(new UnitAttackDefinitionId("g000aa9101")),
            AnimationUnitId: new UnitDefinitionId("g000uu0153"))));

        UnitAttackDefinition attack = provider.GetAttack(new UnitAttackDefinitionId("g000aa9101"));

        Assert.That(attack, Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa9101"),
            NameTextId: new GlobalTextId("x000tg9101"),
            Type: UnitAttackType.Summon,
            Source: UnitAttackSource.Life,
            Initiative: 50,
            Accuracy: 100,
            Reach: UnitAttackReach.Any,
            Damage: 0,
            Heal: 0,
            Level: 0,
            IsInfinite: true,
            SummonUnitIds: [new UnitDefinitionId("g000uu0001")],
            TransformUnitIds: [],
            HasCriticalHit: false,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void GetScrollItemTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        ItemDefinition actual = provider.GetItem(new ItemDefinitionId("G000IG5007"));

        Assert.That(actual, Is.EqualTo(new ItemDefinition(
            new ItemDefinitionId("G000IG5007"),
            new GlobalTextId("x000tg8907"),
            new GlobalTextId("x000tg4207"),
            ItemCategory.Scroll,
            new WorldResourceSet(400, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new SpellItemEffect(new WorldSpellDefinitionId("g000ss0007"), WorldResourceSet.Empty),
            AnimationUnitId: null)));

        WorldSpellDefinition spell = provider.GetSpell(new WorldSpellDefinitionId("g000ss0007"));

        Assert.That(spell, Is.EqualTo(new WorldSpellDefinition(
            new WorldSpellDefinitionId("g000ss0007"),
            new GlobalTextId("x000tg4007"),
            new GlobalTextId("x000tg4207"),
            new GlobalTextId("x000tgc007"),
            WorldRace.Human,
            Level: 2,
            CastingCost: new WorldResourceSet(0, 0, 0, 200, 0, 0),
            PurchaseCost: new WorldResourceSet(400, 0, 0, 0, 0, 0),
            AreaRadius: 0,
            Effect: new WorldHealSpellEffect(Hitpoints: 30),
            AiType: WorldAiSpellType.All)));
    }

    [Test]
    public void GetWandItemTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        ItemDefinition actual = provider.GetItem(new ItemDefinitionId("G000IG6001"));

        Assert.That(actual, Is.EqualTo(new ItemDefinition(
            new ItemDefinitionId("G000IG6001"),
            new GlobalTextId("x000tg8601"),
            new GlobalTextId("x000tg4204"),
            ItemCategory.Wand,
            new WorldResourceSet(600, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new SpellItemEffect(
                new WorldSpellDefinitionId("g000ss0004"),
                new WorldResourceSet(0, 0, 0, 100, 0, 0)),
            AnimationUnitId: null)));
    }

    [Test]
    public void GetWeaponArtifactItemTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        ItemDefinition actual = provider.GetItem(new ItemDefinitionId("G000IG3019"));

        Assert.That(actual, Is.EqualTo(new ItemDefinition(
            new ItemDefinitionId("G000IG3019"),
            new GlobalTextId("x000tg8319"),
            new GlobalTextId("x000tg8369"),
            ItemCategory.Weapon,
            new WorldResourceSet(1500, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: new UnitAttackDefinitionId("g000aa9019"),
            Effect: null,
            AnimationUnitId: null)));

        UnitAttackDefinition attack = provider.GetAttack(new UnitAttackDefinitionId("g000aa9019"));

        Assert.That(attack, Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa9019"),
            NameTextId: new GlobalTextId("x000tg8819"),
            Type: UnitAttackType.Poison,
            Source: UnitAttackSource.Death,
            Initiative: 30,
            Accuracy: 80,
            Reach: UnitAttackReach.Any,
            Damage: 20,
            Heal: 0,
            Level: 0,
            IsInfinite: true,
            SummonUnitIds: [],
            TransformUnitIds: [],
            HasCriticalHit: false,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void GetWeaponModifierItemTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        ItemDefinition actual = provider.GetItem(new ItemDefinitionId("G000IG3017"));

        Assert.That(actual, Is.EqualTo(new ItemDefinition(
            new ItemDefinitionId("G000IG3017"),
            new GlobalTextId("x000tg8317"),
            new GlobalTextId("x000tg8367"),
            ItemCategory.Weapon,
            new WorldResourceSet(1500, 0, 0, 0, 0, 0),
            EquipmentModifierId: new UnitModifierDefinitionId("g000um2317"),
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null)));
    }

    [Test]
    public void GetItemNotFoundTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.Throws<GameDefinitionNotFoundException>(() => provider.GetItem(new ItemDefinitionId("INVALID")));
    }

    [Test]
    public void GetUnitLeaderAbilitiesTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetUnit(new UnitDefinitionId("g000uu0021")).LeaderAbilities,
            Is.EqualTo(LeaderAbility.WandScrollUse | LeaderAbility.OrbUse));

        Assert.That(provider.GetUnit(new UnitDefinitionId("G000UU0001")).LeaderAbilities, Is.EqualTo(LeaderAbility.None));
    }

    [Test]
    public void GetUnitMoveAbilityTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetUnit(new UnitDefinitionId("g000uu0096")).MoveAbility, Is.EqualTo(UnitMoveAbility.Flying));
        Assert.That(provider.GetUnit(new UnitDefinitionId("g000uu0019")).MoveAbility, Is.EqualTo(UnitMoveAbility.Flying));
        Assert.That(provider.GetUnit(new UnitDefinitionId("g000uu8009")).MoveAbility, Is.EqualTo(UnitMoveAbility.Plain | UnitMoveAbility.Forest));
        Assert.That(provider.GetUnit(new UnitDefinitionId("g000uu0044")).MoveAbility, Is.EqualTo(UnitMoveAbility.None));
        Assert.That(provider.GetUnit(new UnitDefinitionId("G000UU0001")).MoveAbility, Is.EqualTo(UnitMoveAbility.None));
    }

    [Test]
    public void GetUnitWardsForSeveralImmunitiesTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitWard[] expectedArchlichWards =
        [
            new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always)
        ];

        UnitWard[] expectedWraithWards =
        [
            new UnitAttackSourceWard(UnitAttackSource.Weapon, UnitWardCategory.Always),
            new UnitAttackSourceWard(UnitAttackSource.Death, UnitWardCategory.Always)
        ];

        Assert.That(provider.GetUnit(new UnitDefinitionId("g000uu0176")).Wards, Is.EqualTo(expectedArchlichWards));
        Assert.That(provider.GetUnit(new UnitDefinitionId("g000uu0085")).Wards, Is.EqualTo(expectedWraithWards));
    }

    [Test]
    public void GetUnitModifierWardsTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        UnitModifierDefinition actual = provider.GetUnitModifier(new UnitModifierDefinitionId("g000um0001"));

        UnitWard[] expected =
        [
            new UnitAttackSourceWard(UnitAttackSource.Air, UnitWardCategory.Once)
        ];

        Assert.That(actual.Effects.Wards, Is.EqualTo(expected));
    }

    [Test]
    public void GetPlayerBuildingTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        WorldPlayerBuildingDefinition actual = provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("G000BB0001"));

        Assert.That(actual, Is.EqualTo(new WorldPlayerBuildingDefinition(
            Id: new WorldPlayerBuildingDefinitionId("G000BB0001"),
            NameTextId: new GlobalTextId("x000tg1001"),
            DescriptionTextId: new GlobalTextId("x000tg1101"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Unit,
            UnitBranch: UnitBranch.Fighter,
            IsSideshow: false,
            Level: 2,
            Cost: new WorldResourceSet(200, 0, 0, 0, 0, 0),
            UnitIds: [new UnitDefinitionId("g000uu0002")]
        )));
    }

    [Test]
    public void GetGuildPlayerBuildingTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        WorldPlayerBuildingDefinition actual = provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("G000BB0025"));

        Assert.That(actual, Is.EqualTo(new WorldPlayerBuildingDefinition(
            Id: new WorldPlayerBuildingDefinitionId("G000BB0025"),
            NameTextId: new GlobalTextId("x000tg1025"),
            DescriptionTextId: new GlobalTextId("x000tg1125"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Guild,
            UnitBranch: null,
            IsSideshow: false,
            Level: 2,
            Cost: new WorldResourceSet(150, 0, 0, 0, 0, 0),
            UnitIds: []
        )));
    }

    [Test]
    public void GetSpellPlayerBuildingTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        WorldPlayerBuildingDefinition actual = provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("G000BB0024"));

        Assert.That(actual, Is.EqualTo(new WorldPlayerBuildingDefinition(
            Id: new WorldPlayerBuildingDefinitionId("G000BB0024"),
            NameTextId: new GlobalTextId("x000tg1024"),
            DescriptionTextId: new GlobalTextId("x000tg1124"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Spell,
            UnitBranch: null,
            IsSideshow: false,
            Level: 2,
            Cost: new WorldResourceSet(150, 0, 0, 0, 0, 0),
            UnitIds: []
        )));
    }

    [Test]
    public void GetPlayerBuildingUnitsTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(
            provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("G000BB0102")).UnitIds,
            Is.EqualTo([new UnitDefinitionId("g000uu8015")]));

        Assert.That(provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("G000BB0023")).UnitIds, Is.Empty);
    }

    [Test]
    public void PlayerBuildingDerivedSoldierTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id unitId = new("g000uu8015");

        Dictionary<Db.Id, Db.Unit> units = new(commonDb.Units)
        {
            [unitId] = commonDb.Units[unitId] with { BaseUnit = new Db.Id("g000uu0023") }
        };

        GlobalDatabase globalDb = commonDb with { Units = units };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(
            provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("G000BB0102")).UnitIds,
            Is.EqualTo([new UnitDefinitionId("g000uu8015")]));
    }

    [Test]
    public void PlayerBuildingSelfTransformFormTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id unitId = new("g000uu8015");
        Db.Id formId = new("g001uu8015");
        Db.Id attackId = new("g000aa9022");

        Dictionary<Db.Id, Db.Unit> units = new(commonDb.Units)
        {
            [formId] = commonDb.Units[unitId] with { UnitId = formId, AttackId = attackId }
        };

        List<Db.AttackSummonTransform> transforms =
        [
            .. commonDb.AttackSummonTransforms,
            new(attackId, unitId)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            Units = units,
            AttackSummonTransforms = transforms,
            AttackSummonTransformsByAttackId = transforms.ToLookup(transform => transform.AttackId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(
            provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("G000BB0102")).UnitIds,
            Is.EqualTo([new UnitDefinitionId("g000uu8015")]));
    }

    [Test]
    public void GetSideshowPlayerBuildingTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        WorldPlayerBuildingDefinition actual = provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("G000BB0022"));

        Assert.That(actual, Is.EqualTo(new WorldPlayerBuildingDefinition(
            Id: new WorldPlayerBuildingDefinitionId("G000BB0022"),
            NameTextId: new GlobalTextId("x000tg1022"),
            DescriptionTextId: new GlobalTextId("x000tg1122"),
            RequiredId: new WorldPlayerBuildingDefinitionId("g000bb0012"),
            Category: WorldPlayerBuildingCategory.Unit,
            UnitBranch: UnitBranch.Mage,
            IsSideshow: true,
            Level: 3,
            Cost: new WorldResourceSet(750, 0, 0, 0, 0, 0),
            UnitIds: [new UnitDefinitionId("g000uu0018")]
        )));
    }

    [Test]
    public void GetPlayerBuildingNotFoundTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.Throws<GameDefinitionNotFoundException>(() => provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("INVALID")));
    }

    [Test]
    public void GetCityTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        WorldCityDefinition actual = provider.GetCity(new WorldCityDefinitionId(WorldRace.Human, 1));

        Assert.That(actual, Is.EqualTo(new WorldCityDefinition(
            Id: new WorldCityDefinitionId(WorldRace.Human, 1),
            Level: 1,
            Regeneration: 10,
            VisionRadius: 5,
            UpgradeCost: new WorldResourceSet(150, 0, 0, 0, 0, 0),
            ProtectionModifierId: new UnitModifierDefinitionId("g000um3001")
        )));
    }

    [TestCase(1, 150)]
    [TestCase(2, 250)]
    [TestCase(3, 500)]
    [TestCase(4, 750)]
    [TestCase(5, 0)]
    public void GetCityUpgradeCostTest(int level, int gold)
    {
        GameDefinitionProvider provider = CreateProvider();

        WorldCityDefinition actual = provider.GetCity(new WorldCityDefinitionId(WorldRace.Human, level));

        Assert.That(actual.UpgradeCost, Is.EqualTo(new WorldResourceSet(gold, 0, 0, 0, 0, 0)));
    }

    [Test]
    public void GetCityNotFoundTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.Throws<GameDefinitionNotFoundException>(() => provider.GetCity(new WorldCityDefinitionId(WorldRace.Human, 99)));
    }

    [Test]
    public void GetRaceTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        WorldRaceDefinition actual = provider.GetRace(WorldRace.Human);

        Assert.That(actual.Race, Is.EqualTo(WorldRace.Human));
        Assert.That(actual.Income, Is.EqualTo(new WorldResourceSet(100, 0, 0, 25, 0, 0)));
        Assert.That(actual.NativeTerrain, Is.EqualTo(WorldMapTerrain.Human));
        Assert.That(actual.IsPlayable, Is.True);
        Assert.That(actual.Cities, Is.EquivalentTo([
            new WorldCityDefinitionId(WorldRace.Human, 1),
            new WorldCityDefinitionId(WorldRace.Human, 2),
            new WorldCityDefinitionId(WorldRace.Human, 3),
            new WorldCityDefinitionId(WorldRace.Human, 4),
            new WorldCityDefinitionId(WorldRace.Human, 5)
        ]));
        Assert.That(actual.Units, Is.EquivalentTo([
            new UnitDefinitionId("g000uu0001"),
            new UnitDefinitionId("g000uu0006"),
            new UnitDefinitionId("g000uu0008"),
            new UnitDefinitionId("g000uu0011"),
            new UnitDefinitionId("g000uu0018")
        ]));
        Assert.That(actual.Leaders, Is.EquivalentTo([
            new UnitDefinitionId("g000uu0019"),
            new UnitDefinitionId("g000uu0020"),
            new UnitDefinitionId("g000uu0021"),
            new UnitDefinitionId("g000uu0022"),
            new UnitDefinitionId("g000uu0023")
        ]));
    }

    [Test]
    public void RaceLeaderNamesTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(FormatLeaderNameCounts(provider), Is.EqualTo([
            "Human 30 male, 15 female",
            "Undead 29 male, 31 female",
            "Heretic 40 male, 20 female",
            "Dwarf 33 male, 8 female",
            "Neutral 1 male, 1 female",
            "Elf 23 male, 20 female"
        ]));
    }

    [Test]
    public void RaceLeaderNameSampleTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetRace(WorldRace.Human).MaleLeaderNameCount, Is.EqualTo(30));
        Assert.That(provider.GetRace(WorldRace.Human).FemaleLeaderNameCount, Is.EqualTo(15));
        Assert.That(provider.GetRace(WorldRace.Neutral).MaleLeaderNameCount, Is.EqualTo(1));
        Assert.That(provider.GetRace(WorldRace.Neutral).FemaleLeaderNameCount, Is.EqualTo(1));
    }

    [Test]
    public void GetRaceNotFoundTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.Throws<GameDefinitionNotFoundException>(() => provider.GetRace((WorldRace)99));
    }

    [Test]
    public void GetSpellTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetSpell(new WorldSpellDefinitionId("g000ss0001")), Is.EqualTo(
            new WorldSpellDefinition(
                new WorldSpellDefinitionId("g000ss0001"),
                new GlobalTextId("x000tg4001"),
                new GlobalTextId("x000tg4201"),
                new GlobalTextId("x000tgc001"),
                WorldRace.Human,
                Level: 1,
                CastingCost: new WorldResourceSet(0, 0, 0, 100, 0, 0),
                PurchaseCost: new WorldResourceSet(200, 0, 0, 0, 0, 0),
                AreaRadius: 0,
                Effect: new WorldBoostSpellEffect(new UnitModifierDefinitionId("g000um0001")),
                AiType: WorldAiSpellType.None)));
    }

    [Test]
    public void GetSpellAreaRadiusTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetSpell(new WorldSpellDefinitionId("g000ss0082")), Is.EqualTo(
            new WorldSpellDefinition(
                new WorldSpellDefinitionId("g000ss0082"),
                new GlobalTextId("x000tg4082"),
                new GlobalTextId("x000tg4282"),
                new GlobalTextId("x000tgc082"),
                WorldRace.Human,
                Level: 4,
                CastingCost: new WorldResourceSet(0, 0, 150, 300, 150, 0),
                PurchaseCost: new WorldResourceSet(1200, 0, 0, 0, 0, 0),
                AreaRadius: 2,
                Effect: new WorldHealSpellEffect(Hitpoints: 60),
                AiType: WorldAiSpellType.All)));
    }

    [Test]
    public void GetSpellNoAreaTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetSpell(new WorldSpellDefinitionId("g000ss0083")), Is.EqualTo(
            new WorldSpellDefinition(
                new WorldSpellDefinitionId("g000ss0083"),
                new GlobalTextId("x000tg4083"),
                new GlobalTextId("x000tg4283"),
                new GlobalTextId("x000tgc083"),
                WorldRace.Human,
                Level: 4,
                CastingCost: new WorldResourceSet(0, 0, 200, 400, 200, 0),
                PurchaseCost: new WorldResourceSet(1600, 0, 0, 0, 0, 0),
                AreaRadius: null,
                Effect: new WorldUnfogSpellEffect(),
                AiType: WorldAiSpellType.All)));
    }

    [Test]
    public void GetSpellResearchCostsTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        IReadOnlyDictionary<WorldSpellDefinitionId, WorldResourceSet> researchable = provider.GetSpellResearchCosts(new LordDefinitionId("g000LR0001"));

        Assert.That(FormatSpellResearchCosts(researchable), Is.EqualTo([
            "g000ss0001 G0:DM0:RM0:LM200:IM0:GM0",
            "g000ss0002 G0:DM0:RM0:LM200:IM0:GM0",
            "g000ss0003 G0:DM0:RM0:LM200:IM0:GM0",
            "g000ss0004 G0:DM0:RM0:LM200:IM0:GM0",
            "g000ss0005 G0:DM0:RM0:LM200:IM0:GM0",
            "g000ss0006 G0:DM0:RM0:LM400:IM0:GM0",
            "g000ss0007 G0:DM0:RM0:LM400:IM0:GM0",
            "g000ss0008 G0:DM0:RM0:LM400:IM0:GM0",
            "g000ss0009 G0:DM0:RM0:LM400:IM0:GM0",
            "g000ss0010 G0:DM0:RM0:LM400:IM0:GM0",
            "g000ss0011 G0:DM0:RM450:LM450:IM0:GM0",
            "g000ss0012 G0:DM0:RM450:LM450:IM0:GM0",
            "g000ss0013 G0:DM0:RM0:LM450:IM450:GM0",
            "g000ss0014 G0:DM0:RM450:LM450:IM0:GM0",
            "g000ss0015 G0:DM0:RM400:LM800:IM400:GM0",
            "g000ss0016 G0:DM0:RM300:LM800:IM600:GM0",
            "g000ss0017 G0:DM0:RM400:LM800:IM400:GM0",
            "g000ss0018 G0:DM600:RM350:LM1250:IM300:GM0",
            "g000ss0019 G0:DM400:RM350:LM1250:IM500:GM0",
            "g000ss0020 G0:DM300:RM500:LM1250:IM450:GM0",
            "g000ss0081 G0:DM0:RM680:LM680:IM0:GM0",
            "g000ss0082 G0:DM0:RM600:LM1200:IM600:GM0",
            "g000ss0083 G0:DM0:RM800:LM1600:IM800:GM0",
            "g000ss0084 G0:DM800:RM900:LM2500:IM800:GM0"
        ]));
    }

    [Test]
    public void GetSpellResearchCostsPerLordTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        GlobalDatabase globalDb = commonDb with
        {
            SpellResearches =
            [
                new Db.SpellResearch(new Db.Id("g000LR0001"), new Db.Id("g000ss0011"), new Db.ResourceSet(0, 0, 150, 150, 0, 0)),
                new Db.SpellResearch(new Db.Id("g000LR0002"), new Db.Id("g000ss0011"), new Db.ResourceSet(0, 0, 140, 120, 0, 0)),
                new Db.SpellResearch(new Db.Id("g000LR0003"), new Db.Id("g000ss0011"), new Db.ResourceSet(0, 0, 150, 0, 0, 0))
            ]
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                FormatSpellResearchCosts(provider.GetSpellResearchCosts(new LordDefinitionId("g000LR0001"))),
                Is.EqualTo(["g000ss0011 G0:DM0:RM150:LM150:IM0:GM0"]));
            Assert.That(
                FormatSpellResearchCosts(provider.GetSpellResearchCosts(new LordDefinitionId("g000LR0002"))),
                Is.EqualTo(["g000ss0011 G0:DM0:RM140:LM120:IM0:GM0"]));
            Assert.That(
                FormatSpellResearchCosts(provider.GetSpellResearchCosts(new LordDefinitionId("g000LR0003"))),
                Is.EqualTo(["g000ss0011 G0:DM0:RM150:LM0:IM0:GM0"]));
        }
    }

    [Test]
    public void GetSpellResearchCostsUnknownLordTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetSpellResearchCosts(new LordDefinitionId("g000LR9999")), Is.Empty);
    }

    [Test]
    public void UnknownSpellResearchLordTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        GlobalDatabase globalDb = commonDb with
        {
            SpellResearches = [new Db.SpellResearch(new Db.Id("g000LR9999"), new Db.Id("g000ss0011"), new Db.ResourceSet(0, 0, 150, 150, 0, 0))]
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Lord identifier 'g000LR9999' for spell 'g000ss0011' was not found."));
    }

    [Test]
    public void GetLeaderAbilityUnitModifierTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM4001")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM4001"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6000"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.WeaponArmorUse,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void GetLordTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetLord(new LordDefinitionId("G000LR0001")), Is.EqualTo(
            new LordDefinition(
                new LordDefinitionId("G000LR0001"),
                WorldRace.Human,
                LordCategory.Warrior,
                new GlobalTextId("x000tg3001"),
                new GlobalTextId("x000tg3101"),
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0002"),
                    new WorldPlayerBuildingDefinitionId("G000BB0003"),
                    new WorldPlayerBuildingDefinitionId("G000BB0004"),
                    new WorldPlayerBuildingDefinitionId("G000BB0005"),
                    new WorldPlayerBuildingDefinitionId("G000BB0006"),
                    new WorldPlayerBuildingDefinitionId("G000BB0007"),
                    new WorldPlayerBuildingDefinitionId("G000BB0008"),
                    new WorldPlayerBuildingDefinitionId("G000BB0009"),
                    new WorldPlayerBuildingDefinitionId("G000BB0010"),
                    new WorldPlayerBuildingDefinitionId("G000BB0011"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0013"),
                    new WorldPlayerBuildingDefinitionId("G000BB0014"),
                    new WorldPlayerBuildingDefinitionId("G000BB0015"),
                    new WorldPlayerBuildingDefinitionId("G000BB0016"),
                    new WorldPlayerBuildingDefinitionId("G000BB0017"),
                    new WorldPlayerBuildingDefinitionId("G000BB0018"),
                    new WorldPlayerBuildingDefinitionId("G000BB0019"),
                    new WorldPlayerBuildingDefinitionId("G000BB0020"),
                    new WorldPlayerBuildingDefinitionId("G000BB0021"),
                    new WorldPlayerBuildingDefinitionId("G000BB0022"),
                    new WorldPlayerBuildingDefinitionId("G000BB0023"),
                    new WorldPlayerBuildingDefinitionId("G000BB0024"),
                    new WorldPlayerBuildingDefinitionId("G000BB0025")
                ])));

        Assert.That(provider.GetLord(new LordDefinitionId("G000LR0002")), Is.EqualTo(
            new LordDefinition(
                new LordDefinitionId("G000LR0002"),
                WorldRace.Human,
                LordCategory.Guildmaster,
                new GlobalTextId("x000tg3002"),
                new GlobalTextId("x000tg3102"),
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0003"),
                    new WorldPlayerBuildingDefinitionId("G000BB0005"),
                    new WorldPlayerBuildingDefinitionId("G000BB0006"),
                    new WorldPlayerBuildingDefinitionId("G000BB0007"),
                    new WorldPlayerBuildingDefinitionId("G000BB0008"),
                    new WorldPlayerBuildingDefinitionId("G000BB0009"),
                    new WorldPlayerBuildingDefinitionId("G000BB0010"),
                    new WorldPlayerBuildingDefinitionId("G000BB0011"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0013"),
                    new WorldPlayerBuildingDefinitionId("G000BB0014"),
                    new WorldPlayerBuildingDefinitionId("G000BB0015"),
                    new WorldPlayerBuildingDefinitionId("G000BB0016"),
                    new WorldPlayerBuildingDefinitionId("G000BB0017"),
                    new WorldPlayerBuildingDefinitionId("G000BB0002"),
                    new WorldPlayerBuildingDefinitionId("G000BB0004"),
                    new WorldPlayerBuildingDefinitionId("G000BB0024"),
                    new WorldPlayerBuildingDefinitionId("G000BB0023"),
                    new WorldPlayerBuildingDefinitionId("G000BB0022"),
                    new WorldPlayerBuildingDefinitionId("G000BB0021"),
                    new WorldPlayerBuildingDefinitionId("G000BB0020"),
                    new WorldPlayerBuildingDefinitionId("G000BB0018"),
                    new WorldPlayerBuildingDefinitionId("G000BB0019"),
                    new WorldPlayerBuildingDefinitionId("G000BB0025")
                ])));

        Assert.That(provider.GetLord(new LordDefinitionId("G000LR0003")), Is.EqualTo(
            new LordDefinition(
                new LordDefinitionId("G000LR0003"),
                WorldRace.Human,
                LordCategory.Mage,
                new GlobalTextId("x000tg3003"),
                new GlobalTextId("x000tg3103"),
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0002"),
                    new WorldPlayerBuildingDefinitionId("G000BB0003"),
                    new WorldPlayerBuildingDefinitionId("G000BB0004"),
                    new WorldPlayerBuildingDefinitionId("G000BB0005"),
                    new WorldPlayerBuildingDefinitionId("G000BB0006"),
                    new WorldPlayerBuildingDefinitionId("G000BB0007"),
                    new WorldPlayerBuildingDefinitionId("G000BB0008"),
                    new WorldPlayerBuildingDefinitionId("G000BB0009"),
                    new WorldPlayerBuildingDefinitionId("G000BB0010"),
                    new WorldPlayerBuildingDefinitionId("G000BB0011"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0013"),
                    new WorldPlayerBuildingDefinitionId("G000BB0014"),
                    new WorldPlayerBuildingDefinitionId("G000BB0015"),
                    new WorldPlayerBuildingDefinitionId("G000BB0016"),
                    new WorldPlayerBuildingDefinitionId("G000BB0017"),
                    new WorldPlayerBuildingDefinitionId("G000BB0019"),
                    new WorldPlayerBuildingDefinitionId("G000BB0020"),
                    new WorldPlayerBuildingDefinitionId("G000BB0025"),
                    new WorldPlayerBuildingDefinitionId("G000BB0022"),
                    new WorldPlayerBuildingDefinitionId("G000BB0018"),
                    new WorldPlayerBuildingDefinitionId("G000BB0023"),
                    new WorldPlayerBuildingDefinitionId("G000BB0021"),
                    new WorldPlayerBuildingDefinitionId("G000BB0024")
                ])));
    }

    [Test]
    public void GetLeaderUpgradesTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        IReadOnlyList<LeaderUpgradeDefinition> upgrades = provider.GetLeaderUpgrades(new LordDefinitionId("G000LR0001"));

        Assert.That(FormatLeaderUpgrades(upgrades), Is.EqualTo([
            "2 90 g000um4001 x000tga001",
            "2 85 g000um4002 x000tga002",
            "2 85 g000um4003 x000tga003",
            "2 80 g000um4004 x000tga004",
            "3 99 g000um4006 x000tga006",
            "3 95 g000um4005 x000tga005",
            "3 85 g000um4007 x000tga007",
            "4 85 g000um4009 x000tga009",
            "4 60 g000um4008 x000tga008",
            "5 95 g000um4010 x000tga010",
            "5 70 g000um4011 x000tga011",
            "6 99 g000um4013 x000tga013",
            "6 80 g000um4012 x000tga012",
            "7 60 g000um4014 x000tga014",
            "7 60 g000um4015 x000tga015",
            "8 99 g000um4101 x000tga006",
            "8 80 g000um4016 x000tga016",
            "8 80 g000um4017 x000tga017",
            "9 80 g000um4018 x000tga018",
            "10 99 g000um4102 x000tga006",
            "10 80 g000um4019 x000tga019",
            "11 80 g000um4020 x000tga020",
            "12 80 g000um4021 x000tga021",
            "13 60 g000um4022 x000tga022",
            "14 80 g000um4023 x000tga023",
            "15 80 g000um4024 x000tga024",
            "15 80 g000um4103 x160tgc253"
        ]));
    }

    [Test]
    public void GetLeaderUpgradesUnknownLordTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(provider.GetLeaderUpgrades(new LordDefinitionId("INVALID")), Is.Empty);
    }

    [Test]
    public void GetSpellEffectsTest()
    {
        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        GameDefinitionProvider provider = new(globalDb, modId: null);

        Dictionary<string, int> countsByEffect = [];

        foreach (Db.Spell spell in globalDb.Spells.Values)
        {
            string name = provider.GetSpell(new WorldSpellDefinitionId(spell.SpellId)).Effect.GetType().Name;

            countsByEffect[name] = countsByEffect.GetValueOrDefault(name) + 1;
        }

        List<string> rows = [.. countsByEffect.OrderBy(entry => entry.Key).Select(entry => $"{entry.Key} {entry.Value}")];

        Assert.That(rows, Is.EqualTo([
            "WorldAttackSpellEffect 33",
            "WorldBoostSpellEffect 25",
            "WorldChangeTerrainSpellEffect 2",
            "WorldFogSpellEffect 4",
            "WorldHealSpellEffect 7",
            "WorldInvisibilitySpellEffect 2",
            "WorldRemoveRodSpellEffect 1",
            "WorldRestoreMovementSpellEffect 4",
            "WorldSummonStackSpellEffect 19",
            "WorldUnfogSpellEffect 3",
            "WorldWeakenSpellEffect 20"
        ]));
    }

    [Test]
    public void GetSpellAreasTest()
    {
        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        GameDefinitionProvider provider = new(globalDb, modId: null);

        List<string> radiusRows = [];
        List<Db.Id> allegianceScopedSpells = [];
        int singleTileCount = 0;

        foreach (Db.Spell spell in globalDb.Spells.Values)
        {
            int? areaRadius = provider.GetSpell(new WorldSpellDefinitionId(spell.SpellId)).AreaRadius;

            if (areaRadius is null)
            {
                allegianceScopedSpells.Add(spell.SpellId);
            }
            else if (areaRadius == 0)
            {
                singleTileCount++;
            }
            else
            {
                radiusRows.Add($"{spell.SpellId} radius {areaRadius}");
            }
        }

        Assert.That(radiusRows, Is.EqualTo([
            "g000ss0009 radius 2",
            "g000ss0030 radius 2",
            "g000ss0052 radius 3",
            "g000ss0068 radius 3",
            "g000ss0074 radius 4",
            "g000ss0081 radius 1",
            "g000ss0082 radius 2",
            "g000ss0085 radius 2",
            "g000ss0086 radius 2",
            "g000ss0089 radius 2",
            "g000ss0090 radius 2",
            "g000ss0091 radius 3",
            "g000ss0093 radius 1",
            "g000ss0094 radius 3",
            "g000ss0096 radius 3",
            "g000ss0107 radius 1",
            "g000ss0110 radius 1",
            "g000ss0112 radius 2",
            "g000ss0120 radius 3"
        ]));

        Assert.That(allegianceScopedSpells, Is.EqualTo([
            new Db.Id("g000ss0083"),
            new Db.Id("g000ss0084"),
            new Db.Id("g000ss0087"),
            new Db.Id("g000ss0088"),
            new Db.Id("g000ss0092"),
            new Db.Id("g000ss0095")
        ]));

        Assert.That(singleTileCount, Is.EqualTo(95));
    }

    [Test]
    public void GetThiefActionTest()
    {
        GameDefinitionProvider provider = CreateProvider();

        Assert.That(FormatThiefActions(provider), Is.EqualTo([
            "PoisonStack 90 X000TG0100 X000TG0120",
            "Spy 100 X000TG0101 X000TG0121",
            "StealItem 80 X000TG0102 X000TG0122",
            "Assassinate 70 X000TG0103 X000TG0123",
            "CounterfeitOrders 90 X000TG0104 X000TG0124",
            "Duel 100 X000TG0105 X000TG0125",
            "PoisonCity 90 X000TG0106 X000TG0126",
            "StealSpell 80 X000TG0107 X000TG0127",
            "Bribe 100 X000TG0108 X000TG0128",
            "StealGold 80 X000TG0109 X000TG0129",
            "StealMerchant 60 X000TG0110 X000TG0130",
            "StealMage 60 X000TG0111 X000TG0131",
            "SpyRuin 90 X000TG0112 X000TG0132",
            "RiotCity 100 X000TG0113 X000TG0133"
        ]));
        Assert.That(provider.TryGetThiefAction(WorldThiefActionType.StealMarket), Is.Null);
        Assert.That(provider.TryGetThiefAction(WorldThiefActionType.SabotageMarket), Is.Null);
    }

    [Test]
    public void PegasusKnightUpgradesTest()
    {
        GameDefinitionProvider provider = CreateProvider();
        IUnitStatsProvider stats = new UnitStatsProvider(provider, new GlobalVariables(), GameScenarioProvider.Empty.Definition);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, TestHelpers.SimpleMap(3, 1)) with
        {
            LordId = new LordDefinitionId("G000LR0001")
        };
        UnitDefinition leaderDefinition = provider.GetUnit(new UnitDefinitionId("g000uu0019"));
        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Level = 15 };

        IReadOnlyList<LeaderUpgradeDefinition> upgrades = LeaderUpgradeCalculator.GetAvailableUpgrades(player, leader, provider, stats, new GlobalVariables());

        Assert.That(FormatLeaderUpgrades(upgrades), Is.EqualTo([
            "2 85 g000um4002 x000tga002",
            "2 85 g000um4003 x000tga003",
            "2 80 g000um4004 x000tga004",
            "3 99 g000um4006 x000tga006",
            "3 95 g000um4005 x000tga005",
            "3 85 g000um4007 x000tga007",
            "4 85 g000um4009 x000tga009",
            "4 60 g000um4008 x000tga008",
            "5 95 g000um4010 x000tga010",
            "5 70 g000um4011 x000tga011",
            "6 99 g000um4013 x000tga013",
            "6 80 g000um4012 x000tga012",
            "7 60 g000um4014 x000tga014",
            "7 60 g000um4015 x000tga015",
            "8 99 g000um4101 x000tga006",
            "8 80 g000um4016 x000tga016",
            "8 80 g000um4017 x000tga017",
            "9 80 g000um4018 x000tga018",
            "10 99 g000um4102 x000tga006",
            "10 80 g000um4019 x000tga019",
            "12 80 g000um4021 x000tga021",
            "13 60 g000um4022 x000tga022",
            "14 80 g000um4023 x000tga023",
            "15 80 g000um4024 x000tga024",
            "15 80 g000um4103 x160tgc253"
        ]));
    }

    [Test]
    public void SeveralTransformUnitsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        List<Db.AttackSummonTransform> transforms =
        [
            .. commonDb.AttackSummonTransforms,
            new(attackId, new Db.Id("g000uu0001"))
        ];

        GlobalDatabase globalDb = commonDb with
        {
            AttackSummonTransforms = transforms,
            AttackSummonTransformsByAttackId = transforms.ToLookup(transform => transform.AttackId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).TransformUnitIds, Is.EqualTo([
            new UnitDefinitionId("g000uu5034"),
            new UnitDefinitionId("g000uu6104"),
            new UnitDefinitionId("g000uu0001")
        ]));
    }

    [Test]
    public void TransformSelfAttackReachTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9022");

        Dictionary<Db.Id, Db.Attack> attacks = new(commonDb.Attacks)
        {
            [attackId] = commonDb.Attacks[attackId] with { Reach = 1 }
        };

        GlobalDatabase globalDb = commonDb with { Attacks = attacks };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9022")), Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa9022"),
            NameTextId: new GlobalTextId("x000tg8822"),
            Type: UnitAttackType.TransformSelf,
            Source: UnitAttackSource.Life,
            Initiative: 30,
            Accuracy: 100,
            Reach: UnitAttackReach.Any,
            Damage: 0,
            Heal: 0,
            Level: 0,
            IsInfinite: true,
            SummonUnitIds: [],
            TransformUnitIds: [new UnitDefinitionId("g000uu0092")],
            HasCriticalHit: false,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void CustomAttackSourceTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackSources = new Dictionary<int, Db.AttackSource>(commonDb.AttackSources)
            {
                [8] = new(8, "L_MAGIC", new Db.Id("X150TA0622"), new Db.Color(192, 140, 240), new Db.Color(60, 10, 100))
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Source = 8 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Source, Is.EqualTo(new UnitAttackSource(8)));
        Assert.That(provider.GetAttackSource(new UnitAttackSource(8)), Is.EqualTo(new UnitAttackSourceDefinition(
            new UnitAttackSource(8),
            new GlobalTextId("X150TA0622"),
            new GameTextColor(192, 140, 240),
            new GameTextColor(60, 10, 100))));
    }

    [Test]
    public void UnknownAttackSourceTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Source = 8 }
            }
        };

        Assert.That(() => new GameDefinitionProvider(globalDb, modId: null), Throws.InstanceOf<KeyNotFoundException>());
    }

    [Test]
    public void CustomAttackReachTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        List<Db.AttackReachOffset> offsets =
        [
            new(4, 0, -1),
            new(4, 0, 1)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(4, "L_NEIGHBORS", new Db.Id("X005TA1003"), new Db.Id("X005TA1103"), true, 3, Db.AttackRangeType.Adjacent, Db.AttackAreaType.Pattern)
            },
            AttackReachOffsets = offsets,
            AttackReachOffsetsByReachId = offsets.ToLookup(offset => offset.ReachId),
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            true,
            UnitAttackRange.Adjacent,
            new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, -1), new UnitAttackAreaOffset(0, 1)], false),
            3,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void IncompleteAttackReachTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(4, "L_NEIGHBORS")
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        Assert.That(() => new GameDefinitionProvider(globalDb, modId: null), Throws.InstanceOf<InvalidDataException>());
    }

    [Test]
    public void BuildingCategoryTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id buildingId = new("g000bb0001");

        GlobalDatabase globalDb = commonDb with
        {
            BuildingCategories = new Dictionary<int, Db.BuildingCategory>(commonDb.BuildingCategories)
            {
                [5] = new(5, Db.BuildingType.Mage)
            },
            Buildings = new Dictionary<Db.Id, Db.Building>(commonDb.Buildings)
            {
                [buildingId] = commonDb.Buildings[buildingId] with { Category = 5 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        WorldPlayerBuildingDefinition building = provider.GetPlayerBuilding(new WorldPlayerBuildingDefinitionId("g000bb0001"));

        Assert.That(building.Category, Is.EqualTo(WorldPlayerBuildingCategory.Unit));
        Assert.That(building.UnitBranch, Is.EqualTo(UnitBranch.Mage));
        Assert.That(building.IsSideshow, Is.True);
    }

    [Test]
    public void AttackSourceTest()
    {
        GameDefinitionProvider provider = new(GlobalDatabaseLoader.Load(GameDataCommon.Path), modId: null);

        Assert.That(provider.GetAttackSource(UnitAttackSource.Fire), Is.EqualTo(new UnitAttackSourceDefinition(UnitAttackSource.Fire, null, null, null)));
    }

    [Test]
    public void UnknownAttackSourceDefinitionTest()
    {
        GameDefinitionProvider provider = new(GlobalDatabaseLoader.Load(GameDataCommon.Path), modId: null);

        Assert.That(() => provider.GetAttackSource(new UnitAttackSource(8)), Throws.InstanceOf<GameDefinitionNotFoundException>());
    }

    [Test]
    public void CustomAttackReachWithoutTextsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(4, "L_ALL_ENEMIES", Melee: false, MaxTargets: 6, Range: Db.AttackRangeType.Any, Area: Db.AttackAreaType.All)
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(false, UnitAttackRange.Any, new UnitAttackArea.All(), 6, null, null);

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void BuiltInAttackReachTextsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [3] = commonDb.AttackReaches[3] with { ReachText = new Db.Id("X005TA1056"), TargetText = new Db.Id("X005TA1156") }
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 3 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(UnitAttackReach.Adjacent));
    }

    [Test]
    public void AttackCriticalHitColumnsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa0069");

        GlobalDatabase globalDb = commonDb with
        {
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { CritHit = true, CritDamage = 255, CritPower = 75 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa0069")), Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa0069"),
            NameTextId: new GlobalTextId("x000tg5069"),
            Type: UnitAttackType.Damage,
            Source: UnitAttackSource.Weapon,
            Initiative: 50,
            Accuracy: 80,
            Reach: UnitAttackReach.Adjacent,
            Damage: 60,
            Heal: 0,
            Level: 0,
            IsInfinite: false,
            SummonUnitIds: [],
            TransformUnitIds: [],
            HasCriticalHit: true,
            CriticalHitDamagePercent: 255,
            CriticalHitAccuracy: 75,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void AttackDamageRatioColumnsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id additionalAttackId = new("g000aa0001");
        Db.Id repeatAttackId = new("g000aa0002");
        Db.Id splitAttackId = new("g000aa0069");

        GlobalDatabase globalDb = commonDb with
        {
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [additionalAttackId] = commonDb.Attacks[additionalAttackId] with { DamageRatio = 50 },
                [repeatAttackId] = commonDb.Attacks[repeatAttackId] with { DamageRatio = 50, DamageRatioRepeat = true },
                [splitAttackId] = commonDb.Attacks[splitAttackId] with { DamageSplit = true }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa0001")), Is.EqualTo(new UnitAttackDefinition(
                Id: new UnitAttackDefinitionId("g000aa0001"),
                NameTextId: new GlobalTextId("x000tg5001"),
                Type: UnitAttackType.Damage,
                Source: UnitAttackSource.Weapon,
                Initiative: 50,
                Accuracy: 80,
                Reach: UnitAttackReach.Adjacent,
                Damage: 25,
                Heal: 0,
                Level: 0,
                IsInfinite: false,
                SummonUnitIds: [],
                TransformUnitIds: [],
                HasCriticalHit: false,
                CriticalHitDamagePercent: null,
                CriticalHitAccuracy: null,
                DamageRatio: new UnitAttackDamageRatio.Additional(50),
                AlternativeAttackId: null,
                WardModifierIds: [])));
            Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa0002")), Is.EqualTo(new UnitAttackDefinition(
                Id: new UnitAttackDefinitionId("g000aa0002"),
                NameTextId: new GlobalTextId("x000tg5002"),
                Type: UnitAttackType.Damage,
                Source: UnitAttackSource.Weapon,
                Initiative: 50,
                Accuracy: 80,
                Reach: UnitAttackReach.Adjacent,
                Damage: 50,
                Heal: 0,
                Level: 0,
                IsInfinite: false,
                SummonUnitIds: [],
                TransformUnitIds: [],
                HasCriticalHit: false,
                CriticalHitDamagePercent: null,
                CriticalHitAccuracy: null,
                DamageRatio: new UnitAttackDamageRatio.Repeat(50),
                AlternativeAttackId: null,
                WardModifierIds: [])));
            Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa0069")), Is.EqualTo(new UnitAttackDefinition(
                Id: new UnitAttackDefinitionId("g000aa0069"),
                NameTextId: new GlobalTextId("x000tg5069"),
                Type: UnitAttackType.Damage,
                Source: UnitAttackSource.Weapon,
                Initiative: 50,
                Accuracy: 80,
                Reach: UnitAttackReach.Adjacent,
                Damage: 60,
                Heal: 0,
                Level: 0,
                IsInfinite: false,
                SummonUnitIds: [],
                TransformUnitIds: [],
                HasCriticalHit: false,
                CriticalHitDamagePercent: null,
                CriticalHitAccuracy: null,
                DamageRatio: new UnitAttackDamageRatio.Split(),
                AlternativeAttackId: null,
                WardModifierIds: [])));
        }
    }

    [Test]
    public void AttackEmptyDamageColumnsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa0069");

        GlobalDatabase globalDb = commonDb with
        {
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { CritHit = true, CritDamage = 0, CritPower = 0, DamageRatio = 0 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa0069")), Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa0069"),
            NameTextId: new GlobalTextId("x000tg5069"),
            Type: UnitAttackType.Damage,
            Source: UnitAttackSource.Weapon,
            Initiative: 50,
            Accuracy: 80,
            Reach: UnitAttackReach.Adjacent,
            Damage: 60,
            Heal: 0,
            Level: 0,
            IsInfinite: false,
            SummonUnitIds: [],
            TransformUnitIds: [],
            HasCriticalHit: true,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds: [])));
    }

    [Test]
    public void UnitModifierConditionalEffectsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id modifierId = new("G000UM9036");

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                modifierId,
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.HitpointsPercent, Db.UnitModifierComparisonType.Less, 35)],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Armor, Number: 10),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityDamage, Percent: 20),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Power, Percent: -5),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Initiative, Number: 15),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Regeneration, Percent: 30),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDrain, Percent: 25),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityHeal, Percent: 15, Number: 5),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ExperienceKilled, Percent: -10),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ExperienceNextLevel, Number: 40),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHit, CriticalHitDamage: 25, CriticalHitPower: 80),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHitDamage, Percent: 10),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHitPower, Number: 5),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ReduceLevelExperience, Number: 1000),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ReduceLevelCount, Number: 1),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ReduceLevelResistance, Percent: 50),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackSource, AttackSource: 4),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackReach, AttackReach: 3),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDamageRatio, Percent: 50),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDamageRatioBonus, Percent: 15),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDamageRatioRepeat),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackInfinite, AttackInfinite: true),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackInfiniteChance, Percent: 15),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackLevel, Number: 1),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackTwice, AttackTwice: false),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackProtection, Percent: 25),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.IgnoreAttackProtection),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Intimidation),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackChancePick, Percent: 100),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackWoundChancePick, Percent: 3),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.MaxCriticalHitDamage, Percent: 25),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.SummonLevel, Number: 2),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.DoppelgangerLevel, Number: 3),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.TransformSelfLevel, Number: 4),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.SummonExperience, Percent: 10),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.DoppelgangerExperience, Percent: -35),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.TransformSelfExperience, Percent: 20),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ExperienceGained, Percent: -20)
                ]),
            new(
                modifierId,
                [
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.LessOrEqual, 5)
                ],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Hitpoints, Percent: 5, Number: 1)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Conditions), Is.EqualTo(new UnitModifierCondition[][]
        {
            [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.Less, 35)],
            [
                new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 3),
                new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.LessOrEqual, 5)
            ]
        }));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects), Is.EqualTo(new UnitModifierEffects[]
        {
            new(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 30,
                Armor: new UnitStatModifier(10, 0, 0),
                Initiative: new UnitStatModifier(15, 0, 0),
                ExperienceKilled: new UnitStatModifier(0, -10, 0),
                ExperienceNextLevel: new UnitStatModifier(40, 0, 0),
                ExperienceGainedPercent: -20,
                Damage: new UnitStatModifier(0, 20, 0),
                Accuracy: new UnitStatModifier(0, -5, 0),
                Heal: new UnitStatModifier(5, 15, 0),
                DrainPercent: 25,
                CriticalHit: new UnitCriticalHit(DamagePercent: 25, Accuracy: 80),
                CriticalHitDamagePercent: 10,
                CriticalHitAccuracy: 5,
                MaxCriticalHitDamagePercent: 25,
                ReduceLevelExperience: 1000,
                ReduceLevelCount: 1,
                ReduceLevelResistancePercent: 50,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: UnitAttackSource.Fire,
                AttackReach: UnitAttackReach.Adjacent,
                AttackDamageRatioPercent: 50,
                AttackDamageRatioBonus: 15,
                RepeatAttackDamageRatio: true,
                AttackIsInfinite: true,
                AttackInfiniteChancePercent: 15,
                AttackLevelBonus: 1,
                AttacksTwice: false,
                AttackProtectionPercent: 25,
                IgnoreAttackProtection: true,
                CanBeIntimidated: true,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 100,
                AttackWoundChancePickPercent: 3,
                SummonLevelBonus: 2,
                DoppelgangerLevelBonus: 3,
                TransformSelfLevelBonus: 4,
                SummonExperiencePercent: 10,
                DoppelgangerExperiencePercent: -35,
                TransformSelfExperiencePercent: 20,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            new(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: new UnitStatModifier(0, 5, 0),
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: [])
        }));
        Assert.That(modifier with { ConditionalEffects = [] }, Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9036"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6036"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.Forest,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void UnsupportedUnitModifierConditionalEffectTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.VisionRadius, Number: 1)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier conditional effect 'VisionRadius' is not supported."));
    }

    [Test]
    public void UnitModifierConditionsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Hitpoints, Db.UnitModifierComparisonType.Less, 150),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Small),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Large),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.LeaderCategory, LeaderCategory: Db.LeaderType.Noble),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Unit, UnitId: new Db.Id("G000UU0001")),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.HasModifier, ModifierId: new Db.Id("G000UM9037")),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.NoLeaderAbility, Ability: Db.LeaderAbilityType.TalismanUse)
                ],
                [])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Conditions), Is.EqualTo(new UnitModifierCondition[][]
        {
            [
                new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Less, 150),
                new UnitModifierCondition.Size(IsLarge: false),
                new UnitModifierCondition.Size(IsLarge: true),
                new UnitModifierCondition.LeaderCategory(UnitLeaderCategory.Thief),
                new UnitModifierCondition.Unit(new UnitDefinitionId("G000UU0001")),
                new UnitModifierCondition.HasModifier(new UnitModifierDefinitionId("G000UM9037")),
                new UnitModifierCondition.NoLeaderAbility(LeaderAbility.TalismanUse)
            ]
        }));
    }

    [Test]
    public void IncompleteUnitModifierConditionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.HasModifier)],
                [])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Required game data field is missing."));
    }

    [Test]
    public void NativeModifiersTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        GlobalDatabase globalDb = commonDb with
        {
            UnitNativeModifiers =
            [
                new Db.UnitNativeModifier(new Db.Id("g000uu0001"), new Db.Id("g000um0002"), new Db.Id("g000um0003")),
                new Db.UnitNativeModifier(null, new Db.Id("g000um0001")),
                new Db.UnitNativeModifier(new Db.Id("g000uu0001"), new Db.Id("g000um0005"), null, new Db.Id("g000um0011")),
                new Db.UnitNativeModifier(new Db.Id("g000uu9999"), new Db.Id("g000um0012"))
            ]
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitDefinition unit = provider.GetUnit(new UnitDefinitionId("g000uu0001"));
        UnitDefinition otherUnit = provider.GetUnit(new UnitDefinitionId("g000uu0002"));

        Assert.That(unit.NativeModifierIds, Is.EqualTo([
            new UnitModifierDefinitionId("g000um0001"),
            new UnitModifierDefinitionId("g000um0002"),
            new UnitModifierDefinitionId("g000um0003"),
            new UnitModifierDefinitionId("g000um0005")
        ]));
        Assert.That(otherUnit.NativeModifierIds, Is.EqualTo([new UnitModifierDefinitionId("g000um0001")]));
    }

    [Test]
    public void UnknownNativeModifierTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        GlobalDatabase globalDb = commonDb with
        {
            UnitNativeModifiers = [new Db.UnitNativeModifier(new Db.Id("g000uu0001"), new Db.Id("g000um9999"))]
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Native unit modifier 'g000um9999' was not found."));
    }

    [Test]
    public void GroupModifiersTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitGroupModifier> groupModifiers =
        [
            new Db.UnitGroupModifier(new Db.Id("g000um0001"), new Db.Id("g000um0002"), []),
            new Db.UnitGroupModifier(new Db.Id("g000um0003"), new Db.Id("g000um0005"), []),
            new Db.UnitGroupModifier(new Db.Id("g000um0001"), new Db.Id("g000um0003"), [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Hitpoints, Db.UnitModifierComparisonType.LessOrEqual, 0)]),
            new Db.UnitGroupModifier(new Db.Id("g000um0001"), new Db.Id("g000um0003"), [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Hitpoints, Db.UnitModifierComparisonType.Greater, 0)], Db.UnitGroupModifierType.Behind),
            new Db.UnitGroupModifier(new Db.Id("g000um0001"), new Db.Id("g000um0005"), [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3), new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.Less, 4)], Db.UnitGroupModifierType.LineNeighbor),
            new Db.UnitGroupModifier(new Db.Id("g000um0001"), new Db.Id("g000um0005"), [], Db.UnitGroupModifierType.Self)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitGroupModifiers = groupModifiers,
            UnitGroupModifiersByBelongsToId = groupModifiers.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("g000um0001"));
        UnitModifierDefinition otherModifier = provider.GetUnitModifier(new UnitModifierDefinitionId("g000um0002"));

        Assert.That(modifier.GroupModifiers, Is.EqualTo([
            new UnitGroupModifier(UnitGroupModifierType.All, new UnitModifierDefinitionId("g000um0002"), []),
            new UnitGroupModifier(UnitGroupModifierType.All, new UnitModifierDefinitionId("g000um0003"), [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.LessOrEqual, 0)]),
            new UnitGroupModifier(UnitGroupModifierType.Behind, new UnitModifierDefinitionId("g000um0003"), [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)]),
            new UnitGroupModifier(UnitGroupModifierType.LineNeighbor, new UnitModifierDefinitionId("g000um0005"), [new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 3), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 4)]),
            new UnitGroupModifier(UnitGroupModifierType.Self, new UnitModifierDefinitionId("g000um0005"), [])
        ]).UsingPropertiesComparer());
        Assert.That(otherModifier.GroupModifiers, Is.Empty);
    }

    [Test]
    public void GroupModifierConditionsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitGroupModifier> groupModifiers =
        [
            new Db.UnitGroupModifier(
                new Db.Id("g000um0001"),
                new Db.Id("g000um0002"),
                [
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.BehindFrontLine),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Transformed)
                ],
                Db.UnitGroupModifierType.Self)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitGroupModifiers = groupModifiers,
            UnitGroupModifiersByBelongsToId = groupModifiers.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("g000um0001"));

        Assert.That(modifier.GroupModifiers.SelectMany(entry => entry.Conditions), Is.EqualTo(new UnitModifierCondition[]
        {
            new UnitModifierCondition.BehindFrontLine(),
            new UnitModifierCondition.Transformed()
        }));
    }

    [Test]
    public void UnknownGroupModifierTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitGroupModifier> groupModifiers = [new Db.UnitGroupModifier(new Db.Id("g000um0001"), new Db.Id("g000um9999"), [])];

        GlobalDatabase globalDb = commonDb with
        {
            UnitGroupModifiers = groupModifiers,
            UnitGroupModifiersByBelongsToId = groupModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Group unit modifier 'g000um9999' was not found."));
    }

    [TestCase(Db.UnitModifierConditionType.HitpointsPercent)]
    [TestCase(Db.UnitModifierConditionType.HasModifier)]
    [TestCase(Db.UnitModifierConditionType.NoModifier)]
    [TestCase(Db.UnitModifierConditionType.Armor)]
    [TestCase(Db.UnitModifierConditionType.AttackReach)]
    public void UnsupportedGroupModifierConditionTest(Db.UnitModifierConditionType type)
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitGroupModifier> groupModifiers = [new Db.UnitGroupModifier(new Db.Id("g000um0001"), new Db.Id("g000um0002"), [new Db.UnitModifierCondition(type)])];

        GlobalDatabase globalDb = commonDb with
        {
            UnitGroupModifiers = groupModifiers,
            UnitGroupModifiersByBelongsToId = groupModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo($"Group unit modifier condition '{type}' is not supported."));
    }

    [Test]
    public void AttackReachPierceTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(4, "L_UNCOVERED", new Db.Id("X005TA1003"), new Db.Id("X005TA1103"), true, 6, Db.AttackRangeType.AdjacentUncovered, Db.AttackAreaType.Pierce, Pierce: 50, InnerArea: Db.AttackAreaType.AllReachable)
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            true,
            UnitAttackRange.AdjacentUncovered,
            new UnitAttackArea.Pierce(50, new UnitAttackArea.AllReachable()),
            6,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void AttackReachBothLinesTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        List<Db.AttackReachOffset> offsets =
        [
            new(4, 0, 1)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(4, "L_SPLASH", new Db.Id("X005TA1003"), new Db.Id("X005TA1103"), false, 2, Db.AttackRangeType.Any, Db.AttackAreaType.Pattern, BothLines: true)
            },
            AttackReachOffsets = offsets,
            AttackReachOffsetsByReachId = offsets.ToLookup(offset => offset.ReachId),
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            false,
            UnitAttackRange.Any,
            new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, 1)], true),
            2,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void AttackReachRandomPickTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(
                    4,
                    "L_ONE_ADJ_TO_TARGET",
                    new Db.Id("X005TA1003"),
                    new Db.Id("X005TA1103"),
                    true,
                    2,
                    Db.AttackRangeType.Adjacent,
                    Db.AttackAreaType.RandomPick,
                    PickType: Db.AttackPickType.LineNeighbor,
                    PickCount: 1,
                    PickChain: false,
                    PickWeight: 1)
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            true,
            UnitAttackRange.Adjacent,
            new UnitAttackArea.RandomPick(UnitAttackPickType.LineNeighbor, 1, null, false, 1),
            2,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void AttackReachWhenWoundedTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(
                    4,
                    "L_FURY",
                    new Db.Id("X005TA1003"),
                    new Db.Id("X005TA1103"),
                    true,
                    3,
                    Db.AttackRangeType.Adjacent,
                    Db.AttackAreaType.WhenWounded,
                    WoundHitpoints: 50,
                    InnerArea: Db.AttackAreaType.AllReachable)
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            true,
            UnitAttackRange.Adjacent,
            new UnitAttackArea.WhenWounded(50, new UnitAttackArea.AllReachable()),
            3,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void AttackReachRandomPickLevelsPerCountTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(
                    4,
                    "L_R_ADD_PER_3_LEVEL",
                    new Db.Id("X005TA1003"),
                    new Db.Id("X005TA1103"),
                    false,
                    2,
                    Db.AttackRangeType.Any,
                    Db.AttackAreaType.RandomPick,
                    PickType: Db.AttackPickType.Any,
                    PickCount: 1,
                    PickLevels: 3,
                    PickChain: false,
                    PickWeight: 2)
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            false,
            UnitAttackRange.Any,
            new UnitAttackArea.RandomPick(UnitAttackPickType.Any, 1, 3, false, 2),
            2,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void AttackReachSlowerUnitsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(
                    4,
                    "L_M_ADD_PER_INI",
                    new Db.Id("X005TA1003"),
                    new Db.Id("X005TA1103"),
                    true,
                    2,
                    Db.AttackRangeType.Adjacent,
                    Db.AttackAreaType.SlowerUnits,
                    LevelChance: 5,
                    LevelChanceMax: 50)
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            true,
            UnitAttackRange.Adjacent,
            new UnitAttackArea.SlowerUnits(5, 50),
            2,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void GiveProtectionAttackWardsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa8133");

        GlobalDatabase globalDb = commonDb with
        {
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with
                {
                    Ward5 = new Db.Id("g000um0002"),
                    Ward6 = new Db.Id("g000um0003"),
                    Ward7 = new Db.Id("g000um0004"),
                    Ward8 = new Db.Id("g000um0006")
                }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackDefinition actual = provider.GetAttack(new UnitAttackDefinitionId("g000aa8133"));

        Assert.That(actual, Is.EqualTo(new UnitAttackDefinition(
            Id: new UnitAttackDefinitionId("g000aa8133"),
            NameTextId: new GlobalTextId("x160tgc258"),
            Type: UnitAttackType.GiveProtection,
            Source: UnitAttackSource.Life,
            Initiative: 10,
            Accuracy: 100,
            Reach: UnitAttackReach.Any,
            Damage: 0,
            Heal: 0,
            Level: 0,
            IsInfinite: false,
            SummonUnitIds: [],
            TransformUnitIds: [],
            HasCriticalHit: false,
            CriticalHitDamagePercent: null,
            CriticalHitAccuracy: null,
            DamageRatio: new UnitAttackDamageRatio.Additional(100),
            AlternativeAttackId: null,
            WardModifierIds:
            [
                new UnitModifierDefinitionId("g000um0001"),
                new UnitModifierDefinitionId("g000um0016"),
                new UnitModifierDefinitionId("g000um0010"),
                new UnitModifierDefinitionId("g000um0005"),
                new UnitModifierDefinitionId("g000um0002"),
                new UnitModifierDefinitionId("g000um0003"),
                new UnitModifierDefinitionId("g000um0004"),
                new UnitModifierDefinitionId("g000um0006")
            ])));
    }

    [Test]
    public void UnitModifierConditionalWardsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.HitpointsPercent, Db.UnitModifierComparisonType.Less, 35)],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Immunity, Immunity: 4, ImmunityType: Db.ImmunityType.Once),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ImmunityClass, ImmunityClass: Db.AttackType.Paralyze, ImmunityClassType: Db.ImmunityType.Always)
                ])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Wards), Is.EqualTo(new UnitWard[][]
        {
            [
                new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once),
                new UnitAttackClassWard(UnitAttackType.Paralyze, UnitWardCategory.Always)
            ]
        }));
    }

    [Test]
    public void IncompleteUnitModifierConditionalWardTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.HitpointsPercent, Db.UnitModifierComparisonType.Less, 35)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Immunity, Immunity: 4)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier source immunity is incomplete."));
    }

    [Test]
    public void LeaderUpgradeLeaderCategoryTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.LeaderUpgrade> leaderUpgrades =
        [
            new Db.LeaderUpgrade(new Db.Id("g000LR0001"), new Db.Id("g000um4008"), 4, "x000tga008", "x000tga108", 80),
            new Db.LeaderUpgrade(new Db.Id("g000LR0001"), new Db.Id("g000um4009"), 6, "x000tga009", "x000tga109", 85, LeaderCategory: Db.LeaderType.Rod)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            LeaderUpgrades = leaderUpgrades,
            LeaderUpgradesByBelongsToId = leaderUpgrades.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetLeaderUpgrades(new LordDefinitionId("G000LR0001")), Is.EqualTo([
            new LeaderUpgradeDefinition(
                new LordDefinitionId("G000LR0001"),
                new UnitModifierDefinitionId("G000UM4008"),
                MinLevel: 4,
                LeaderCategory: null,
                Priority: 80,
                new GlobalTextId("x000tga008"),
                new GlobalTextId("x000tga108")),
            new LeaderUpgradeDefinition(
                new LordDefinitionId("G000LR0001"),
                new UnitModifierDefinitionId("G000UM4009"),
                MinLevel: 6,
                LeaderCategory: UnitLeaderCategory.Rod,
                Priority: 85,
                new GlobalTextId("x000tga009"),
                new GlobalTextId("x000tga109"))
        ]));
    }

    [Test]
    public void WorldModifiersTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitWorldModifier> worldModifiers =
        [
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Lord, new Db.Id("g000um0002"), LordCategory: Db.LordType.Diplomat),
            new Db.UnitWorldModifier(new Db.Id("g000um0003"), Db.UnitWorldModifierConditionType.Fortification, new Db.Id("g000um0005")),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Terrain, new Db.Id("g000um0003"), Terrain: Db.TerrainType.Undead),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Ground, new Db.Id("g000um0003"), Ground: Db.GroundType.Forest),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Ground, new Db.Id("g000um0005"), Ground: Db.GroundType.Water),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Fortification, new Db.Id("g000um0005")),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Fortification, new Db.Id("g000um0003"), Race: Db.RaceType.Elf),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Position, new Db.Id("g000um0005"), Position: 3),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Pick, new Db.Id("g000um0003")),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Nearby, new Db.Id("g000um0005"), NearbyModifierId: new Db.Id("g000um0002"), Radius: 4, IsHostile: true),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.EquipmentOccupied, new Db.Id("g000um0005"), Slots: [Db.LeaderEquipmentSlotType.Banner]),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.EquipmentItem, new Db.Id("g000um0005"), Slots: [Db.LeaderEquipmentSlotType.Artifact2, Db.LeaderEquipmentSlotType.Artifact1], ItemId: new Db.Id("g000ig2001")),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.EquipmentEmpty, new Db.Id("g000um0005"), Slots: [Db.LeaderEquipmentSlotType.Boots]),
            new Db.UnitWorldModifier(
                new Db.Id("g000um0001"),
                Db.UnitWorldModifierConditionType.EquipmentValue,
                new Db.Id("g000um0002"),
                Slots: [Db.LeaderEquipmentSlotType.Artifact1, Db.LeaderEquipmentSlotType.Tome],
                Gold: 3000),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.TotalExperience, new Db.Id("g000um0003"), Experience: 2000),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Pick, new Db.Id("g000um0005")),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.OwnTerrain, new Db.Id("g000um0002")),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Ruin, new Db.Id("g000um0003")),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.NearbyRuin, new Db.Id("g000um0005"), Radius: 1),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.NearbyFortification, new Db.Id("g000um0002"), Radius: 2),
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.NearbyResourceNode, new Db.Id("g000um0003"), Radius: 3),
            new Db.UnitWorldModifier(
                new Db.Id("g000um0001"),
                Db.UnitWorldModifierConditionType.ScenarioVariable,
                new Db.Id("g000um0003"),
                VariableName: "ARMOR_FLAT",
                IgnoredByModifierIds: [new Db.Id("g000um0002"), new Db.Id("g000um0005")])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitWorldModifiers = worldModifiers,
            UnitWorldModifiersByBelongsToId = worldModifiers.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("g000um0001"));
        UnitModifierDefinition otherModifier = provider.GetUnitModifier(new UnitModifierDefinitionId("g000um0002"));

        Assert.That(modifier.WorldModifiers, Is.EqualTo([
            new UnitWorldModifier(new UnitWorldModifierCondition.Lord(LordCategory.Guildmaster), new UnitModifierDefinitionId("g000um0002")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Terrain(WorldMapTerrain.Undead), new UnitModifierDefinitionId("g000um0003")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Feature(WorldMapFeature.Forest), new UnitModifierDefinitionId("g000um0003")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Terrain(WorldMapTerrain.Water), new UnitModifierDefinitionId("g000um0005")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Fortification(OwnerRace: null), new UnitModifierDefinitionId("g000um0005")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Fortification(WorldRace.Elf), new UnitModifierDefinitionId("g000um0003")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Position(GridPosition.BackCenter), new UnitModifierDefinitionId("g000um0005")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Pick(0, 2), new UnitModifierDefinitionId("g000um0003")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Nearby(new UnitModifierDefinitionId("g000um0002"), 4, true), new UnitModifierDefinitionId("g000um0005")),
            new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentOccupied([LeaderEquipmentSlot.Banner]), new UnitModifierDefinitionId("g000um0005")),
            new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentItem([LeaderEquipmentSlot.Artifact2, LeaderEquipmentSlot.Artifact1], new ItemDefinitionId("g000ig2001")), new UnitModifierDefinitionId("g000um0005")),
            new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentEmpty([LeaderEquipmentSlot.Boots]), new UnitModifierDefinitionId("g000um0005")),
            new UnitWorldModifier(
                new UnitWorldModifierCondition.EquipmentValue([LeaderEquipmentSlot.Artifact1, LeaderEquipmentSlot.Tome], 3000),
                new UnitModifierDefinitionId("g000um0002")),
            new UnitWorldModifier(new UnitWorldModifierCondition.TotalExperience(2000), new UnitModifierDefinitionId("g000um0003")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Pick(1, 2), new UnitModifierDefinitionId("g000um0005")),
            new UnitWorldModifier(new UnitWorldModifierCondition.OwnTerrain(), new UnitModifierDefinitionId("g000um0002")),
            new UnitWorldModifier(new UnitWorldModifierCondition.Ruin(), new UnitModifierDefinitionId("g000um0003")),
            new UnitWorldModifier(new UnitWorldModifierCondition.NearbyRuin(1), new UnitModifierDefinitionId("g000um0005")),
            new UnitWorldModifier(new UnitWorldModifierCondition.NearbyFortification(2), new UnitModifierDefinitionId("g000um0002")),
            new UnitWorldModifier(new UnitWorldModifierCondition.NearbyResourceNode(3), new UnitModifierDefinitionId("g000um0003")),
            new UnitWorldModifier(
                new UnitWorldModifierCondition.ScenarioVariable(
                    "ARMOR_FLAT",
                    [new UnitModifierDefinitionId("g000um0002"), new UnitModifierDefinitionId("g000um0005")]),
                new UnitModifierDefinitionId("g000um0003"))
        ]));
        Assert.That(otherModifier.WorldModifiers, Is.Empty);
    }

    [Test]
    public void UnknownWorldModifierTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitWorldModifier> worldModifiers =
        [
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Fortification, new Db.Id("g000um9999"))
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitWorldModifiers = worldModifiers,
            UnitWorldModifiersByBelongsToId = worldModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("World unit modifier 'g000um9999' was not found."));
    }

    [Test]
    public void LeadershipUnderHitpointsConditionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Hitpoints, Db.UnitModifierComparisonType.Less, 35)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Leadership, Number: 1)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier conditional effect is invalid."));
    }

    [Test]
    public void WeakenSpellResistanceTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierItem> items =
        [
            .. commonDb.UnitModifierItems,
            new Db.UnitModifierItem(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.WeakenSpellResistance, Percent: 20, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: null)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierItems = items,
            UnitModifierItemsByBelongsToId = items.ToLookup(item => item.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("g000um2015")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("g000um2015"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6000"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: new UnitStatModifier(0, 30, 0),
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 20,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void UnitModifierAttackStatusUnitsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3)],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackStatusUnits, Percent: 100, AttackClass: Db.AttackType.Poison),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackStatusUnits, Percent: 50, AttackClass: Db.AttackType.ReduceInitiative)
                ])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.AttackStatusUnits), Is.EqualTo(new UnitAttackStatusUnits[][]
        {
            [
                new UnitAttackStatusUnits(UnitAttackType.Poison, 100),
                new UnitAttackStatusUnits(UnitAttackType.ReduceInitiative, 50)
            ]
        }));
    }

    [Test]
    public void UnitModifierChancesTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3)],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ModifierChance, Percent: 10, ModifierId: new Db.Id("G000UM9037")),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ModifierChance, Percent: 100, ModifierId: new Db.Id("G000UM9038"))
                ])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.ModifierChances), Is.EqualTo(new UnitModifierChance[][]
        {
            [
                new UnitModifierChance(new UnitModifierDefinitionId("G000UM9037"), 10),
                new UnitModifierChance(new UnitModifierDefinitionId("G000UM9038"), 100)
            ]
        }));
    }

    [Test]
    public void UnitModifierSecondaryAttackEffectsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Power, Number: 10),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDamageRatio, Percent: 50),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDamageRatioBonus, Percent: -5),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDamageRatioRepeat)
                ],
                IsSecondaryAttack: true,
                IsWoundScaled: false),
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Power, Number: 5)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.IsSecondaryAttack), Is.EqualTo([true, false]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Accuracy), Is.EqualTo([new UnitStatModifier(10, 0, 0), new UnitStatModifier(5, 0, 0)]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.AttackDamageRatioPercent), Is.EqualTo(new int?[] { 50, null }));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.AttackDamageRatioBonus), Is.EqualTo([-5, 0]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.RepeatAttackDamageRatio), Is.EqualTo([true, false]));
    }

    [Test]
    public void UnsupportedUnitModifierSecondaryAttackEffectTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Armor, Number: 10)],
                IsSecondaryAttack: true,
                IsWoundScaled: false)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier secondary attack effect 'Armor' is not supported."));
    }

    [Test]
    public void UnknownNearbyModifierTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitWorldModifier> worldModifiers =
        [
            new(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.Nearby, new Db.Id("g000um0005"), NearbyModifierId: new Db.Id("g000um9999"), Radius: 4, IsHostile: false)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitWorldModifiers = worldModifiers,
            UnitWorldModifiersByBelongsToId = worldModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Nearby unit modifier 'g000um9999' was not found."));
    }

    [Test]
    public void UnitModifierAttackTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Attack, AttackId: new Db.Id("g000aa0001"))]),
            new(
                new Db.Id("G000UM9036"),
                [],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Attack, AttackId: new Db.Id("g000aa0002"))],
                IsSecondaryAttack: true,
                IsWoundScaled: false)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.IsSecondaryAttack), Is.EqualTo([false, true]));
        Assert.That(
            modifier.ConditionalEffects.Select(entry => entry.Effects.AttackId),
            Is.EqualTo([new UnitAttackDefinitionId("G000AA0001"), new UnitAttackDefinitionId("G000AA0002")]));
    }

    [Test]
    public void MissingUnitModifierAttackTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Attack, AttackId: new Db.Id("g000aa9999"))])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier attack 'g000aa9999' was not found."));
    }
    [Test]
    public void NegotiateTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierItem> items =
        [
            .. commonDb.UnitModifierItems,
            new Db.UnitModifierItem(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.Negotiate, Percent: null, Number: 15, Ability: null, Immunity: null, ImmunityType: null, Move: null)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierItems = items,
            UnitModifierItemsByBelongsToId = items.ToLookup(item => item.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("g000um2015")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("g000um2015"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6000"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: new UnitStatModifier(15, 0, 0),
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: new UnitStatModifier(0, 30, 0),
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void UnitModifierAttackConversionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackConversion, AttackConversion: Db.AttackConversionType.Damage)]),
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackConversion, AttackConversion: Db.AttackConversionType.DrainLife)]),
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackConversion, AttackConversion: Db.AttackConversionType.DrainLifeOverflow)]),
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackConversion, AttackConversion: Db.AttackConversionType.Heal)]),
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackConversion, AttackConversion: Db.AttackConversionType.Curse)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(
            modifier.ConditionalEffects.Select(entry => entry.Effects.AttackConversion),
            Is.EqualTo([
                UnitAttackConversionType.Damage,
                UnitAttackConversionType.DrainLife,
                UnitAttackConversionType.DrainLifeOverflow,
                UnitAttackConversionType.Heal,
                UnitAttackConversionType.Curse
            ]));
    }

    [Test]
    public void MissingUnitModifierAttackConversionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackConversion)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier attack conversion is missing."));
    }

    [Test]
    public void UnitModifierCompoundTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Hitpoints, Percent: 20, Number: 1, Compound: true),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityDamage, Percent: 10, Compound: true),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityDamage, Percent: 5),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Power, Percent: -10, Compound: true)
                ])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Hitpoints), Is.EqualTo([new UnitStatModifier(0, 0, 20)]));
            Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Damage), Is.EqualTo([new UnitStatModifier(0, 5, 10)]));
            Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Accuracy), Is.EqualTo([new UnitStatModifier(0, 0, -10)]));
        }
    }

    [Test]
    public void FlatHitpointsCompoundTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Hitpoints, Percent: 20, Number: 0, Compound: true)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier compound is invalid."));
    }

    [Test]
    public void RepeatedCompoundTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityDamage, Percent: 10, Compound: true),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityDamage, Percent: 10, Compound: true)
                ])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier compound is invalid."));
    }

    [Test]
    public void UnknownEquipmentItemTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitWorldModifier> worldModifiers =
        [
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.EquipmentItem, new Db.Id("g000um0005"), Slots: [Db.LeaderEquipmentSlotType.Artifact1], ItemId: new Db.Id("g000ig9999"))
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitWorldModifiers = worldModifiers,
            UnitWorldModifiersByBelongsToId = worldModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Equipment item 'g000ig9999' was not found."));
    }

    [Test]
    public void EquipmentEmptyWithoutSlotsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitWorldModifier> worldModifiers =
        [
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.EquipmentEmpty, new Db.Id("g000um0005"))
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitWorldModifiers = worldModifiers,
            UnitWorldModifiersByBelongsToId = worldModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Required game data field is missing."));
    }

    [Test]
    public void EquipmentValueWithoutSlotsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitWorldModifier> worldModifiers =
        [
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.EquipmentValue, new Db.Id("g000um0002"), Gold: 3000)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitWorldModifiers = worldModifiers,
            UnitWorldModifiersByBelongsToId = worldModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Required game data field is missing."));
    }

    [Test]
    public void EquipmentValueWithoutGoldTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitWorldModifier> worldModifiers =
        [
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.EquipmentValue, new Db.Id("g000um0002"), Slots: [Db.LeaderEquipmentSlotType.Banner])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitWorldModifiers = worldModifiers,
            UnitWorldModifiersByBelongsToId = worldModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Required game data field is missing."));
    }

    [Test]
    public void UnitModifierFractionalPercentTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Hitpoints, Percent: -7.5m, Number: 1),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityDamage, Percent: 2.5m),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityDamage, Percent: 10)
                ])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Hitpoints), Is.EqualTo([new UnitStatModifier(0, -7.5m, 0)]));
            Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Damage), Is.EqualTo([new UnitStatModifier(0, 12.5m, 0)]));
        }
    }

    [Test]
    public void FlatHitpointsFractionalPercentTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Hitpoints, Percent: 7.5m, Number: 0)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier percent is invalid."));
    }

    [Test]
    public void DrainFractionalPercentTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackDrain, Percent: 7.5m)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier percent is invalid."));
    }

    [Test]
    public void CompoundFractionalPercentTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityDamage, Percent: 7.5m, Compound: true)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier percent is invalid."));
    }

    [Test]
    public void EquipmentItemWithoutItemTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitWorldModifier> worldModifiers =
        [
            new Db.UnitWorldModifier(new Db.Id("g000um0001"), Db.UnitWorldModifierConditionType.EquipmentItem, new Db.Id("g000um0005"), Slots: [Db.LeaderEquipmentSlotType.Artifact1])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitWorldModifiers = worldModifiers,
            UnitWorldModifiersByBelongsToId = worldModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Required game data field is missing."));
    }

    [Test]
    public void UnitModifierWoundScaledEffectsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Power, Number: 100)],
                IsSecondaryAttack: true,
                IsWoundScaled: true),
            new(
                new Db.Id("G000UM9036"),
                [],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHitDamage, Percent: 50)],
                IsWoundScaled: true),
            new(
                new Db.Id("G000UM9036"),
                [],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHitDamage, Percent: 5)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.IsWoundScaled), Is.EqualTo([true, true, false]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.IsSecondaryAttack), Is.EqualTo([true, false, false]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Accuracy), Is.EqualTo([new UnitStatModifier(100, 0, 0), new UnitStatModifier(0, 0, 0), new UnitStatModifier(0, 0, 0)]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.CriticalHitDamagePercent), Is.EqualTo([0, 50, 5]));
    }

    [Test]
    public void UnsupportedUnitModifierWoundScaledEffectTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Hitpoints, Percent: 10)],
                IsWoundScaled: true)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier wound scaled effect 'Hitpoints' is not supported."));
    }

    [Test]
    public void UnitModifierConditionalMovementTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.HitpointsPercent, Db.UnitModifierComparisonType.Less, 50)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.MoveAllowance, Number: 4)]),
            new(
                new Db.Id("G000UM9036"),
                [],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.MoveAllowance, Number: 10)],
                IsWoundScaled: true)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.IsWoundScaled), Is.EqualTo([false, true]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.MaxMovement), Is.EqualTo([new UnitStatModifier(4, 0, 0), new UnitStatModifier(10, 0, 0)]));
    }

    [Test]
    public void UnitModifierStatConditionsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Armor, Db.UnitModifierComparisonType.Greater, 20),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Initiative, Db.UnitModifierComparisonType.Less, 60)
                ],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.QuantityDamage, Percent: 15)]),
            new(
                new Db.Id("G000UM9036"),
                [
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.QuantityDamage, Db.UnitModifierComparisonType.GreaterOrEqual, 70),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.Power, Db.UnitModifierComparisonType.LessOrEqual, 80)
                ],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Initiative, Number: 10)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.SelectMany(entry => entry.Conditions), Is.EqualTo(new UnitModifierCondition[]
        {
            new UnitModifierCondition.Armor(UnitModifierCondition.ComparisonType.Greater, 20),
            new UnitModifierCondition.Initiative(UnitModifierCondition.ComparisonType.Less, 60),
            new UnitModifierCondition.Damage(UnitModifierCondition.ComparisonType.GreaterOrEqual, 70),
            new UnitModifierCondition.Accuracy(UnitModifierCondition.ComparisonType.LessOrEqual, 80)
        }));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Damage), Is.EqualTo([new UnitStatModifier(0, 15, 0), new UnitStatModifier(0, 0, 0)]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Initiative), Is.EqualTo([new UnitStatModifier(0, 0, 0), new UnitStatModifier(10, 0, 0)]));
    }

    [Test]
    public void LeadershipUnderStatConditionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Armor, Db.UnitModifierComparisonType.Greater, 20)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Leadership, Number: 1)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier conditional effect is invalid."));
    }

    [Test]
    public void UnitModifierNoModifierConditionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.NoModifier, ModifierId: new Db.Id("G000UM9037"))],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Armor, Number: 10)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.SelectMany(entry => entry.Conditions), Is.EqualTo(new UnitModifierCondition[]
        {
            new UnitModifierCondition.NoModifier(new UnitModifierDefinitionId("G000UM9037"))
        }));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.Armor), Is.EqualTo([new UnitStatModifier(10, 0, 0)]));
    }

    [Test]
    public void UnitModifierAttackConditionsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.AttackClass, AttackClass: Db.AttackType.Heal),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.AttackReach, AttackReach: 3),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.AttackSource, AttackSource: 4)
                ],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Armor, Number: 10)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.SelectMany(entry => entry.Conditions), Is.EqualTo(new UnitModifierCondition[]
        {
            new UnitModifierCondition.AttackClass(UnitAttackType.Heal),
            new UnitModifierCondition.AttackReach(UnitAttackReach.Adjacent),
            new UnitModifierCondition.AttackSource(UnitAttackSource.Fire)
        }));
    }

    [Test]
    public void LeadershipUnderAttackConditionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.AttackReach, AttackReach: 3)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Leadership, Number: 1)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier conditional effect is invalid."));
    }

    [Test]
    public void UnitModifierSecondaryAttackConditionsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.SecondaryAttackClass, AttackClass: Db.AttackType.Poison),
                    new Db.UnitModifierCondition(Db.UnitModifierConditionType.NoSecondaryAttack)
                ],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Armor, Number: 10)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.SelectMany(entry => entry.Conditions), Is.EqualTo(new UnitModifierCondition[]
        {
            new UnitModifierCondition.SecondaryAttackClass(UnitAttackType.Poison),
            new UnitModifierCondition.NoSecondaryAttack()
        }));
    }

    [TestCase(Db.UnitModifierConditionType.BehindFrontLine)]
    [TestCase(Db.UnitModifierConditionType.Transformed)]
    public void UnsupportedUnitModifierConditionTest(Db.UnitModifierConditionType type)
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(type)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Armor, Number: 10)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo($"Unit modifier condition '{type}' is not supported."));
    }

    [Test]
    public void UnitModifierAttackRemovalTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Hitpoints, Db.UnitModifierComparisonType.Less, 300)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackRemoval)],
                IsSecondaryAttack: true,
                IsWoundScaled: false)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.IsSecondaryAttack), Is.EqualTo([true]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.RemoveSecondaryAttack), Is.EqualTo([true]));
    }

    [Test]
    public void PrimaryAttackRemovalTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackRemoval)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier attack removal is invalid."));
    }

    [Test]
    public void UnitModifierAttackWardsTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3)],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackWard, ModifierId: new Db.Id("G000UM9037")),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackWard, ModifierId: new Db.Id("G000UM9038"))
                ])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.AttackWardModifierIds), Is.EqualTo(new UnitModifierDefinitionId[][]
        {
            [
                new UnitModifierDefinitionId("G000UM9037"),
                new UnitModifierDefinitionId("G000UM9038")
            ]
        }));
    }

    [Test]
    public void UnitModifierAttackClassTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackClass, AttackClass: Db.AttackType.DrainLifeOverflow)]),
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackClass, AttackClass: Db.AttackType.Blister)], IsSecondaryAttack: true)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.AttackType), Is.EqualTo([UnitAttackType.DrainLifeOverflow, UnitAttackType.Blister]));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.IsSecondaryAttack), Is.EqualTo([false, true]));
    }

    [Test]
    public void MissingUnitModifierAttackClassTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(new Db.Id("G000UM9036"), [], [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.AttackClass)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier attack class is missing."));
    }

    [Test]
    public void UnitModifierPicksTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3)],
                [
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ModifierPick, ModifierId: new Db.Id("G000UM9037")),
                    new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ModifierPick, ModifierId: new Db.Id("G000UM9038"))
                ])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.PickModifierIds), Is.EqualTo(new UnitModifierDefinitionId[][]
        {
            [
                new UnitModifierDefinitionId("G000UM9037"),
                new UnitModifierDefinitionId("G000UM9038")
            ]
        }));
    }

    [Test]
    public void UnitModifierPickWithoutModifierTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Level, Db.UnitModifierComparisonType.GreaterOrEqual, 3)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ModifierPick)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier pick is missing."));
    }

    [Test]
    public void AttackReachNearLineTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(
                    4,
                    "L_NEAR_LINE",
                    new Db.Id("X005TA1003"),
                    new Db.Id("X005TA1103"),
                    false,
                    3,
                    Db.AttackRangeType.NearFlank,
                    Db.AttackAreaType.NearLine)
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            false,
            UnitAttackRange.NearFlank,
            new UnitAttackArea.NearLine(),
            3,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void AttackReachNearestLineOrAllTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(
                    4,
                    "L_LINE_OR_ALL",
                    new Db.Id("X005TA1003"),
                    new Db.Id("X005TA1103"),
                    false,
                    6,
                    Db.AttackRangeType.Any,
                    Db.AttackAreaType.NearestLineOrAll)
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            false,
            UnitAttackRange.Any,
            new UnitAttackArea.NearestLineOrAll(),
            6,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void AttackReachBothLinesRandomPickTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id attackId = new("g000aa9140");

        GlobalDatabase globalDb = commonDb with
        {
            AttackReaches = new Dictionary<int, Db.AttackReach>(commonDb.AttackReaches)
            {
                [4] = new(
                    4,
                    "L_ONE_ADJ_TO_TARGET",
                    new Db.Id("X005TA1003"),
                    new Db.Id("X005TA1103"),
                    false,
                    2,
                    Db.AttackRangeType.Any,
                    Db.AttackAreaType.RandomPick,
                    PickType: Db.AttackPickType.LineNeighborBothLines,
                    PickCount: 1,
                    PickChain: false,
                    PickWeight: 1)
            },
            Attacks = new Dictionary<Db.Id, Db.Attack>(commonDb.Attacks)
            {
                [attackId] = commonDb.Attacks[attackId] with { Reach = 4 }
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        UnitAttackReach expected = new(
            false,
            UnitAttackRange.Any,
            new UnitAttackArea.RandomPick(UnitAttackPickType.LineNeighborBothLines, 1, null, false, 1),
            2,
            new GlobalTextId("X005TA1003"),
            new GlobalTextId("X005TA1103"));

        Assert.That(provider.GetAttack(new UnitAttackDefinitionId("g000aa9140")).Reach, Is.EqualTo(expected));
    }

    [Test]
    public void CapitalSceneTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.CapitalLayer[] layers =
        [
            new Db.CapitalLayer(Db.RaceType.Elf, 500, BuildingId: null, "EL_ANIME2", IsAnimated: true),
            new Db.CapitalLayer(Db.RaceType.Elf, 30, new Db.Id("G000BB0195"), "EL_NEW", IsAnimated: false),
            new Db.CapitalLayer(Db.RaceType.Dwarf, 1, BuildingId: null, "BG_DWARF", IsAnimated: false),
            new Db.CapitalLayer(Db.RaceType.Elf, 150, BuildingId: null, "EL_PLAN1", IsAnimated: false),
            new Db.CapitalLayer(Db.RaceType.Elf, 2, BuildingId: null, "EL_ANIME", IsAnimated: true),
            new Db.CapitalLayer(Db.RaceType.Elf, 1, BuildingId: null, "EL_BG", IsAnimated: false)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            CapitalLayers = layers,
            CapitalLayersByRaceType = layers.ToLookup(layer => layer.RaceType)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        WorldCapitalSceneDefinition elfScene = Assert.NotNull(provider.TryGetCapitalScene(WorldRace.Elf));
        WorldCapitalSceneDefinition dwarfScene = Assert.NotNull(provider.TryGetCapitalScene(WorldRace.Dwarf));

        Assert.That(elfScene.Layers, Is.EqualTo(new WorldCapitalSceneLayer[]
        {
            new WorldCapitalSceneLayer.Background(0),
            new WorldCapitalSceneLayer.Animation(0),
            new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0195")),
            new WorldCapitalSceneLayer.Background(1),
            new WorldCapitalSceneLayer.Animation(1)
        }));
        Assert.That(dwarfScene.Layers, Is.EqualTo(new WorldCapitalSceneLayer[]
        {
            new WorldCapitalSceneLayer.Background(0)
        }));
        Assert.That(provider.TryGetCapitalScene(WorldRace.Neutral), Is.Null);
    }

    [Test]
    public void ScenarioScriptModuleTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        GlobalDatabase globalDb = commonDb with
        {
            ScriptModules = new Dictionary<string, Db.ScriptModule>
            {
                ["Camp_Scripts"] = new Db.ScriptModule("Camp_Scripts", "return true")
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.TryGetScenarioScriptModule("Camp_Scripts"), Is.EqualTo(new ScenarioScriptModuleDefinition("Camp_Scripts", "return true")));
        Assert.That(provider.TryGetScenarioScriptModule("camp_scripts"), Is.Null);
    }

    [Test]
    public void UnitModifierDescriptionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id modifierId = new("G000UM9900");

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifiers = new Dictionary<Db.Id, Db.UnitModifier>(commonDb.UnitModifiers)
            {
                [modifierId] = new(modifierId, Db.UnitModifierType.Unit, null, "x000tg6036")
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9900")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9900"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6036"),
            new UnitModifierEffects(
                MoveAbility: default,
                RemovedMoveAbility: default,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void UnitModifierNameTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id modifierId = new("G000UM9900");

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifiers = new Dictionary<Db.Id, Db.UnitModifier>(commonDb.UnitModifiers)
            {
                [modifierId] = new(modifierId, Db.UnitModifierType.Unit, null, "x000tg6036", "x000tg6037")
            }
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9900")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("G000UM9900"),
            NameTextId: new GlobalTextId("x000tg6037"),
            DescriptionTextId: new GlobalTextId("x000tg6036"),
            new UnitModifierEffects(
                MoveAbility: default,
                RemovedMoveAbility: default,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void UnitModifierDescriptionMismatchTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        Db.Id modifierId = new("G000UM9036");

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifiers = new Dictionary<Db.Id, Db.UnitModifier>(commonDb.UnitModifiers)
            {
                [modifierId] = commonDb.UnitModifiers[modifierId] with { DescriptionText = "x000tg6037" }
            }
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidOperationException>());
    }

    [Test]
    public void ScenarioVariableWithoutVariableTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitWorldModifier> worldModifiers =
        [
            new Db.UnitWorldModifier(
                new Db.Id("g000um0001"),
                Db.UnitWorldModifierConditionType.ScenarioVariable,
                new Db.Id("g000um0005"),
                IgnoredByModifierIds: [new Db.Id("g000um0002"), new Db.Id("g000um0003")])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitWorldModifiers = worldModifiers,
            UnitWorldModifiersByBelongsToId = worldModifiers.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Required game data field is missing."));
    }

    [Test]
    public void BoostSpellStrengthTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierItem> items =
        [
            .. commonDb.UnitModifierItems,
            new Db.UnitModifierItem(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.BoostSpellStrength, Percent: -60, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: null),
            new Db.UnitModifierItem(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.BoostSpellStrength, Percent: 10, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: null)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierItems = items,
            UnitModifierItemsByBelongsToId = items.ToLookup(item => item.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("g000um2015")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("g000um2015"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6000"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: new UnitStatModifier(0, 30, 0),
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: -50,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 0,
                ReviveDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }

    [Test]
    public void UnitModifierImmunityDowngradeTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierItem> items =
        [
            .. commonDb.UnitModifierItems,
            new(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.ImmunityDowngrade, Percent: null, Number: null, Ability: null, Immunity: 4, ImmunityType: null, Move: null),
            new(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.ImmunityDowngrade, Percent: null, Number: null, Ability: null, Immunity: 8, ImmunityType: null, Move: null)
        ];
        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("g000um2015"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.NoModifier, ModifierId: new Db.Id("g000um2016"))],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.ImmunityDowngrade, Immunity: 5)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            AttackSources = new Dictionary<int, Db.AttackSource>(commonDb.AttackSources)
            {
                [8] = new(8, "L_MAGIC", new Db.Id("X150TA0622"))
            },
            UnitModifierItems = items,
            UnitModifierItemsByBelongsToId = items.ToLookup(item => item.BelongsToId),
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("g000um2015"));

        Assert.That(modifier.Effects.DowngradedWardSources, Is.EqualTo(new UnitAttackSource[] { UnitAttackSource.Fire, new(8) }));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.DowngradedWardSources), Is.EqualTo(new UnitAttackSource[][]
        {
            [UnitAttackSource.Water]
        }));
    }

    [Test]
    public void IncompleteUnitModifierImmunityDowngradeTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierItem> items =
        [
            .. commonDb.UnitModifierItems,
            new(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.ImmunityDowngrade, Percent: null, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: null)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierItems = items,
            UnitModifierItemsByBelongsToId = items.ToLookup(item => item.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier immunity downgrade source is missing."));
    }

    [Test]
    public void UnitModifierMoveAbilityRemovalTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierItem> items =
        [
            .. commonDb.UnitModifierItems,
            new(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.MoveAbility, Percent: null, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: Db.GroundType.Water),
            new(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.MoveAbilityRemoval, Percent: null, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: Db.GroundType.Plain),
            new(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.MoveAbilityRemoval, Percent: null, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: Db.GroundType.Forest)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierItems = items,
            UnitModifierItemsByBelongsToId = items.ToLookup(item => item.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("g000um2015"));

        Assert.That(modifier.Effects.MoveAbility, Is.EqualTo(UnitMoveAbility.Water));
        Assert.That(modifier.Effects.RemovedMoveAbility, Is.EqualTo(UnitMoveAbility.Plain | UnitMoveAbility.Forest));
    }

    [Test]
    public void IncompleteUnitModifierMoveAbilityRemovalTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierItem> items =
        [
            .. commonDb.UnitModifierItems,
            new(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.MoveAbilityRemoval, Percent: null, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: null)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierItems = items,
            UnitModifierItemsByBelongsToId = items.ToLookup(item => item.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Required game data field is missing."));
    }

    [Test]
    public void UnitModifierLeadershipConditionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Leadership, Db.UnitModifierComparisonType.GreaterOrEqual, 4)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.CriticalHitDamage, Percent: 5)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);
        UnitModifierDefinition modifier = provider.GetUnitModifier(new UnitModifierDefinitionId("G000UM9036"));

        Assert.That(modifier.ConditionalEffects.SelectMany(entry => entry.Conditions), Is.EqualTo(new UnitModifierCondition[]
        {
            new UnitModifierCondition.Leadership(UnitModifierCondition.ComparisonType.GreaterOrEqual, 4)
        }));
        Assert.That(modifier.ConditionalEffects.Select(entry => entry.Effects.CriticalHitDamagePercent), Is.EqualTo([5]));
    }

    [Test]
    public void LeadershipUnderLeadershipConditionTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierConditionalEffects> conditionalEffects =
        [
            new(
                new Db.Id("G000UM9036"),
                [new Db.UnitModifierCondition(Db.UnitModifierConditionType.Leadership, Db.UnitModifierComparisonType.GreaterOrEqual, 4)],
                [new Db.UnitModifierConditionalEffect(Db.UnitModifierItemType.Leadership, Number: 1)])
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierConditionalEffects = conditionalEffects,
            UnitModifierConditionalEffectsByBelongsToId = conditionalEffects.ToLookup(entry => entry.BelongsToId)
        };

        Assert.That(
            () => new GameDefinitionProvider(globalDb, modId: null),
            Throws.InstanceOf<InvalidDataException>().With.Message.EqualTo("Unit modifier conditional effect is invalid."));
    }

    [Test]
    public void HealAndReviveDiscountTest()
    {
        GlobalDatabase commonDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);

        List<Db.UnitModifierItem> items =
        [
            .. commonDb.UnitModifierItems,
            new Db.UnitModifierItem(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.LowerHealCost, Percent: 75, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: null),
            new Db.UnitModifierItem(new Db.Id("g000um2015"), "x000tg6000", Db.UnitModifierItemType.LowerReviveCost, Percent: 60, Number: null, Ability: null, Immunity: null, ImmunityType: null, Move: null)
        ];

        GlobalDatabase globalDb = commonDb with
        {
            UnitModifierItems = items,
            UnitModifierItemsByBelongsToId = items.ToLookup(item => item.BelongsToId)
        };

        GameDefinitionProvider provider = new(globalDb, modId: null);

        Assert.That(provider.GetUnitModifier(new UnitModifierDefinitionId("g000um2015")), Is.EqualTo(new UnitModifierDefinition(
            new UnitModifierDefinitionId("g000um2015"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("x000tg6000"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                RemovedMoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: new UnitStatModifier(0, 30, 0),
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                HealDiscountPercent: 75,
                ReviveDiscountPercent: 60,
                LeaderAbilities: LeaderAbility.None,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: [])));
    }
}
