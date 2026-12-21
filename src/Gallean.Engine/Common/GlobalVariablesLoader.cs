using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class GlobalVariablesLoader
{
    public static GlobalVariables Load(Db.Globals globals)
    {
        GlobalVariables original = new();

        return original with
        {
            AiAccuracyBonusType = LoadAiAccuracyBonusType(globals.AiAccuracyBonusType, original.AiAccuracyBonusType),
            AllowRetreatedUnitsToUpgrade = globals.AllowRetreatedUnitsToUpgrade ?? original.AllowRetreatedUnitsToUpgrade,
            AllowSingleUnitFastRetreat = globals.AllowSingleUnitFastRetreat ?? original.AllowSingleUnitFastRetreat,
            BattleItemAllowedTransformTypes = LoadBattleItemAllowedTransformTypes(globals.BattleItemAllowedTransformTypes, original.BattleItemAllowedTransformTypes),
            BribeCostMultiplier = globals.BribeCostMultiplier ?? original.BribeCostMultiplier,
            CapitalCaptureSpellChance = globals.CapitalCaptureSpellChance ?? original.CapitalCaptureSpellChance,
            CapitalTerrainTilesPerTurn = globals.CapitalTerrainTilesPerTurn ?? original.CapitalTerrainTilesPerTurn,
            CityTerrainTilesPerTurnLevel1 = globals.CityTerrainTilesPerTurnLevel1 ?? original.CityTerrainTilesPerTurnLevel1,
            CriticalHitAccuracy = globals.CriticalHitAccuracy ?? original.CriticalHitAccuracy,
            CriticalHitDamagePercent = globals.CriticalHitDamagePercent ?? original.CriticalHitDamagePercent,
            CriticalHitIgnoresDamageModifiers = globals.CriticalHitIgnoresDamageModifiers ?? original.CriticalHitIgnoresDamageModifiers,
            DoppelgangerDefinitionLevelCategories = LoadDoppelgangerDefinitionLevelCategories(globals.DoppelgangerDefinitionLevelCategories, original.DoppelgangerDefinitionLevelCategories),
            DoppelgangerLevelInheritance = LoadLevelInheritance(globals.DoppelgangerLevelInheritance, original.DoppelgangerLevelInheritance),
            EnableDoppelgangerImmunity = globals.EnableDoppelgangerImmunity ?? original.EnableDoppelgangerImmunity,
            EnableDrainCriticalHit = globals.EnableDrainCriticalHit ?? original.EnableDrainCriticalHit,
            EnableGiveAdditionalAttackToRetreating = globals.EnableGiveAdditionalAttackToRetreating ?? original.EnableGiveAdditionalAttackToRetreating,
            EnableScenarioBuildings = globals.EnableScenarioBuildings ?? original.EnableScenarioBuildings,
            ExperienceBonusWeaponMaster = globals.ExperienceBonusWeaponMaster ?? original.ExperienceBonusWeaponMaster,
            ItemSummonLevelInheritance = LoadLevelInheritance(globals.ItemSummonLevelInheritance, original.ItemSummonLevelInheritance),
            KeepExperienceAfterUpgrade = globals.KeepExperienceAfterUpgrade ?? original.KeepExperienceAfterUpgrade,
            LeaderExportItemLimit = globals.LeaderExportItemLimit ?? original.LeaderExportItemLimit,
            LeaderUpgradeLimit = LoadLeaderUpgradeLimit(globals.LeaderUpgradeLimit, original.LeaderUpgradeLimit),
            LordGuildmasterBuildingCategory = LoadBuildingCategory(globals.LordGuildmasterBuildingCategory, original.LordGuildmasterBuildingCategory),
            LordMageBuildingCategory = LoadBuildingCategory(globals.LordMageBuildingCategory, original.LordMageBuildingCategory),
            LordWarriorBuildingCategory = LoadBuildingCategory(globals.LordWarriorBuildingCategory, original.LordWarriorBuildingCategory),
            MarketExchangeRates = LoadMarketExchangeRates(globals.MarketExchangeRates, original.MarketExchangeRates),
            MaxArmor = globals.MaxArmor ?? original.MaxArmor,
            MaxAttackDamage = globals.MaxAttackDamage ?? original.MaxAttackDamage,
            MaxAttackHealPercent = globals.MaxAttackHealPercent ?? original.MaxAttackHealPercent,
            MaxCriticalHitDamagePercent = globals.MaxCriticalHitDamagePercent ?? original.MaxCriticalHitDamagePercent,
            MaxCustomAttackDamageUnits = LoadUnits(globals.MaxCustomAttackDamageUnits, original.MaxCustomAttackDamageUnits),
            MaxLeaderAbilities = globals.MaxLeaderAbilities ?? original.MaxLeaderAbilities,
            MaxStackVisionRadius = globals.MaxStackVisionRadius ?? original.MaxStackVisionRadius,
            ModifierStacking = LoadModifierStacking(globals.ModifierStacking, original.ModifierStacking),
            MovementCosts = LoadMovementCosts(globals.MovementCosts, original.MovementCosts),
            PoisonCityDamagePercent = globals.PoisonCityDamagePercent ?? original.PoisonCityDamagePercent,
            PoisonStackDamagePercent = globals.PoisonStackDamagePercent ?? original.PoisonStackDamagePercent,
            ReduceDamagePercentLevel1 = globals.ReduceDamagePercentLevel1 ?? original.ReduceDamagePercentLevel1,
            ReduceDamagePercentLevel2 = globals.ReduceDamagePercentLevel2 ?? original.ReduceDamagePercentLevel2,
            ReduceLevelAttackerExperiencePercent = globals.ReduceLevelAttackerExperiencePercent ?? original.ReduceLevelAttackerExperiencePercent,
            ReduceLevelKeepTypeUnits = LoadUnits(globals.ReduceLevelKeepTypeUnits, original.ReduceLevelKeepTypeUnits),
            ReduceLevelPerHitLimit = globals.ReduceLevelPerHitLimit ?? original.ReduceLevelPerHitLimit,
            RodCost = LoadRodCost(globals.RodCost, original.RodCost),
            SabotageMarketMaxTurns = globals.SabotageMarketMaxTurns ?? original.SabotageMarketMaxTurns,
            SabotageMarketMinTurns = globals.SabotageMarketMinTurns ?? original.SabotageMarketMinTurns,
            ShatterArmorPerHitLimit = globals.ShatterArmorPerHitLimit ?? original.ShatterArmorPerHitLimit,
            ShatterAttackCanMiss = globals.ShatterAttackCanMiss ?? original.ShatterAttackCanMiss,
            ShatterDamageUpgradePercent = globals.ShatterDamageUpgradePercent ?? original.ShatterDamageUpgradePercent,
            SpellPowerRing1 = globals.SpellPowerRing1 ?? original.SpellPowerRing1,
            SpellPowerRing2 = globals.SpellPowerRing2 ?? original.SpellPowerRing2,
            SpellPowerRing3 = globals.SpellPowerRing3 ?? original.SpellPowerRing3,
            SpellPowerRing4 = globals.SpellPowerRing4 ?? original.SpellPowerRing4,
            SplitDamageMultiplier = globals.SplitDamageMultiplier ?? original.SplitDamageMultiplier,
            StealMarketResourceLimit = globals.StealMarketResourceLimit ?? original.StealMarketResourceLimit,
            SummonExperienceKilledPercent = globals.SummonExperienceKilledPercent ?? original.SummonExperienceKilledPercent,
            SummonLevelInheritance = LoadLevelInheritance(globals.SummonLevelInheritance, original.SummonLevelInheritance),
            ThiefProtectionCityLevel1 = globals.ThiefProtectionCityLevel1 ?? original.ThiefProtectionCityLevel1,
            TransformSelfLevelInheritance = LoadLevelInheritance(globals.TransformSelfLevelInheritance, original.TransformSelfLevelInheritance)
        };
    }

    private static AiAccuracyBonusType LoadAiAccuracyBonusType(Db.GlobalsAiAccuracyBonusType? value, AiAccuracyBonusType original)
    {
        if (value is not null)
        {
            return value.Value switch
            {
                Db.GlobalsAiAccuracyBonusType.Absolute => AiAccuracyBonusType.Absolute,
                Db.GlobalsAiAccuracyBonusType.Percent => AiAccuracyBonusType.Percent
            };
        }
        else
        {
            return original;
        }
    }

    private static ImmutableArray<BattleTransformType> LoadBattleItemAllowedTransformTypes(ImmutableArray<Db.TransformType>? value, ImmutableArray<BattleTransformType> original)
    {
        if (value is not null)
        {
            ImmutableArray<BattleTransformType>.Builder types = ImmutableArray.CreateBuilder<BattleTransformType>();

            foreach (Db.TransformType type in value.Value)
            {
                types.Add(ConvertTransformType(type));
            }

            return types.ToImmutable();
        }
        else
        {
            return original;
        }
    }

    private static BattleTransformType ConvertTransformType(Db.TransformType type)
    {
        return type switch
        {
            Db.TransformType.Transform => BattleTransformType.Transform,
            Db.TransformType.TransformSelf => BattleTransformType.TransformSelf,
            Db.TransformType.Doppelganger => BattleTransformType.Doppelganger,
            Db.TransformType.LevelDrain => BattleTransformType.LevelDrain
        };
    }

    private static WorldPlayerBuildingCategory? LoadBuildingCategory(Db.BuildingType? value, WorldPlayerBuildingCategory? original)
    {
        if (value is not null)
        {
            return ConvertBuildingCategory(value.Value);
        }
        else
        {
            return original;
        }
    }

    private static WorldPlayerBuildingCategory ConvertBuildingCategory(Db.BuildingType type)
    {
        return type switch
        {
            Db.BuildingType.Guild => WorldPlayerBuildingCategory.Guild,
            Db.BuildingType.Heal => WorldPlayerBuildingCategory.Heal,
            Db.BuildingType.Magic => WorldPlayerBuildingCategory.Spell,
            Db.BuildingType.Unit => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Fighter => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Mage => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Archer => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Special => WorldPlayerBuildingCategory.Unit,
            Db.BuildingType.Custom => WorldPlayerBuildingCategory.Unit
        };
    }

    private static ImmutableArray<UnitCategory> LoadDoppelgangerDefinitionLevelCategories(ImmutableArray<Db.UnitCategoryType>? value, ImmutableArray<UnitCategory> original)
    {
        if (value is not null)
        {
            ImmutableArray<UnitCategory>.Builder categories = ImmutableArray.CreateBuilder<UnitCategory>();

            foreach (Db.UnitCategoryType category in value.Value)
            {
                categories.Add(ConvertUnitCategory(category));
            }

            return categories.ToImmutable();
        }
        else
        {
            return original;
        }
    }

    private static UnitCategory ConvertUnitCategory(Db.UnitCategoryType category)
    {
        return category switch
        {
            Db.UnitCategoryType.Soldier => UnitCategory.Soldier,
            Db.UnitCategoryType.Noble => UnitCategory.Thief,
            Db.UnitCategoryType.Leader => UnitCategory.Leader,
            Db.UnitCategoryType.Summon => UnitCategory.Summon,
            Db.UnitCategoryType.Illusion => UnitCategory.Illusion,
            Db.UnitCategoryType.NeutralLeader => UnitCategory.NeutralLeader,
            Db.UnitCategoryType.NeutralSoldier => UnitCategory.NeutralSoldier,
            Db.UnitCategoryType.Guardian => UnitCategory.Guardian
        };
    }

    private static BattleUnitLevelInheritance LoadLevelInheritance(Db.GlobalsLevelInheritance? value, BattleUnitLevelInheritance original)
    {
        if (value is not null)
        {
            return value switch
            {
                Db.GlobalsLevelInheritance.Level => new BattleUnitLevelInheritance.Level(),
                Db.GlobalsLevelInheritance.Experience experience => new BattleUnitLevelInheritance.Experience(experience.Percent, experience.MaxLevel),
                Db.GlobalsLevelInheritance.ScaledExperience experience => new BattleUnitLevelInheritance.ScaledExperience(
                    experience.Percent,
                    experience.MaxLevel,
                    experience.NextLevelOffset,
                    experience.NextLevelDivisor)
            };
        }
        else
        {
            return original;
        }
    }

    private static ImmutableArray<WorldResourceExchangeRate> LoadMarketExchangeRates(
        ImmutableArray<Db.GlobalsResourceExchangeRate>? value,
        ImmutableArray<WorldResourceExchangeRate> original)
    {
        if (value is not null)
        {
            ImmutableArray<WorldResourceExchangeRate>.Builder rates = ImmutableArray.CreateBuilder<WorldResourceExchangeRate>();

            foreach (Db.GlobalsResourceExchangeRate rate in value.Value)
            {
                rates.Add(new WorldResourceExchangeRate(
                    ConvertResourceType(rate.PlayerResource),
                    rate.PlayerAmount,
                    ConvertResourceType(rate.MarketResource),
                    rate.MarketAmount));
            }

            return rates.ToImmutable();
        }
        else
        {
            return original;
        }
    }

    private static WorldResourceType ConvertResourceType(Db.ResourceType type)
    {
        return type switch
        {
            Db.ResourceType.Gold => WorldResourceType.Gold,
            Db.ResourceType.Red => WorldResourceType.InfernalMana,
            Db.ResourceType.Yellow => WorldResourceType.LifeMana,
            Db.ResourceType.Orange => WorldResourceType.DeathMana,
            Db.ResourceType.White => WorldResourceType.RuneMana,
            Db.ResourceType.Blue => WorldResourceType.GroveMana
        };
    }

    private static UnitModifierStacking LoadModifierStacking(Db.GlobalsModifierStacking? value, UnitModifierStacking original)
    {
        if (value is not null)
        {
            UnitModifierStackingType experienceKilled;

            if (value.ExperienceKilled is not null)
            {
                experienceKilled = ConvertModifierStackingType(value.ExperienceKilled.Value);
            }
            else
            {
                experienceKilled = original.ExperienceKilled;
            }

            UnitModifierStackingType experienceNextLevel;

            if (value.ExperienceNextLevel is not null)
            {
                experienceNextLevel = ConvertModifierStackingType(value.ExperienceNextLevel.Value);
            }
            else
            {
                experienceNextLevel = original.ExperienceNextLevel;
            }

            UnitModifierStackingType heal;

            if (value.Heal is not null)
            {
                heal = ConvertModifierStackingType(value.Heal.Value);
            }
            else
            {
                heal = original.Heal;
            }

            return new UnitModifierStacking(
                MaxMovement: ConvertModifierStackingType(value.MaxMovement),
                VisionRadius: ConvertModifierStackingType(value.VisionRadius),
                Hitpoints: ConvertModifierStackingType(value.Hitpoints),
                RegenerationPercent: ConvertModifierStackingType(value.RegenerationPercent),
                Armor: ConvertModifierStackingType(value.Armor),
                Initiative: ConvertModifierStackingType(value.Initiative),
                ExperienceKilled: experienceKilled,
                ExperienceNextLevel: experienceNextLevel,
                Damage: ConvertModifierStackingType(value.Damage),
                Accuracy: ConvertModifierStackingType(value.Accuracy),
                Heal: heal,
                DrainPercent: ConvertModifierStackingType(value.DrainPercent),
                PurchaseDiscountPercent: ConvertModifierStackingType(value.PurchaseDiscountPercent));
        }
        else
        {
            return original;
        }
    }

    private static UnitModifierStackingType ConvertModifierStackingType(Db.GlobalsModifierStackingType type)
    {
        return type switch
        {
            Db.GlobalsModifierStackingType.Chain => UnitModifierStackingType.Chain,
            Db.GlobalsModifierStackingType.Sum => UnitModifierStackingType.Sum,
            Db.GlobalsModifierStackingType.Max => UnitModifierStackingType.Max
        };
    }

    private static WorldMovementCosts LoadMovementCosts(Db.GlobalsMovementCosts? value, WorldMovementCosts original)
    {
        if (value is not null)
        {
            return new WorldMovementCosts(
                Plain: value.Plain,
                PlainLeaderDead: value.PlainLeaderDead,
                Road: value.Road,
                Forest: value.Forest,
                ForestLeaderDead: value.ForestLeaderDead,
                ForestWithAbility: value.ForestWithAbility,
                Water: value.Water,
                WaterLeaderDead: value.WaterLeaderDead,
                WaterWithAbility: value.WaterWithAbility,
                WaterOnly: value.WaterOnly);
        }
        else
        {
            return original;
        }
    }

    private static WorldResourceSet LoadRodCost(Db.ResourceSet? value, WorldResourceSet original)
    {
        if (value is not null)
        {
            return ConvertResourceSet(value.Value);
        }
        else
        {
            return original;
        }
    }

    private static WorldResourceSet ConvertResourceSet(Db.ResourceSet resources)
    {
        return new WorldResourceSet(
            resources.Gold,
            resources.DeathMana,
            resources.RuneMana,
            resources.LifeMana,
            resources.InfernalMana,
            resources.GroveMana);
    }

    private static LeaderUpgradeLimit? LoadLeaderUpgradeLimit(Db.GlobalsLeaderUpgradeLimit? value, LeaderUpgradeLimit? original)
    {
        if (value is not null)
        {
            ImmutableArray<UnitModifierDefinitionId>.Builder modifierIds = ImmutableArray.CreateBuilder<UnitModifierDefinitionId>();

            foreach (Db.Id id in value.Modifiers)
            {
                modifierIds.Add(new UnitModifierDefinitionId(id.Value));
            }

            return new LeaderUpgradeLimit(modifierIds.ToImmutable(), value.MinLevels);
        }
        else
        {
            return original;
        }
    }

    private static ImmutableArray<UnitDefinitionId> LoadUnits(ImmutableArray<Db.Id>? value, ImmutableArray<UnitDefinitionId> original)
    {
        if (value is not null)
        {
            ImmutableArray<UnitDefinitionId>.Builder unitIds = ImmutableArray.CreateBuilder<UnitDefinitionId>();

            foreach (Db.Id id in value.Value)
            {
                unitIds.Add(new UnitDefinitionId(id.Value));
            }

            return unitIds.ToImmutable();
        }
        else
        {
            return original;
        }
    }
}
