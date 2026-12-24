using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class BattleUnitWardCalculator
{
    public static ImmutableArray<UnitWard> GetWards(BattleUnit unit, IGameDefinitionProvider definitions, GlobalVariables globals)
    {
        UnitDefinition definition = definitions.GetUnit(unit.DefinitionId);
        ImmutableArray<UnitWard> wards = UnitStatsCalculator.GetWards(definition, unit.Level, unit.Hitpoints, unit.Modifiers, definitions, globals);

        return wards.RemoveAll(ward => unit.ConsumedWards.Contains(ward));
    }

    public static ImmutableArray<UnitWard> GetModifierWards(
        BattleUnit unit,
        UnitModifierDefinition modifier,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitDefinition definition = definitions.GetUnit(unit.DefinitionId);

        return UnitStatsCalculator.GetModifierWards(definition, unit.Level, unit.Hitpoints, unit.Modifiers, modifier, definitions, globals);
    }

    public static IReadOnlyList<BattleUnitWardModifier> GetGrantableModifiers(
        BattleUnit unit,
        BattleUnitId casterId,
        UnitAttackStats attackStats,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitWard> wards = GetWards(unit, definitions, globals);
        List<BattleUnitWardModifier> grants = [];

        foreach (UnitModifierDefinitionId modifierId in attackStats.WardModifierIds)
        {
            if (unit.WardModifiers.All(existing => existing.ModifierId != modifierId))
            {
                UnitModifierDefinition modifier = definitions.GetUnitModifier(modifierId);
                ImmutableArray<UnitWard> modifierWards = GetModifierWards(unit, modifier, definitions, globals);
                UnitWard? ward = FindGrantableWard(wards, modifierWards, grants);

                if (ward is not null || !RequiresWard(modifier))
                {
                    grants.Add(new BattleUnitWardModifier(casterId, modifierId, ward));
                }
            }
        }

        return grants;
    }

    public static UnitWard? FindBlockingWard(
        BattleUnit target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        if (IsAttackWardable(attack.Type, globals))
        {
            ImmutableArray<UnitWard> wards = GetWards(target, definitions, globals);
            UnitWard? ward;

            ward = FindWardByCategory(wards, attack, attackStats, UnitWardCategory.Always);
            if (ward is not null)
            {
                return ward;
            }

            ward = FindWardByCategory(wards, attack, attackStats, UnitWardCategory.Once);
            if (ward is not null)
            {
                return ward;
            }

            return null;
        }
        else
        {
            return null;
        }
    }

    private static UnitWard? FindGrantableWard(
        ImmutableArray<UnitWard> wards,
        ImmutableArray<UnitWard> modifierWards,
        IReadOnlyList<BattleUnitWardModifier> grants)
    {
        foreach (UnitWard ward in modifierWards)
        {
            if (!HasWard(wards, ward) && grants.All(grant => grant.Ward != ward))
            {
                return ward;
            }
        }

        return null;

        static bool HasWard(ImmutableArray<UnitWard> wards, UnitWard ward)
        {
            UnitWard alwaysWard = ward with { Category = UnitWardCategory.Always };

            foreach (UnitWard unitWard in wards)
            {
                if (unitWard == ward || unitWard == alwaysWard)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private static bool RequiresWard(UnitModifierDefinition modifier)
    {
        return modifier.ConditionalEffects.IsEmpty &&
               modifier.Effects.Wards.Length > 0 &&
               modifier.Effects.Hitpoints == default &&
               modifier.Effects.RegenerationPercent == 0 &&
               modifier.Effects.Armor == default;
    }

    private static bool IsAttackWardable(UnitAttackType type, GlobalVariables globals)
    {
        if (type is UnitAttackType.Doppelganger)
        {
            return globals.EnableDoppelgangerImmunity;
        }
        else
        {
            UnitAttackTypeInfo info = type.GetInfo();

            return info.IsWardable;
        }
    }

    private static UnitWard? FindWardByCategory(
        ImmutableArray<UnitWard> wards,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats,
        UnitWardCategory category)
    {
        foreach (UnitWard ward in wards)
        {
            if (ward.Category == category && BlocksAttack(ward, attack, attackStats))
            {
                return ward;
            }
        }

        return null;
    }

    private static bool BlocksAttack(UnitWard ward, UnitAttackDefinition attack, UnitAttackStats attackStats)
    {
        return ward switch
        {
            UnitAttackClassWard classWard => classWard.AttackType == attack.Type,
            UnitAttackSourceWard sourceWard => sourceWard.Source == attackStats.Source
        };
    }
}
