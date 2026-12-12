using System.Collections.Immutable;

namespace Gallean.Entities;

public static partial class Db
{
    public record Globals(
        GlobalsAiAccuracyBonusType? AiAccuracyBonusType = null,
        bool? AllowRetreatedUnitsToUpgrade = null,
        ImmutableArray<TransformType>? BattleItemAllowedTransformTypes = null,
        int? BribeCostMultiplier = null,
        int? CapitalCaptureSpellChance = null,
        int? CapitalTerrainTilesPerTurn = null,
        int? CityTerrainTilesPerTurnLevel1 = null,
        int? CriticalHitAccuracy = null,
        int? CriticalHitDamagePercent = null,
        ImmutableArray<UnitCategoryType>? DoppelgangerDefinitionLevelCategories = null,
        GlobalsLevelInheritance? DoppelgangerLevelInheritance = null,
        int? ExperienceBonusWeaponMaster = null,
        GlobalsLevelInheritance? ItemSummonLevelInheritance = null,
        bool? KeepExperienceAfterUpgrade = null,
        int? LeaderExportItemLimit = null,
        BuildingType? LordGuildmasterBuildingCategory = null,
        BuildingType? LordMageBuildingCategory = null,
        BuildingType? LordWarriorBuildingCategory = null,
        ImmutableArray<GlobalsResourceExchangeRate>? MarketExchangeRates = null,
        int? MaxArmor = null,
        int? MaxAttackDamage = null,
        int? MaxLeaderAbilities = null,
        int? MaxStackVisionRadius = null,
        GlobalsModifierStacking? ModifierStacking = null,
        GlobalsMovementCosts? MovementCosts = null,
        int? PoisonCityDamagePercent = null,
        int? PoisonStackDamagePercent = null,
        int? ReduceDamagePercentLevel1 = null,
        int? ReduceDamagePercentLevel2 = null,
        int? ReduceLevelAttackerExperiencePercent = null,
        ImmutableArray<Id>? ReduceLevelKeepTypeUnits = null,
        int? ReduceLevelPerHitLimit = null,
        ResourceSet? RodCost = null,
        int? ShatterArmorPerHitLimit = null,
        bool? ShatterAttackCanMiss = null,
        int? ShatterDamageUpgradePercent = null,
        int? SpellPowerRing1 = null,
        int? SpellPowerRing2 = null,
        int? SpellPowerRing3 = null,
        int? SpellPowerRing4 = null,
        int? SplitDamageMultiplier = null,
        int? StealMarketResourceLimit = null,
        GlobalsLevelInheritance? SummonLevelInheritance = null,
        int? ThiefProtectionCityLevel1 = null,
        GlobalsLevelInheritance? TransformSelfLevelInheritance = null
    );
}
