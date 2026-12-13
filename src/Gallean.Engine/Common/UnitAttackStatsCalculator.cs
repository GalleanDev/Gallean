using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitAttackStatsCalculator
{
    private const int MinLevel = 1;
    private const int MaxIncreaseDamageLevel = 4;
    private const int MaxReduceDamageLevel = 2;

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

        return CalculateInternal(definition, attack, level, effects, abilities, definitions, globals);
    }

    public static UnitAttackStats CalculateForUnitSecondaryAttack(
        UnitDefinition definition,
        UnitAttackDefinition attack,
        int level,
        int hitpoints,
        ImmutableArray<UnitModifier> modifiers,
        LeaderAbility abilities,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetSecondaryAttackEffects(modifiers, definition, level, hitpoints, definitions, globals);

        return CalculateInternal(definition, attack, level, effects, abilities, definitions, globals);
    }

    private static UnitAttackStats CalculateInternal(
        UnitDefinition definition,
        UnitAttackDefinition attack,
        int level,
        ImmutableArray<UnitModifierEffects> effects,
        LeaderAbility abilities,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.CalculateForAttack(definition, attack, level, definitions);
        int maxDamage = GetMaxDamage(definition, globals);
        int maxHeal = GetMaxHeal(maxDamage, globals);

        int accuracy = attack.Accuracy > 0 ? attack.Accuracy + upgrade.Accuracy : attack.Accuracy;
        int unmodifiedDamage = attack.Damage > 0 ? attack.Damage + GetDamageUpgrade(attack, upgrade, globals) : attack.Damage;
        int damage = unmodifiedDamage;
        int heal = attack.Heal > 0 ? Math.Min(attack.Heal + upgrade.Heal, maxHeal) : 0;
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
            heal = UnitStatModifierCalculator.ApplyStat(healModifiers, heal, globals.MinAttackHeal, maxHeal, globals.ModifierStacking.Heal);
        }

        if (attack.Type is UnitAttackType.Damage or UnitAttackType.DrainLife or UnitAttackType.DrainLifeOverflow)
        {
            ImmutableArray<int> drainModifiers = [.. effects.Select(modifierEffects => modifierEffects.DrainPercent)];
            modifierDrainPercent = UnitStatModifierCalculator.ApplyRate(drainModifiers, 0, globals.ModifierStacking.DrainPercent);
        }

        return WithGlobalLimits(
            definition,
            attack,
            accuracy,
            damage,
            unmodifiedDamage,
            heal,
            modifierDrainPercent,
            effects,
            abilities,
            definitions,
            globals);
    }

    public static UnitAttackStats CalculateForItem(
        UnitDefinition definition,
        UnitAttackDefinition attack,
        LeaderAbility abilities,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        return WithGlobalLimits(
            definition,
            attack,
            attack.Accuracy,
            attack.Damage,
            attack.Damage,
            attack.Heal,
            modifierDrainPercent: 0,
            effects: [],
            abilities,
            definitions,
            globals);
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

    private static int GetMaxHeal(int maxDamage, GlobalVariables globals)
    {
        if (globals.MaxAttackHealPercent is { } percent)
        {
            return maxDamage * percent / 100;
        }
        else
        {
            return int.MaxValue;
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
        int unmodifiedDamage,
        int heal,
        int modifierDrainPercent,
        ImmutableArray<UnitModifierEffects> effects,
        LeaderAbility abilities,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        int maxDamage = GetMaxDamage(definition, globals);
        int criticalHitDamagePercent = GetCriticalHitDamagePercent(attack, abilities, effects, globals);

        return new UnitAttackStats(
            GetSource(attack, effects),
            GetReach(attack, effects),
            IsInfinite(attack, effects),
            effects.Sum(modifierEffects => modifierEffects.AttackInfiniteChancePercent),
            Math.Min(accuracy, globals.MaxAttackAccuracy),
            GetAccuracyReductionPerTarget(definition, definitions, globals),
            Math.Min(damage, maxDamage),
            maxDamage,
            heal,
            GetAttackDrainPercent(attack, globals) + modifierDrainPercent,
            GetIncreaseDamagePercent(attack, effects, globals),
            GetReduceDamagePercent(attack, effects, globals),
            GetReduceInitiativePercent(attack, globals),
            criticalHitDamagePercent,
            GetCriticalHitAccuracy(attack, abilities, effects, globals),
            GetCriticalHitDamage(Math.Min(damage, maxDamage), Math.Min(unmodifiedDamage, maxDamage), criticalHitDamagePercent, globals),
            GetDamageRatio(attack, effects, globals),
            1.0,
            GetWardModifierIds(attack, effects));
    }

    private static UnitAttackSource GetSource(UnitAttackDefinition attack, ImmutableArray<UnitModifierEffects> effects)
    {
        UnitAttackSource source = attack.Source;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            source = modifierEffects.AttackSource ?? source;
        }

        return source;
    }

    private static UnitAttackReach GetReach(UnitAttackDefinition attack, ImmutableArray<UnitModifierEffects> effects)
    {
        UnitAttackReach reach = attack.Reach;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            reach = modifierEffects.AttackReach ?? reach;
        }

        if (reach.Area is UnitAttackArea.All)
        {
            return reach;
        }
        else
        {
            return reach with { Area = GetArea(reach.Area, effects) };
        }
    }

    private static UnitAttackArea GetArea(UnitAttackArea reachArea, ImmutableArray<UnitModifierEffects> effects)
    {
        UnitAttackArea area = reachArea;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            foreach (UnitAttackStatusUnits statusUnits in modifierEffects.AttackStatusUnits)
            {
                area = new UnitAttackArea.StatusUnits(statusUnits.Type, statusUnits.ChancePercent, area);
            }
        }

        int chancePercent = effects.Sum(modifierEffects => modifierEffects.AttackChancePickPercent);
        int woundChancePercent = effects.Sum(modifierEffects => modifierEffects.AttackWoundChancePickPercent);

        if (chancePercent > 0 || woundChancePercent > 0)
        {
            area = new UnitAttackArea.ChancePick(chancePercent, woundChancePercent, area);
        }

        return area;
    }

    private static bool IsInfinite(UnitAttackDefinition attack, ImmutableArray<UnitModifierEffects> effects)
    {
        bool isInfinite = attack.IsInfinite;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            isInfinite = modifierEffects.AttackIsInfinite ?? isInfinite;
        }

        return isInfinite;
    }

    private static UnitAttackDamageRatio GetDamageRatio(UnitAttackDefinition attack, ImmutableArray<UnitModifierEffects> effects, GlobalVariables globals)
    {
        return attack.DamageRatio switch
        {
            UnitAttackDamageRatio.Additional data => GetModifiedDamageRatio(data.Percent, false, effects, globals),
            UnitAttackDamageRatio.Repeat data => GetModifiedDamageRatio(data.Percent, true, effects, globals),
            UnitAttackDamageRatio.Split data => data
        };
    }

    private static UnitAttackDamageRatio GetModifiedDamageRatio(
        int attackPercent,
        bool attackRepeats,
        ImmutableArray<UnitModifierEffects> effects,
        GlobalVariables globals)
    {
        int percent = attackPercent;
        bool repeats = attackRepeats;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            percent = modifierEffects.AttackDamageRatioPercent ?? percent;
            repeats = repeats || modifierEffects.RepeatAttackDamageRatio;
        }

        percent += effects.Sum(modifierEffects => modifierEffects.AttackDamageRatioBonus);
        percent = Math.Clamp(percent, 0, globals.MaxAttackDamageRatioPercent);

        if (repeats)
        {
            return new UnitAttackDamageRatio.Repeat(percent);
        }
        else
        {
            return new UnitAttackDamageRatio.Additional(percent);
        }
    }

    private static ImmutableArray<UnitModifierDefinitionId> GetWardModifierIds(UnitAttackDefinition attack, ImmutableArray<UnitModifierEffects> effects)
    {
        if (attack.Type is UnitAttackType.GiveProtection)
        {
            ImmutableArray<UnitModifierDefinitionId>.Builder wardModifierIds = ImmutableArray.CreateBuilder<UnitModifierDefinitionId>();

            wardModifierIds.AddRange(attack.WardModifierIds);

            foreach (UnitModifierEffects modifierEffects in effects)
            {
                foreach (UnitModifierDefinitionId modifierId in modifierEffects.AttackWardModifierIds)
                {
                    if (!wardModifierIds.Contains(modifierId))
                    {
                        wardModifierIds.Add(modifierId);
                    }
                }
            }

            return wardModifierIds.ToImmutable();
        }
        else
        {
            return [];
        }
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

    private static UnitCriticalHit? GetCriticalHit(
        UnitAttackDefinition attack,
        LeaderAbility abilities,
        ImmutableArray<UnitModifierEffects> effects,
        GlobalVariables globals)
    {
        UnitCriticalHit attackCriticalHit = new(attack.CriticalHitDamagePercent, attack.CriticalHitAccuracy);
        UnitCriticalHit? modifierCriticalHit = null;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            modifierCriticalHit = modifierEffects.CriticalHit ?? modifierCriticalHit;
        }

        if (!CanCriticalHit(attack.Type, globals))
        {
            return null;
        }
        else if (attack.HasCriticalHit)
        {
            return attackCriticalHit;
        }
        else if (modifierCriticalHit is not null)
        {
            return new UnitCriticalHit(
                modifierCriticalHit.DamagePercent ?? attackCriticalHit.DamagePercent,
                modifierCriticalHit.Accuracy ?? attackCriticalHit.Accuracy);
        }
        else if (abilities.HasFlag(LeaderAbility.CriticalHit))
        {
            return attackCriticalHit;
        }
        else
        {
            return null;
        }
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

    private static int GetCriticalHitDamagePercent(
        UnitAttackDefinition attack,
        LeaderAbility abilities,
        ImmutableArray<UnitModifierEffects> effects,
        GlobalVariables globals)
    {
        UnitCriticalHit? criticalHit = GetCriticalHit(attack, abilities, effects, globals);

        if (criticalHit is not null)
        {
            int damagePercent = criticalHit.DamagePercent ?? globals.CriticalHitDamagePercent;
            int bonus = effects.Sum(modifierEffects => modifierEffects.CriticalHitDamagePercent);
            int maxBonus = effects.Sum(modifierEffects => modifierEffects.MaxCriticalHitDamagePercent);

            return Math.Clamp(damagePercent + bonus, globals.MinCriticalHitDamagePercent, globals.MaxCriticalHitDamagePercent + maxBonus);
        }
        else
        {
            return 0;
        }
    }

    private static int GetCriticalHitDamage(int damage, int unmodifiedDamage, int damagePercent, GlobalVariables globals)
    {
        if (globals.CriticalHitIgnoresDamageModifiers)
        {
            return unmodifiedDamage * damagePercent / 100;
        }
        else
        {
            return damage * damagePercent / 100;
        }
    }

    private static int GetCriticalHitAccuracy(
        UnitAttackDefinition attack,
        LeaderAbility abilities,
        ImmutableArray<UnitModifierEffects> effects,
        GlobalVariables globals)
    {
        UnitCriticalHit? criticalHit = GetCriticalHit(attack, abilities, effects, globals);

        if (criticalHit is not null)
        {
            int accuracy = criticalHit.Accuracy ?? globals.CriticalHitAccuracy;
            int bonus = effects.Sum(modifierEffects => modifierEffects.CriticalHitAccuracy);

            return Math.Clamp(accuracy + bonus, globals.MinAttackAccuracy, globals.MaxAttackAccuracy);
        }
        else
        {
            return 0;
        }
    }

    private static int GetIncreaseDamagePercent(UnitAttackDefinition attack, ImmutableArray<UnitModifierEffects> effects, GlobalVariables globals)
    {
        if (attack.Type is UnitAttackType.IncreaseDamage)
        {
            int level = GetLevel(attack, effects, MaxIncreaseDamageLevel);

            return level switch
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

    private static int GetReduceDamagePercent(UnitAttackDefinition attack, ImmutableArray<UnitModifierEffects> effects, GlobalVariables globals)
    {
        if (attack.Type is UnitAttackType.ReduceDamage)
        {
            int level = GetLevel(attack, effects, MaxReduceDamageLevel);

            return level switch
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

    private static int GetLevel(UnitAttackDefinition attack, ImmutableArray<UnitModifierEffects> effects, int maxLevel)
    {
        int bonus = effects.Sum(modifierEffects => modifierEffects.AttackLevelBonus);

        if (bonus != 0)
        {
            return Math.Clamp(attack.Level + bonus, MinLevel, maxLevel);
        }
        else
        {
            return attack.Level;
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
