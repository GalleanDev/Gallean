using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitAttackStatsCalculator
{
    public static UnitAttackStats CalculateForUnit(
        UnitDefinition definition,
        UnitAttackDefinition attack,
        int level,
        int hitpoints,
        ImmutableArray<UnitModifier> modifiers,
        LeaderAbility abilities,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(modifiers, definition, level, hitpoints, definitions, globals);
        UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.Calculate(definition, level, definitions);
        int maxDamage = GetMaxDamage(definition, globals);

        int accuracy = attack.Accuracy > 0 ? attack.Accuracy + upgrade.Accuracy : attack.Accuracy;
        int damage = attack.Damage > 0 ? attack.Damage + GetDamageUpgrade(attack, upgrade, globals) : attack.Damage;
        int heal = attack.Heal > 0 ? attack.Heal + upgrade.Heal : 0;
        int modifierDrainPercent = 0;

        if (attack.Accuracy > 0)
        {
            ImmutableArray<UnitStatModifier> accuracyModifiers = [.. effects.Select(modifierEffects => modifierEffects.Accuracy)];
            accuracy = UnitStatModifierCalculator.ApplyStat(accuracyModifiers, accuracy, globals.MinAttackAccuracy, globals.MaxAttackAccuracy, globals.ModifierStacking.Accuracy);
        }

        if (attack.Damage > 0)
        {
            ImmutableArray<UnitStatModifier> damageModifiers = [.. effects.Select(modifierEffects => modifierEffects.Damage)];
            damage = UnitStatModifierCalculator.ApplyStat(damageModifiers, damage, globals.MinAttackDamage, maxDamage, globals.ModifierStacking.Damage);
        }

        if (attack.Heal > 0)
        {
            ImmutableArray<UnitStatModifier> healModifiers = [.. effects.Select(modifierEffects => modifierEffects.Heal)];
            heal = UnitStatModifierCalculator.ApplyStat(healModifiers, heal, globals.MinAttackHeal, int.MaxValue, globals.ModifierStacking.Heal);
        }

        if (attack.Type is UnitAttackType.Damage or UnitAttackType.DrainLife or UnitAttackType.DrainLifeOverflow)
        {
            ImmutableArray<int> drainModifiers = [.. effects.Select(modifierEffects => modifierEffects.DrainPercent)];
            modifierDrainPercent = UnitStatModifierCalculator.ApplyRate(drainModifiers, 0, globals.ModifierStacking.DrainPercent);
        }

        return WithGlobalLimits(definition, attack, accuracy, damage, heal, modifierDrainPercent, abilities, definitions, globals);
    }

    public static UnitAttackStats CalculateForItem(
        UnitDefinition definition,
        UnitAttackDefinition attack,
        LeaderAbility abilities,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        return WithGlobalLimits(definition, attack, attack.Accuracy, attack.Damage, attack.Heal, modifierDrainPercent: 0, abilities, definitions, globals);
    }

    private static int GetMaxDamage(UnitDefinition definition, GlobalVariables globals)
    {
        if (globals.MaxCustomAttackDamageUnits.Contains(definition.Id))
        {
            return globals.MaxCustomAttackDamage;
        }
        else
        {
            return globals.MaxAttackDamage;
        }
    }

    private static int GetAccuracyReductionPerTarget(UnitDefinition definition, IGameDefinitionProvider definitions, GlobalVariables globals)
    {
        if (definition is { Category: UnitCategory.Leader, Attack.Reach.Area: UnitAttackArea.All })
        {
            WorldRaceDefinition race = definitions.GetRace(definition.Race);

            if (race.Leaders.Contains(definition.Id))
            {
                return globals.AccuracyReductionPerTarget;
            }
            else
            {
                return 0;
            }
        }
        else
        {
            return 0;
        }
    }

    private static UnitAttackStats WithGlobalLimits(
        UnitDefinition definition,
        UnitAttackDefinition attack,
        int accuracy,
        int damage,
        int heal,
        int modifierDrainPercent,
        LeaderAbility abilities,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        int maxDamage = GetMaxDamage(definition, globals);

        return new UnitAttackStats(
            Math.Min(accuracy, globals.MaxAttackAccuracy),
            GetAccuracyReductionPerTarget(definition, definitions, globals),
            Math.Min(damage, maxDamage),
            maxDamage,
            heal,
            GetAttackDrainPercent(attack, globals) + modifierDrainPercent,
            GetIncreaseDamagePercent(attack, globals),
            GetReduceDamagePercent(attack, globals),
            GetReduceInitiativePercent(attack, globals),
            GetCriticalHitDamagePercent(attack, abilities, globals),
            GetCriticalHitAccuracy(attack, abilities, globals),
            1.0);
    }

    private static int GetAttackDrainPercent(UnitAttackDefinition attack, GlobalVariables globals)
    {
        return attack.Type switch
        {
            UnitAttackType.DrainLife => globals.DrainHealPercent,
            UnitAttackType.DrainLifeOverflow => globals.DrainOverflowHealPercent,
            UnitAttackType.Damage => 0,
            UnitAttackType.Paralyze => 0,
            UnitAttackType.Heal => 0,
            UnitAttackType.Fear => 0,
            UnitAttackType.IncreaseDamage => 0,
            UnitAttackType.Petrify => 0,
            UnitAttackType.ReduceDamage => 0,
            UnitAttackType.ReduceInitiative => 0,
            UnitAttackType.Poison => 0,
            UnitAttackType.Frostbite => 0,
            UnitAttackType.Revive => 0,
            UnitAttackType.Cure => 0,
            UnitAttackType.Summon => 0,
            UnitAttackType.ReduceLevel => 0,
            UnitAttackType.GiveAdditionalAttack => 0,
            UnitAttackType.Doppelganger => 0,
            UnitAttackType.TransformSelf => 0,
            UnitAttackType.TransformEnemy => 0,
            UnitAttackType.Blister => 0,
            UnitAttackType.GiveProtection => 0,
            UnitAttackType.ReduceArmor => 0
        };
    }

    private static int GetDamageUpgrade(UnitAttackDefinition attack, UnitDynamicUpgrade upgrade, GlobalVariables globals)
    {
        if (attack.Type is UnitAttackType.ReduceArmor)
        {
            return (int)Math.Round(upgrade.Damage * globals.ShatterDamageUpgradePercent / 100.0, MidpointRounding.AwayFromZero);
        }
        else
        {
            return upgrade.Damage;
        }
    }

    private static bool HasCriticalHit(UnitAttackDefinition attack, LeaderAbility abilities, GlobalVariables globals)
    {
        return CanCriticalHit(attack.Type, globals) && (attack.HasCriticalHit || abilities.HasFlag(LeaderAbility.CriticalHit));
    }

    private static bool CanCriticalHit(UnitAttackType type, GlobalVariables globals)
    {
        if (type is UnitAttackType.DrainLife or UnitAttackType.DrainLifeOverflow)
        {
            return globals.EnableDrainCriticalHit;
        }
        else
        {
            return type is UnitAttackType.Damage;
        }
    }

    private static int GetCriticalHitDamagePercent(UnitAttackDefinition attack, LeaderAbility abilities, GlobalVariables globals)
    {
        if (HasCriticalHit(attack, abilities, globals))
        {
            return attack.CriticalHitDamagePercent ?? globals.CriticalHitDamagePercent;
        }
        else
        {
            return 0;
        }
    }

    private static int GetCriticalHitAccuracy(UnitAttackDefinition attack, LeaderAbility abilities, GlobalVariables globals)
    {
        if (HasCriticalHit(attack, abilities, globals))
        {
            return attack.CriticalHitAccuracy ?? globals.CriticalHitAccuracy;
        }
        else
        {
            return 0;
        }
    }

    private static int GetIncreaseDamagePercent(UnitAttackDefinition attack, GlobalVariables globals)
    {
        if (attack.Type is UnitAttackType.IncreaseDamage)
        {
            return attack.Level switch
            {
                1 => globals.IncreaseDamagePercentLevel1,
                2 => globals.IncreaseDamagePercentLevel2,
                3 => globals.IncreaseDamagePercentLevel3,
                4 => globals.IncreaseDamagePercentLevel4,
                _ => throw new ArgumentOutOfRangeException(nameof(attack), attack, null)
            };
        }
        else
        {
            return 0;
        }
    }

    private static int GetReduceDamagePercent(UnitAttackDefinition attack, GlobalVariables globals)
    {
        if (attack.Type is UnitAttackType.ReduceDamage)
        {
            return attack.Level switch
            {
                1 => globals.ReduceDamagePercentLevel1,
                2 => globals.ReduceDamagePercentLevel2,
                _ => throw new ArgumentOutOfRangeException(nameof(attack), attack, null)
            };
        }
        else
        {
            return 0;
        }
    }

    private static int GetReduceInitiativePercent(UnitAttackDefinition attack, GlobalVariables globals)
    {
        if (attack.Type is UnitAttackType.ReduceInitiative)
        {
            return globals.ReduceInitiativePercent;
        }
        else
        {
            return 0;
        }
    }
}
