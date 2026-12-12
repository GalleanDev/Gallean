using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class GlobalVariablesLoader
{
    public static GlobalVariables Load(Db.Globals globals)
    {
        GlobalVariables original = new();

        return original with
        {
            AllowRetreatedUnitsToUpgrade = globals.AllowRetreatedUnitsToUpgrade ?? original.AllowRetreatedUnitsToUpgrade,
            BribeCostMultiplier = globals.BribeCostMultiplier ?? original.BribeCostMultiplier,
            CapitalCaptureSpellChance = globals.CapitalCaptureSpellChance ?? original.CapitalCaptureSpellChance,
            CapitalTerrainTilesPerTurn = globals.CapitalTerrainTilesPerTurn ?? original.CapitalTerrainTilesPerTurn,
            CityTerrainTilesPerTurnLevel1 = globals.CityTerrainTilesPerTurnLevel1 ?? original.CityTerrainTilesPerTurnLevel1,
            CriticalHitAccuracy = globals.CriticalHitAccuracy ?? original.CriticalHitAccuracy,
            CriticalHitDamagePercent = globals.CriticalHitDamagePercent ?? original.CriticalHitDamagePercent,
            ExperienceBonusWeaponMaster = globals.ExperienceBonusWeaponMaster ?? original.ExperienceBonusWeaponMaster,
            KeepExperienceAfterUpgrade = globals.KeepExperienceAfterUpgrade ?? original.KeepExperienceAfterUpgrade,
            KeepLevelOnTransformSelf = globals.KeepLevelOnTransformSelf ?? original.KeepLevelOnTransformSelf,
            MaxArmor = globals.MaxArmor ?? original.MaxArmor,
            MaxAttackDamage = globals.MaxAttackDamage ?? original.MaxAttackDamage,
            MaxLeaderAbilities = globals.MaxLeaderAbilities ?? original.MaxLeaderAbilities,
            MaxStackVisionRadius = globals.MaxStackVisionRadius ?? original.MaxStackVisionRadius,
            ModifierStacking = LoadModifierStacking(globals.ModifierStacking, original.ModifierStacking),
            MovementCosts = LoadMovementCosts(globals.MovementCosts, original.MovementCosts),
            PoisonCityDamagePercent = globals.PoisonCityDamagePercent ?? original.PoisonCityDamagePercent,
            PoisonStackDamagePercent = globals.PoisonStackDamagePercent ?? original.PoisonStackDamagePercent,
            ReduceDamagePercentLevel1 = globals.ReduceDamagePercentLevel1 ?? original.ReduceDamagePercentLevel1,
            ReduceDamagePercentLevel2 = globals.ReduceDamagePercentLevel2 ?? original.ReduceDamagePercentLevel2,
            ReduceLevelAttackerExperiencePercent = globals.ReduceLevelAttackerExperiencePercent ?? original.ReduceLevelAttackerExperiencePercent,
            ReduceLevelKeepTypeUnits = LoadReduceLevelKeepTypeUnits(globals.ReduceLevelKeepTypeUnits, original.ReduceLevelKeepTypeUnits),
            ReduceLevelPerHitLimit = globals.ReduceLevelPerHitLimit ?? original.ReduceLevelPerHitLimit,
            RodCost = LoadRodCost(globals.RodCost, original.RodCost),
            ShatterArmorPerHitLimit = globals.ShatterArmorPerHitLimit ?? original.ShatterArmorPerHitLimit,
            ShatterAttackCanMiss = globals.ShatterAttackCanMiss ?? original.ShatterAttackCanMiss,
            ShatterDamageUpgradePercent = globals.ShatterDamageUpgradePercent ?? original.ShatterDamageUpgradePercent,
            SpellPowerRing1 = globals.SpellPowerRing1 ?? original.SpellPowerRing1,
            SpellPowerRing2 = globals.SpellPowerRing2 ?? original.SpellPowerRing2,
            SpellPowerRing3 = globals.SpellPowerRing3 ?? original.SpellPowerRing3,
            SpellPowerRing4 = globals.SpellPowerRing4 ?? original.SpellPowerRing4,
            SummonExperienceSource = LoadSummonExperienceSource(globals.SummonExperienceSource, original.SummonExperienceSource),
            ThiefProtectionCityLevel1 = globals.ThiefProtectionCityLevel1 ?? original.ThiefProtectionCityLevel1
        };
    }

    private static UnitModifierStacking LoadModifierStacking(Db.GlobalsModifierStacking? value, UnitModifierStacking original)
    {
        if (value is not null)
        {
            return new UnitModifierStacking(
                MaxMovement: ConvertModifierStackingType(value.MaxMovement),
                VisionRadius: ConvertModifierStackingType(value.VisionRadius),
                Hitpoints: ConvertModifierStackingType(value.Hitpoints),
                RegenerationPercent: ConvertModifierStackingType(value.RegenerationPercent),
                Armor: ConvertModifierStackingType(value.Armor),
                Initiative: ConvertModifierStackingType(value.Initiative),
                Damage: ConvertModifierStackingType(value.Damage),
                Accuracy: ConvertModifierStackingType(value.Accuracy),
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

    private static ImmutableArray<UnitDefinitionId> LoadReduceLevelKeepTypeUnits(ImmutableArray<Db.Id>? value, ImmutableArray<UnitDefinitionId> original)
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

    private static SummonExperienceSource LoadSummonExperienceSource(Db.GlobalsSummonExperienceSource? value, SummonExperienceSource original)
    {
        if (value is not null)
        {
            return new SummonExperienceSource.Summoner(value.SummonerPercent, value.SummonerMaxLevel);
        }
        else
        {
            return original;
        }
    }
}
