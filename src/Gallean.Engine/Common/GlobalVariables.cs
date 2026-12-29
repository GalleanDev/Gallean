using System.Collections.Immutable;

namespace Gallean.Engine;

public sealed record GlobalVariables
{
    internal int AccuracyBonusAiEasy { get; init; } = -15;
    internal int AccuracyBonusAiAverage { get; init; } = 0;
    internal int AccuracyBonusAiHard { get; init; } = 5;
    internal int AccuracyBonusAiVeryHard { get; init; } = 10;
    internal AiAccuracyBonusType AiAccuracyBonusType { get; init; } = AiAccuracyBonusType.Absolute;
    internal int AccuracyReductionPerTarget { get; init; } = 10;
    internal int ActionMovementCostPercent { get; init; } = 50;
    internal int AiDefaultPriority { get; init; } = 3;
    internal WorldAiAttackPowerPercent AiAttackPowerPercentEasy { get; init; } = new(HumanTarget: 150, OtherTarget: 80);
    internal WorldAiAttackPowerPercent AiAttackPowerPercentAverage { get; init; } = new(HumanTarget: 80, OtherTarget: 80);
    internal WorldAiAttackPowerPercent AiAttackPowerPercentHard { get; init; } = new(HumanTarget: 80, OtherTarget: 80);
    internal WorldAiAttackPowerPercent AiAttackPowerPercentVeryHard { get; init; } = new(HumanTarget: 80, OtherTarget: 80);
    internal int AiAutoExperienceCatchUpMultiplier { get; init; } = 2;
    internal int AiAutoExperienceGarrisonMultiplier { get; init; } = 2;
    internal int AiAutoExperienceNeutralMaxSuggestedLevel { get; init; } = 9;
    internal int AiAutoExperienceTargetLevelPercentEasy { get; init; } = 0;
    internal int AiAutoExperienceTargetLevelPercentAverage { get; init; } = 50;
    internal int AiAutoExperienceTargetLevelPercentHard { get; init; } = 75;
    internal int AiAutoExperienceTargetLevelPercentVeryHard { get; init; } = 100;
    internal int AiBoostPotionMaxPowerPercent { get; init; } = 150;
    internal int AiBoostSpellCastLimit { get; init; } = 1;
    internal int AiBoostSpellMaxPowerPercent { get; init; } = 150;
    internal int AiGlobalSpellMinMana { get; init; } = 1000;
    internal int AiGlobalSpellMinStacks { get; init; } = 2;
    internal int AiGlobalSpellMinSuggestedLevel { get; init; } = 10;
    internal int AiInitialLeaderLevelPercentEasy { get; init; } = 0;
    internal int AiInitialLeaderLevelPercentAverage { get; init; } = 50;
    internal int AiInitialLeaderLevelPercentHard { get; init; } = 100;
    internal int AiInitialLeaderLevelPercentVeryHard { get; init; } = 100;
    internal int AiObjectiveTurnEasy { get; init; } = 60;
    internal int AiObjectiveTurnAverage { get; init; } = 50;
    internal int AiObjectiveTurnHard { get; init; } = 40;
    internal int AiObjectiveTurnVeryHard { get; init; } = 30;
    internal int AiRandomCastChance { get; init; } = 1;
    internal int AiResearchMaxKnownSpells { get; init; } = 12;
    internal int AiResearchMaxKnownSpellsMage { get; init; } = 15;
    internal int AiStackDefendRange { get; init; } = 5;
    internal int AiStackGuardRange { get; init; } = 5;
    internal int AiSummonCastLimit { get; init; } = 1;
    internal int AiSummonMaxPowerPercent { get; init; } = 150;
    internal int AiThiefExtendedActionPercentEasy { get; init; } = 10;
    internal int AiThiefExtendedActionPercentAverage { get; init; } = 40;
    internal int AiThiefExtendedActionPercentHard { get; init; } = 70;
    internal int AiThiefExtendedActionPercentVeryHard { get; init; } = 100;
    internal int AiWeakenCastLimitEasy { get; init; } = 1;
    internal int AiWeakenCastLimitAverage { get; init; } = 1;
    internal int AiWeakenCastLimitHard { get; init; } = 2;
    internal int AiWeakenCastLimitVeryHard { get; init; } = 3;
    internal bool AllowRetreatedUnitsToUpgrade { get; init; } = false;
    internal bool AllowSingleUnitFastRetreat { get; init; } = true;
    internal int AttackConversionAccuracy { get; init; } = 80;
    internal int AttackConversionAccuracyMaxLevels { get; init; } = 10;
    internal int AttackConversionAttacksTwicePercent { get; init; } = 50;
    internal int AttackConversionCurseCureAccuracyPercent { get; init; } = 70;
    internal int AttackConversionCurseGiveAdditionalAttackAccuracyPercent { get; init; } = 70;
    internal int AttackConversionCurseGiveProtectionAccuracyPercent { get; init; } = 70;
    internal int AttackConversionCurseHealAccuracyPercent { get; init; } = 55;
    internal int AttackConversionCurseIncreaseDamageAccuracyPercentLevel1 { get; init; } = 35;
    internal int AttackConversionCurseIncreaseDamageAccuracyPercentLevel2 { get; init; } = 65;
    internal int AttackConversionCurseIncreaseDamageAccuracyPercentLevel3 { get; init; } = 65;
    internal int AttackConversionCurseIncreaseDamageAccuracyPercentLevel4 { get; init; } = 85;
    internal int AttackConversionCurseReviveAccuracyPercent { get; init; } = 40;
    internal int AttackConversionCurseSingleAttackAccuracy { get; init; } = 10;
    internal int AttackConversionDamage { get; init; } = 20;
    internal int AttackConversionDamageExperiencePercent { get; init; } = 4;
    internal int AttackConversionGiveProtectionPercent { get; init; } = 115;
    internal int AttackConversionHeal { get; init; } = 15;
    internal int AttackConversionHealExperiencePercent { get; init; } = 3;
    internal int AttackConversionLevelPercent { get; init; } = 10;
    internal int AttackConversionSecondaryAttackPercent { get; init; } = 20;
    internal int BagRange { get; init; } = 1;
    internal int BattleDamageVariance { get; init; } = 6;
    internal int BattleInitiativeVariance { get; init; } = 10;
    internal ImmutableArray<BattleTransformType> BattleItemAllowedTransformTypes { get; init; } = [];
    internal int BribeCostMultiplier { get; init; } = 3;
    internal int CapitalCaptureSpellChance { get; init; } = 50;
    internal int CapitalCityLevel { get; init; } = 6;
    internal int CapitalTerrainTilesPerTurn { get; init; } = 10;
    internal int CapitalVisionRadius { get; init; } = 6;
    internal int CityCaptureTerrainPercent { get; init; } = 100;
    internal int CityTerrainTilesPerTurnLevel1 { get; init; } = 15;
    internal int CityTerrainTilesPerTurnLevel2 { get; init; } = 15;
    internal int CityTerrainTilesPerTurnLevel3 { get; init; } = 20;
    internal int CityTerrainTilesPerTurnLevel4 { get; init; } = 20;
    internal int CityTerrainTilesPerTurnLevel5 { get; init; } = 25;
    internal int CriticalHitAccuracy { get; init; } = 100;
    internal int CriticalHitDamagePercent { get; init; } = 5;
    internal bool CriticalHitIgnoresDamageModifiers { get; init; } = false;
    internal int DamageOverTimeMaxDurationTurns { get; init; } = 4;
    internal int DamageOverTimeMinDurationTurns { get; init; } = 2;
    internal int DefendArmorBonus { get; init; } = 50;
    internal int DiplomacyAllianceChancePenalty { get; init; } = 10;
    internal int DiplomacyAllianceMinChance { get; init; } = 5;
    internal int DiplomacyAttackAtPeaceRelation { get; init; } = 66;
    internal int DiplomacyAttackFortificationRelationChange { get; init; } = -10;
    internal int DiplomacyAttackStackRelationChange { get; init; } = -7;
    internal int DiplomacyBreakAllianceRelation { get; init; } = 10;
    internal int DiplomacyDestroyRodRelationChange { get; init; } = -15;
    internal int DiplomacyExchangeMapChance { get; init; } = 30;
    internal int DiplomacyFairTradeChance { get; init; } = 50;
    internal int DiplomacyGiftGoldPerRelationChange { get; init; } = 50;
    internal int DiplomacyMakeAllianceRelation { get; init; } = 100;
    internal int DiplomacyNeutralRelation { get; init; } = 66;
    internal int DiplomacyPeaceRelation { get; init; } = 100;
    internal int DiplomacyRefuseAllianceRelation { get; init; } = 50;
    internal int DiplomacyThiefActionRelationChange { get; init; } = -5;
    internal int DiplomacyWarRelation { get; init; } = 33;
    internal int DisableEffectMinDurationTurns { get; init; } = 1;
    internal int DisableEffectMaxDurationTurns { get; init; } = 3;
    internal int DoppelgangerEffectDurationTurns { get; init; } = 1;
    internal ImmutableArray<UnitDefinitionId> DoppelgangerBlockedUnits { get; init; } =
    [
        new("G000UU8003"),
        new("G000UU8006"),
        new("G000UU8103"),
        new("G000UU8106"),
        new("G000UU8150")
    ];
    internal ImmutableArray<UnitCategory> DoppelgangerDefinitionLevelCategories { get; init; } = [];
    internal BattleUnitLevelInheritance DoppelgangerLevelInheritance { get; init; } = new BattleUnitLevelInheritance.None();
    internal int DrainHealPercent { get; init; } = 50;
    internal int DrainOverflowHealPercent { get; init; } = 50;
    internal bool EnableDoppelgangerImmunity { get; init; } = false;
    internal bool EnableDrainCriticalHit { get; init; } = false;
    internal bool EnableGiveAdditionalAttackToRetreating { get; init; } = false;
    internal bool EnableScenarioBuildings { get; init; } = false;
    internal int ExperienceBonusAiEasy { get; init; } = 0;
    internal int ExperienceBonusAiAverage { get; init; } = 25;
    internal int ExperienceBonusAiHard { get; init; } = 50;
    internal int ExperienceBonusAiMinSuggestedLevel { get; init; } = 10;
    internal int ExperienceBonusAiVeryHard { get; init; } = 100;
    internal int ExperienceBonusHumanEasy { get; init; } = 20;
    internal int ExperienceBonusHumanAverage { get; init; } = 0;
    internal int ExperienceBonusHumanHard { get; init; } = 0;
    internal int ExperienceBonusHumanVeryHard { get; init; } = 0;
    internal int ExperienceBonusWeaponMaster { get; init; } = 25;
    internal int IncomeBonusPercentEasy { get; init; } = 30;
    internal int IncomeBonusPercentAverage { get; init; } = 0;
    internal int IncomeBonusPercentHard { get; init; } = 0;
    internal int IncomeBonusPercentVeryHard { get; init; } = 0;
    internal int IncreaseDamagePercentLevel1 { get; init; } = 25;
    internal int IncreaseDamagePercentLevel2 { get; init; } = 50;
    internal int IncreaseDamagePercentLevel3 { get; init; } = 75;
    internal int IncreaseDamagePercentLevel4 { get; init; } = 100;
    internal BattleUnitLevelInheritance ItemSummonLevelInheritance { get; init; } = new BattleUnitLevelInheritance.None();
    internal bool KeepExperienceAfterUpgrade { get; init; } = false;
    internal int LeaderExportItemLimit { get; init; } = 5;
    internal LeaderUpgradeLimit? LeaderUpgradeLimit { get; init; } = null;
    internal WorldPlayerBuildingCategory? LordGuildmasterBuildingCategory { get; init; } = WorldPlayerBuildingCategory.Guild;
    internal int LordGuildmasterCityGrowthDiscountPercent { get; init; } = 50;
    internal int LordGuildmasterSpellCastsPerTurn { get; init; } = 1;
    internal int LordGuildmasterSpellResearchLevelLimit { get; init; } = 4;
    internal WorldPlayerBuildingCategory? LordMageBuildingCategory { get; init; } = WorldPlayerBuildingCategory.Spell;
    internal int LordMageSpellCastsPerTurn { get; init; } = 2;
    internal int LordMageSpellResearchDiscountPercent { get; init; } = 50;
    internal int LordMageSpellResearchLevelLimit { get; init; } = 5;
    internal WorldPlayerBuildingCategory? LordWarriorBuildingCategory { get; init; } = null;
    internal int LordWarriorRegeneration { get; init; } = 15;
    internal int LordWarriorSpellCastsPerTurn { get; init; } = 1;
    internal int LordWarriorSpellResearchLevelLimit { get; init; } = 4;
    internal ImmutableArray<WorldResourceExchangeRate> MarketExchangeRates { get; init; } = [];
    internal int MaxArmor { get; init; } = 90;
    internal int MaxAttackAccuracy { get; init; } = 100;
    internal int MaxAttackDamage { get; init; } = 300;
    internal int MaxAttackDamageRatioPercent { get; init; } = 255;
    internal int? MaxAttackHealPercent { get; init; } = null;
    internal int MaxAttackInitiative { get; init; } = 150;
    internal int MaxCriticalHitDamagePercent { get; init; } = 255;
    internal int MaxCustomAttackDamage { get; init; } = 400;
    internal ImmutableArray<UnitDefinitionId> MaxCustomAttackDamageUnits { get; init; } =
    [
        new("G000UU0019"),
        new("G000UU0020"),
        new("G000UU0044"),
        new("G000UU0045"),
        new("G000UU0047"),
        new("G000UU0070"),
        new("G000UU0071"),
        new("G000UU0096"),
        new("G000UU8009"),
        new("G000UU8011")
    ];
    internal int MaxLeaderAbilities { get; init; } = 15;
    internal int MaxLeaderNameLength { get; init; } = 20;
    internal int MaxStackMovement { get; init; } = 100;
    internal int MaxStackVisionRadius { get; init; } = 8;
    internal int MaxHitpoints { get; init; } = 9999;
    internal int MaxPurchaseDiscountPercent { get; init; } = 100;
    internal int MaxResourceAmount { get; init; } = 9999;
    internal int MinArmor { get; init; } = 0;
    internal int MinAttackAccuracy { get; init; } = 0;
    internal int MinAttackDamage { get; init; } = 1;
    internal int MinAttackHeal { get; init; } = 0;
    internal int MinAttackInitiative { get; init; } = 1;
    internal int MinCriticalHitDamagePercent { get; init; } = 0;
    internal int MinExperienceKilled { get; init; } = 0;
    internal int MinExperienceNextLevel { get; init; } = 0;
    internal int MinHealCost { get; init; } = 1;
    internal int MinHitpoints { get; init; } = 1;
    internal int MinReviveCost { get; init; } = 1;
    internal int MinStackMovement { get; init; } = 0;
    internal int MinStackVisionRadius { get; init; } = 1;
    internal UnitModifierStacking ModifierStacking { get; init; } = new(
        MaxMovement: UnitModifierStackingType.Chain,
        VisionRadius: UnitModifierStackingType.Chain,
        Hitpoints: UnitModifierStackingType.Chain,
        RegenerationPercent: UnitModifierStackingType.Max,
        Armor: UnitModifierStackingType.Chain,
        Initiative: UnitModifierStackingType.Chain,
        ExperienceKilled: UnitModifierStackingType.Chain,
        ExperienceNextLevel: UnitModifierStackingType.Chain,
        Damage: UnitModifierStackingType.Chain,
        Accuracy: UnitModifierStackingType.Chain,
        Heal: UnitModifierStackingType.Chain,
        DrainPercent: UnitModifierStackingType.Sum,
        PurchaseDiscountPercent: UnitModifierStackingType.Sum);
    internal WorldMovementCosts MovementCosts { get; init; } = new(
        Plain: 2,
        PlainLeaderDead: 4,
        Road: 1,
        Forest: 4,
        ForestLeaderDead: 8,
        ForestWithAbility: 2,
        Water: 6,
        WaterLeaderDead: 12,
        WaterWithAbility: 2,
        WaterOnly: 2);
    internal int NativeTerrainRegeneration { get; init; } = 10;
    internal int PoisonCityDamagePercent { get; init; } = 25;
    internal int PoisonStackDamagePercent { get; init; } = 20;
    internal int PotionBoostDurationTurns { get; init; } = 1;
    internal int QuickcastSlotCount { get; init; } = 5;
    internal int ReduceDamagePercentLevel1 { get; init; } = 50;
    internal int ReduceDamagePercentLevel2 { get; init; } = 33;
    internal int ReduceInitiativePercent { get; init; } = 50;
    internal int ReduceLevelAttackerExperiencePercent { get; init; } = 0;
    internal int ReduceLevelEffectDurationTurns { get; init; } = 1;
    internal ImmutableArray<UnitDefinitionId> ReduceLevelKeepTypeUnits { get; init; } = [];
    internal int ReduceLevelPerHitLimit { get; init; } = 1;
    internal int ResourceNodeIncome { get; init; } = 50;
    internal int ResurrectionHitpoints { get; init; } = 1;
    internal int RetreatDurationTurns { get; init; } = 1;
    internal int ReviveHitpointsPercent { get; init; } = 50;
    internal int RiotDamagePercent { get; init; } = 20;
    internal int RiotMaxTurns { get; init; } = 4;
    internal int RiotMinTurns { get; init; } = 1;
    internal WorldResourceSet RodCost { get; init; } = new(150, 0, 0, 0, 0, 0);
    internal int RuinGarrisonSize { get; init; } = 6;
    internal int RuinRegeneration { get; init; } = 20;
    internal int RodPlantRange { get; init; } = 1;
    internal int RodRemoveRange { get; init; } = 1;
    internal int RodSpacingRange { get; init; } = 2;
    internal int RodTerrainTilesPerTurn { get; init; } = 2;
    internal int SabotageMarketMaxTurns { get; init; } = 0;
    internal int SabotageMarketMinTurns { get; init; } = 0;
    internal ImmutableArray<ScenarioStackReference> ScenarioKeyStacks { get; init; } =
    [
        new ScenarioStackReference.Stack(new WorldStackId("S095KC0027")),
        new ScenarioStackReference.Stack(new WorldStackId("S096KC0042")),
        new ScenarioStackReference.Stack(new WorldStackId("S097KC0005")),
        new ScenarioStackReference.Stack(new WorldStackId("S098KC0012")),
        new ScenarioStackReference.Template(new ScenarioStackTemplateId("S098TM0002")),
        new ScenarioStackReference.Stack(new WorldStackId("S099KC005A")),
        new ScenarioStackReference.Stack(new WorldStackId("S100KC0002")),
        new ScenarioStackReference.Stack(new WorldStackId("S103KC002B")),
        new ScenarioStackReference.Stack(new WorldStackId("S104KC0068")),
        new ScenarioStackReference.Stack(new WorldStackId("S105KC0002")),
        new ScenarioStackReference.Stack(new WorldStackId("S106KC006C")),
        new ScenarioStackReference.Stack(new WorldStackId("S106KC006F")),
        new ScenarioStackReference.Stack(new WorldStackId("S107KC0020")),
        new ScenarioStackReference.Stack(new WorldStackId("S109KC003F")),
        new ScenarioStackReference.Stack(new WorldStackId("S109KC0046")),
        new ScenarioStackReference.Stack(new WorldStackId("S110KC0013")),
        new ScenarioStackReference.Stack(new WorldStackId("S111KC0004")),
        new ScenarioStackReference.Stack(new WorldStackId("S112KC003C")),
        new ScenarioStackReference.Stack(new WorldStackId("S113KC005D")),
        new ScenarioStackReference.Stack(new WorldStackId("S114KC0004")),
        new ScenarioStackReference.Stack(new WorldStackId("S114KC0006")),
        new ScenarioStackReference.Stack(new WorldStackId("S114KC0008")),
        new ScenarioStackReference.Stack(new WorldStackId("S114KC0009")),
        new ScenarioStackReference.Stack(new WorldStackId("S115KC0045")),
        new ScenarioStackReference.Template(new ScenarioStackTemplateId("S117TM0000")),
        new ScenarioStackReference.Template(new ScenarioStackTemplateId("S118TM0003")),
        new ScenarioStackReference.Stack(new WorldStackId("S121KC0007")),
        new ScenarioStackReference.Stack(new WorldStackId("S122KC0004")),
        new ScenarioStackReference.Template(new ScenarioStackTemplateId("S122TM0007")),
        new ScenarioStackReference.Template(new ScenarioStackTemplateId("S122TM0008")),
        new ScenarioStackReference.Stack(new WorldStackId("S136KC000B")),
        new ScenarioStackReference.Stack(new WorldStackId("S137KC0003")),
        new ScenarioStackReference.Stack(new WorldStackId("S137KC0004")),
        new ScenarioStackReference.Stack(new WorldStackId("S137KC001B")),
        new ScenarioStackReference.Template(new ScenarioStackTemplateId("S137TM0000")),
        new ScenarioStackReference.Stack(new WorldStackId("S138KC0035")),
        new ScenarioStackReference.Template(new ScenarioStackTemplateId("S139TM000A")),
        new ScenarioStackReference.Stack(new WorldStackId("S140KC0024")),
        new ScenarioStackReference.Stack(new WorldStackId("S141KC0006")),
        new ScenarioStackReference.Stack(new WorldStackId("S141KC0008")),
        new ScenarioStackReference.Stack(new WorldStackId("S141KC0055")),
        new ScenarioStackReference.Stack(new WorldStackId("S142KC000D")),
        new ScenarioStackReference.Stack(new WorldStackId("S142KC0013")),
        new ScenarioStackReference.Template(new ScenarioStackTemplateId("S142TM0000"))
    ];
    internal ScenarioVariableNames ScenarioVariableNames { get; init; } = new(
        CapitalIncome: "TIER_0_CITY_INCOME",
        CityIncomeLevel1: "TIER_1_CITY_INCOME",
        CityIncomeLevel2: "TIER_2_CITY_INCOME",
        CityIncomeLevel3: "TIER_3_CITY_INCOME",
        CityIncomeLevel4: "TIER_4_CITY_INCOME",
        CityIncomeLevel5: "TIER_5_CITY_INCOME",
        IgnoreMode: "IGNORANCE_MODE",
        MaxPurchasableUnitLevel: "UNIT_HIRE_TIER_MAX",
        HumanPrefix: "EMPIRE_",
        UndeadPrefix: "HORDES_",
        HereticPrefix: "LEGIONS_",
        DwarfPrefix: "CLANS_",
        NeutralPrefix: "NEUTRALS_",
        ElfPrefix: "ELVES_");
    internal int SellItemPercent { get; init; } = 20;
    internal int ShatterArmorPerHitLimit { get; init; } = 100;
    internal int ShatterArmorTotalLimit { get; init; } = 100;
    internal bool ShatterAttackCanMiss { get; init; } = false;
    internal int ShatterDamageUpgradePercent { get; init; } = 100;
    internal int SpellModifierDurationTurns { get; init; } = 1;
    internal int SpellPowerRing0 { get; init; } = 100;
    internal int SpellPowerRing1 { get; init; } = 80;
    internal int SpellPowerRing2 { get; init; } = 60;
    internal int SpellPowerRing3 { get; init; } = 40;
    internal int SpellPowerRing4 { get; init; } = 30;
    internal int SplitDamageMultiplier { get; init; } = 1;
    internal int SpyDiscoverChance { get; init; } = 10;
    internal int StartingResourcesPercentEasy { get; init; } = 300;
    internal int StartingResourcesPercentAverage { get; init; } = 100;
    internal int StartingResourcesPercentHard { get; init; } = 50;
    internal int StartingResourcesPercentVeryHard { get; init; } = 25;
    internal int StealGoldPlayerPercent { get; init; } = 25;
    internal int StealMarketResourceLimit { get; init; } = 0;
    internal int SummonExperienceKilledPercent { get; init; } = 100;
    internal BattleUnitLevelInheritance SummonLevelInheritance { get; init; } = new BattleUnitLevelInheritance.None();
    internal int TalismanCharges { get; init; } = 5;
    internal int ThiefProtectionCityLevel1 { get; init; } = 10;
    internal int ThiefProtectionCityLevel2 { get; init; } = 20;
    internal int ThiefProtectionCityLevel3 { get; init; } = 30;
    internal int ThiefProtectionCityLevel4 { get; init; } = 40;
    internal int ThiefProtectionCityLevel5 { get; init; } = 50;
    internal int ThiefProtectionCityLevel6 { get; init; } = 60;
    internal int TransformEffectMaxDurationTurns { get; init; } = 4;
    internal int TransformEffectMinDurationTurns { get; init; } = 2;
    internal BattleUnitLevelInheritance TransformSelfLevelInheritance { get; init; } = new BattleUnitLevelInheritance.None();
}
