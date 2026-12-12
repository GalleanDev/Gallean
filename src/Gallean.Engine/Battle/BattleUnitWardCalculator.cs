using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class BattleUnitWardCalculator
{
    public static ImmutableArray<UnitWard> GetInitialWards(BattleUnit unit, IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitWard>.Builder wards = unit.Wards.ToBuilder();

        wards.AddRange(UnitStatsCalculator.GetWards(definitions.GetUnit(unit.DefinitionId), unit.Modifiers, definitions));

        return wards.ToImmutable();
    }

    public static IReadOnlyList<BattleUnitWardModifier> GetGrantableModifiers(
        BattleUnit unit,
        BattleUnitId casterId,
        UnitAttackDefinition attack,
        IGameDefinitionProvider definitions)
    {
        List<BattleUnitWardModifier> grants = [];

        foreach (UnitModifierDefinitionId modifierId in attack.WardModifierIds)
        {
            if (unit.WardModifiers.All(existing => existing.ModifierId != modifierId))
            {
                UnitModifierDefinition modifier = definitions.GetUnitModifier(modifierId);
                UnitWard? ward = FindGrantableWard(unit, modifier, grants);

                if (ward is not null || !RequiresWard(modifier))
                {
                    grants.Add(new BattleUnitWardModifier(casterId, modifierId, ward));
                }
            }
        }

        return grants;
    }

    public static UnitWard? FindBlockingWard(BattleUnit target, UnitAttackDefinition attack)
    {
        UnitWard? ward;

        ward = FindWardByCategory(target, attack, UnitWardCategory.Always);
        if (ward is not null)
        {
            return ward;
        }

        ward = FindWardByCategory(target, attack, UnitWardCategory.Once);
        if (ward is not null)
        {
            return ward;
        }

        return null;
    }

    private static UnitWard? FindGrantableWard(BattleUnit unit, UnitModifierDefinition modifier, IReadOnlyList<BattleUnitWardModifier> grants)
    {
        foreach (UnitWard ward in modifier.Effects.Wards)
        {
            if (!unit.Wards.Contains(ward) && grants.All(grant => grant.Ward != ward))
            {
                return ward;
            }
        }

        return null;
    }

    private static bool RequiresWard(UnitModifierDefinition modifier)
    {
        return modifier.ConditionalEffects.IsEmpty &&
               modifier.Effects.Wards.Length > 0 &&
               modifier.Effects.Hitpoints == default &&
               modifier.Effects.RegenerationPercent == 0 &&
               modifier.Effects.Armor == default;
    }

    private static UnitWard? FindWardByCategory(BattleUnit target, UnitAttackDefinition attack, UnitWardCategory category)
    {
        foreach (UnitWard ward in target.Wards)
        {
            if (ward.Category == category && BlocksAttack(ward, attack))
            {
                return ward;
            }
        }

        return null;
    }

    private static bool BlocksAttack(UnitWard ward, UnitAttackDefinition attack)
    {
        return ward switch
        {
            UnitAttackClassWard classWard => classWard.AttackType == attack.Type,
            UnitAttackSourceWard sourceWard => sourceWard.Source == attack.Source
        };
    }
}
