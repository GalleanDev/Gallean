using Gallean.Tests.Common;

namespace Gallean.Engine.Tests;

public sealed class GlobalVariablesLoaderTests
{
    [Test]
    public void EmptyTest()
    {
        GlobalVariables loaded = GlobalVariablesLoader.Load(new Db.Globals());

        GlobalVariables globals = loaded with
        {
            DoppelgangerBlockedUnits = [],
            MaxCustomAttackDamageUnits = [],
            ScenarioKeyStacks = []
        };

        Assert.That(globals, Is.EqualTo(new GlobalVariables
        {
            DoppelgangerBlockedUnits = [],
            MaxCustomAttackDamageUnits = [],
            ScenarioKeyStacks = []
        }));
    }

    [Test]
    public void GlobalsTest()
    {
        Db.Globals source = new(
            AiAccuracyBonusType: Db.GlobalsAiAccuracyBonusType.Percent,
            AllowRetreatedUnitsToUpgrade: true,
            AllowSingleUnitFastRetreat: false,
            BattleItemAllowedTransformTypes:
            [
                Db.TransformType.Transform,
                Db.TransformType.TransformSelf,
                Db.TransformType.Doppelganger,
                Db.TransformType.LevelDrain
            ],
            BribeCostMultiplier: 1,
            CapitalCaptureSpellChance: 2,
            CapitalTerrainTilesPerTurn: 3,
            CityTerrainTilesPerTurnLevel1: 4,
            CriticalHitAccuracy: 5,
            CriticalHitDamagePercent: 6,
            CriticalHitIgnoresDamageModifiers: true,
            DoppelgangerDefinitionLevelCategories:
            [
                Db.UnitCategoryType.Soldier,
                Db.UnitCategoryType.Noble,
                Db.UnitCategoryType.Leader,
                Db.UnitCategoryType.Summon,
                Db.UnitCategoryType.Illusion,
                Db.UnitCategoryType.NeutralLeader,
                Db.UnitCategoryType.NeutralSoldier,
                Db.UnitCategoryType.Guardian
            ],
            DoppelgangerLevelInheritance: new Db.GlobalsLevelInheritance.Experience(Percent: 42, MaxLevel: 43),
            EnableDoppelgangerImmunity: true,
            EnableDrainCriticalHit: true,
            EnableGiveAdditionalAttackToRetreating: true,
            EnableScenarioBuildings: true,
            ExperienceBonusWeaponMaster: 7,
            ItemSummonLevelInheritance: new Db.GlobalsLevelInheritance.ScaledExperience(Percent: 44, MaxLevel: 45, NextLevelOffset: 46, NextLevelDivisor: 47),
            KeepExperienceAfterUpgrade: true,
            LeaderExportItemLimit: 48,
            LeaderUpgradeLimit: new Db.GlobalsLeaderUpgradeLimit(Modifiers: [new Db.Id("g200um0001"), new Db.Id("g200um0004")], MinLevels: [1, 20]),
            LordGuildmasterBuildingCategory: Db.BuildingType.Heal,
            LordMageBuildingCategory: Db.BuildingType.Guild,
            LordWarriorBuildingCategory: Db.BuildingType.Magic,
            MaxArmor: 8,
            MaxAttackDamage: 9,
            MaxAttackHealPercent: 51,
            MaxCriticalHitDamagePercent: 58,
            MaxCustomAttackDamageUnits: [new Db.Id("g000uu0044"), new Db.Id("g001uu0044")],
            MaxLeaderAbilities: 10,
            MaxStackVisionRadius: 11,
            ModifierStacking: new Db.GlobalsModifierStacking(
                MaxMovement: Db.GlobalsModifierStackingType.Sum,
                VisionRadius: Db.GlobalsModifierStackingType.Max,
                Hitpoints: Db.GlobalsModifierStackingType.Sum,
                RegenerationPercent: Db.GlobalsModifierStackingType.Chain,
                Armor: Db.GlobalsModifierStackingType.Max,
                Initiative: Db.GlobalsModifierStackingType.Sum,
                Damage: Db.GlobalsModifierStackingType.Max,
                Accuracy: Db.GlobalsModifierStackingType.Sum,
                DrainPercent: Db.GlobalsModifierStackingType.Chain,
                PurchaseDiscountPercent: Db.GlobalsModifierStackingType.Max,
                Heal: Db.GlobalsModifierStackingType.Sum,
                ExperienceKilled: Db.GlobalsModifierStackingType.Max,
                ExperienceNextLevel: Db.GlobalsModifierStackingType.Sum),
            MovementCosts: new Db.GlobalsMovementCosts(
                Plain: 12,
                PlainLeaderDead: 13,
                Road: 14,
                Forest: 15,
                ForestLeaderDead: 16,
                ForestWithAbility: 17,
                Water: 18,
                WaterLeaderDead: 19,
                WaterWithAbility: 20,
                WaterOnly: 21),
            PoisonCityDamagePercent: 22,
            PoisonStackDamagePercent: 23,
            ReduceDamagePercentLevel1: 24,
            ReduceDamagePercentLevel2: 25,
            ReduceLevelAttackerExperiencePercent: 40,
            ReduceLevelKeepTypeUnits: [new Db.Id("g000uu0042"), new Db.Id("g000uu0043")],
            ReduceLevelPerHitLimit: 41,
            MarketExchangeRates:
            [
                new Db.GlobalsResourceExchangeRate(Db.ResourceType.Gold, 75, Db.ResourceType.Yellow, 25),
                new Db.GlobalsResourceExchangeRate(Db.ResourceType.Red, 50, Db.ResourceType.Orange, 10),
                new Db.GlobalsResourceExchangeRate(Db.ResourceType.White, 45, Db.ResourceType.Blue, 46)
            ],
            RodCost: new Db.ResourceSet(26, 27, 28, 29, 30, 31),
            SabotageMarketMaxTurns: 49,
            SabotageMarketMinTurns: 50,
            ShatterArmorPerHitLimit: 32,
            ShatterAttackCanMiss: true,
            ShatterDamageUpgradePercent: 40,
            SpellPowerRing1: 33,
            SpellPowerRing2: 34,
            SpellPowerRing3: 35,
            SpellPowerRing4: 36,
            SplitDamageMultiplier: 44,
            StealMarketResourceLimit: 47,
            SummonExperienceKilledPercent: 52,
            SummonLevelInheritance: new Db.GlobalsLevelInheritance.Experience(Percent: 37, MaxLevel: 38),
            ThiefProtectionCityLevel1: 39,
            TransformSelfLevelInheritance: new Db.GlobalsLevelInheritance.Level());

        GlobalVariables loaded = GlobalVariablesLoader.Load(source);

        GlobalVariables globals = loaded with
        {
            BattleItemAllowedTransformTypes = [],
            DoppelgangerBlockedUnits = [],
            DoppelgangerDefinitionLevelCategories = [],
            LeaderUpgradeLimit = null,
            MaxCustomAttackDamageUnits = [],
            ReduceLevelKeepTypeUnits = [],
            MarketExchangeRates = [],
            ScenarioKeyStacks = []
        };

        Assert.That(globals, Is.EqualTo(new GlobalVariables
        {
            DoppelgangerBlockedUnits = [],
            MaxCustomAttackDamageUnits = [],
            ScenarioKeyStacks = [],
            AiAccuracyBonusType = AiAccuracyBonusType.Percent,
            AllowRetreatedUnitsToUpgrade = true,
            AllowSingleUnitFastRetreat = false,
            BribeCostMultiplier = 1,
            CapitalCaptureSpellChance = 2,
            CapitalTerrainTilesPerTurn = 3,
            CityTerrainTilesPerTurnLevel1 = 4,
            CriticalHitAccuracy = 5,
            CriticalHitDamagePercent = 6,
            CriticalHitIgnoresDamageModifiers = true,
            DoppelgangerLevelInheritance = new BattleUnitLevelInheritance.Experience(Percent: 42, MaxLevel: 43),
            EnableDoppelgangerImmunity = true,
            EnableDrainCriticalHit = true,
            EnableGiveAdditionalAttackToRetreating = true,
            EnableScenarioBuildings = true,
            ExperienceBonusWeaponMaster = 7,
            ItemSummonLevelInheritance = new BattleUnitLevelInheritance.ScaledExperience(Percent: 44, MaxLevel: 45, NextLevelOffset: 46, NextLevelDivisor: 47),
            KeepExperienceAfterUpgrade = true,
            LeaderExportItemLimit = 48,
            LordGuildmasterBuildingCategory = WorldPlayerBuildingCategory.Heal,
            LordMageBuildingCategory = WorldPlayerBuildingCategory.Guild,
            LordWarriorBuildingCategory = WorldPlayerBuildingCategory.Spell,
            MaxArmor = 8,
            MaxAttackDamage = 9,
            MaxAttackHealPercent = 51,
            MaxCriticalHitDamagePercent = 58,
            MaxLeaderAbilities = 10,
            MaxStackVisionRadius = 11,
            ModifierStacking = new UnitModifierStacking(
                MaxMovement: UnitModifierStackingType.Sum,
                VisionRadius: UnitModifierStackingType.Max,
                Hitpoints: UnitModifierStackingType.Sum,
                RegenerationPercent: UnitModifierStackingType.Chain,
                Armor: UnitModifierStackingType.Max,
                Initiative: UnitModifierStackingType.Sum,
                ExperienceKilled: UnitModifierStackingType.Max,
                ExperienceNextLevel: UnitModifierStackingType.Sum,
                Damage: UnitModifierStackingType.Max,
                Accuracy: UnitModifierStackingType.Sum,
                Heal: UnitModifierStackingType.Sum,
                DrainPercent: UnitModifierStackingType.Chain,
                PurchaseDiscountPercent: UnitModifierStackingType.Max),
            MovementCosts = new WorldMovementCosts(
                Plain: 12,
                PlainLeaderDead: 13,
                Road: 14,
                Forest: 15,
                ForestLeaderDead: 16,
                ForestWithAbility: 17,
                Water: 18,
                WaterLeaderDead: 19,
                WaterWithAbility: 20,
                WaterOnly: 21),
            PoisonCityDamagePercent = 22,
            PoisonStackDamagePercent = 23,
            ReduceDamagePercentLevel1 = 24,
            ReduceDamagePercentLevel2 = 25,
            ReduceLevelAttackerExperiencePercent = 40,
            ReduceLevelPerHitLimit = 41,
            RodCost = new WorldResourceSet(Gold: 26, DeathMana: 27, RuneMana: 28, LifeMana: 29, InfernalMana: 30, GroveMana: 31),
            SabotageMarketMaxTurns = 49,
            SabotageMarketMinTurns = 50,
            ShatterArmorPerHitLimit = 32,
            ShatterAttackCanMiss = true,
            ShatterDamageUpgradePercent = 40,
            SpellPowerRing1 = 33,
            SpellPowerRing2 = 34,
            SpellPowerRing3 = 35,
            SpellPowerRing4 = 36,
            SplitDamageMultiplier = 44,
            StealMarketResourceLimit = 47,
            SummonExperienceKilledPercent = 52,
            SummonLevelInheritance = new BattleUnitLevelInheritance.Experience(Percent: 37, MaxLevel: 38),
            ThiefProtectionCityLevel1 = 39,
            TransformSelfLevelInheritance = new BattleUnitLevelInheritance.Level()
        }));
        LeaderUpgradeLimit leaderUpgradeLimit = Assert.NotNull(loaded.LeaderUpgradeLimit);

        Assert.That(loaded.BattleItemAllowedTransformTypes, Is.EqualTo(
        [
            BattleTransformType.Transform,
            BattleTransformType.TransformSelf,
            BattleTransformType.Doppelganger,
            BattleTransformType.LevelDrain
        ]));
        Assert.That(loaded.DoppelgangerDefinitionLevelCategories, Is.EqualTo(
        [
            UnitCategory.Soldier,
            UnitCategory.Thief,
            UnitCategory.Leader,
            UnitCategory.Summon,
            UnitCategory.Illusion,
            UnitCategory.NeutralLeader,
            UnitCategory.NeutralSoldier,
            UnitCategory.Guardian
        ]));
        Assert.That(leaderUpgradeLimit.ModifierIds, Is.EqualTo([new UnitModifierDefinitionId("G200UM0001"), new UnitModifierDefinitionId("G200UM0004")]));
        Assert.That(leaderUpgradeLimit.MinLevels, Is.EqualTo([1, 20]));
        Assert.That(loaded.MaxCustomAttackDamageUnits, Is.EqualTo([new UnitDefinitionId("G000UU0044"), new UnitDefinitionId("G001UU0044")]));
        Assert.That(loaded.ReduceLevelKeepTypeUnits, Is.EqualTo([new UnitDefinitionId("G000UU0042"), new UnitDefinitionId("G000UU0043")]));
        Assert.That(loaded.MarketExchangeRates, Is.EqualTo([
            new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25),
            new WorldResourceExchangeRate(WorldResourceType.InfernalMana, 50, WorldResourceType.DeathMana, 10),
            new WorldResourceExchangeRate(WorldResourceType.RuneMana, 45, WorldResourceType.GroveMana, 46)
        ]));
    }
}
