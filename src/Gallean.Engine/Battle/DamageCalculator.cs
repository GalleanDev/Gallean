using Gallean.Common;

namespace Gallean.Engine;

internal static class DamageCalculator
{
    public static (int Damage, int CriticalDamage) GetAttackDamage(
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

        int damage = ApplyDamageShare(
            ApplyArmor(rawDamage, targetStats.Armor, context.Globals.MaxArmor, context.Globals.MinAttackDamage),
            attackStats.DamageShare);

        int criticalDamage = ApplyDamageShare(
            RollCriticalDamage(rawDamage, attackStats, context),
            attackStats.DamageShare);

        return (damage + criticalDamage, criticalDamage);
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

    private static int RollCriticalDamage(int rawDamage, UnitAttackStats attackStats, IEngineContext context)
    {
        if (attackStats.CriticalHitDamagePercent > 0 && HitCalculator.RollHit(attackStats.CriticalHitAccuracy, context.Random))
        {
            return GetCriticalDamage(rawDamage, attackStats, context.Globals);
        }
        else
        {
            return 0;
        }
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
