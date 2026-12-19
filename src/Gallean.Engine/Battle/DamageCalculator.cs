using Gallean.Common;

namespace Gallean.Engine;

internal static class DamageCalculator
{
    public static (int Damage, bool IsCritical) GetAttackDamage(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnitId targetId,
        UnitAttackStats attackStats)
    {
        UnitStats targetStats = context.UnitStats.GetBattleUnitStats(state, targetId);
        BattleUnit attacker = state.GetUnit(attackerId);
        BattleSideModifiers attackerModifiers = state.Modifiers.GetModifiers(attacker.Side);
        int damageVariance = context.Globals.BattleDamageVariance + attackerModifiers.RandomDamageBonus;
        int rawDamage = Math.Min(RollDamage(attackStats.Damage, damageVariance, context.Random), attackStats.MaxDamage);
        bool isCritical = attackStats.CriticalHitDamagePercent > 0 && HitCalculator.RollHit(attackStats.CriticalHitAccuracy, context.Random);

        return (GetDamage(rawDamage, isCritical, targetStats.Armor, attackStats, context.Globals), isCritical);
    }

    public static (int Minimum, int Maximum) GetDamageRange(
        UnitAttackStats attackStats,
        int armor,
        BattleSideModifiers modifiers,
        GlobalVariables globals)
    {
        // Next(0, variance) excludes its upper bound. Critical damage bypasses
        // armor and is rounded separately when the attack shares damage.
        int variance = globals.BattleDamageVariance + modifiers.RandomDamageBonus;
        int minimum = Math.Min(attackStats.Damage, attackStats.MaxDamage);
        int maximum = Math.Min(attackStats.Damage + Math.Max(0, variance - 1), attackStats.MaxDamage);
        decimal criticalChance = attackStats.CriticalHitDamagePercent > 0 ? HitCalculator.GetHitPercent(attackStats.CriticalHitAccuracy) : 0;

        return (
            GetDamage(minimum, criticalChance == 100, armor, attackStats, globals),
            GetDamage(maximum, criticalChance > 0, armor, attackStats, globals));
    }

    private static int GetDamage(int rawDamage, bool critical, int armor, UnitAttackStats attackStats, GlobalVariables globals)
    {
        int damage = ApplyArmor(rawDamage, armor, globals.MaxArmor, globals.MinAttackDamage);
        int criticalDamage = critical ? GetCriticalDamage(rawDamage, attackStats, globals) : 0;

        return ApplyDamageShare(damage, attackStats.DamageShare) + ApplyDamageShare(criticalDamage, attackStats.DamageShare);
    }

    private static int RollDamage(int baseDamage, int damageBonus, IRandomProvider random)
    {
        if (damageBonus > 0)
        {
            return baseDamage + random.Next(0, damageBonus);
        }
        else
        {
            return baseDamage;
        }
    }

    private static int ApplyArmor(int rawDamage, int armor, int maxArmor, int minDamage)
    {
        int clampedArmor = Math.Clamp(armor, 0, maxArmor);
        int damage = rawDamage - (rawDamage * clampedArmor / 100);

        return Math.Max(minDamage, damage);
    }

    private static int GetCriticalDamage(int rawDamage, UnitAttackStats attackStats, GlobalVariables globals)
    {
        if (globals.CriticalHitIgnoresDamageModifiers)
        {
            return attackStats.CriticalHitDamage;
        }
        else
        {
            return rawDamage * attackStats.CriticalHitDamagePercent / 100;
        }
    }

    private static int ApplyDamageShare(int damage, double share)
    {
        if (damage > 0)
        {
            double sharedDamage = Math.Round(share * damage, MidpointRounding.AwayFromZero);

            return Math.Max(1, (int)sharedDamage);
        }
        else
        {
            return 0;
        }
    }
}
