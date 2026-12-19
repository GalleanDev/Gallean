namespace Gallean.Engine;

internal abstract class BattleAbstractAttackResolver : IBattleAttackResolver
{
    protected virtual bool DistributesDrainOverflow => false;

    public BattleAttackResult Resolve(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleAttackTarget target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        BattleUnitId? targetUnitId = target.GetUnitId();
        if (targetUnitId is null)
        {
            return BattleAttackResult.Fail(BattleCommandError.AttackRequiresUnitTarget);
        }

        BattleUnitId targetId = targetUnitId.Value;
        BattleUnit targetUnit = state.GetUnit(targetId);

        BattleCommandError? error = CheckTarget(state, context, attackerId, targetUnit, attack, attackStats);
        if (error is not null)
        {
            return BattleAttackResult.Fail(error.Value);
        }

        List<BattleEvent> events = [new BattleUnitAttackedEvent(attackerId, targetId, attack.Id)];
        bool didHit;

        if (!CanMiss(attack.Type.GetInfo(), context.Globals) || HitCalculator.RollHit(attackStats.Accuracy, context.Random))
        {
            UnitWard? ward = GetBlockingWard(context, targetUnit, attack, attackStats);

            if (ward is not null)
            {
                events.Add(new BattleUnitAttackBlockedEvent(attackerId, targetId, attack.Id, ward));

                if (ward.Category == UnitWardCategory.Once)
                {
                    events.Add(new BattleUnitWardConsumedEvent(targetId, ward));
                }

                didHit = false;
            }
            else
            {
                (int damage, bool isCritical) = GetHitDamage(state, context, attackerId, targetId, attack, attackStats);
                int drainedHitpoints = Math.Min(damage, targetUnit.Hitpoints);
                int attackDrainPercent = GetAttackDrainPercent(context.Globals);
                int modifierDrainPercent = attackStats.DrainPercent - attackDrainPercent;
                int drainHeal = (drainedHitpoints * attackDrainPercent / 100) + (drainedHitpoints * modifierDrainPercent / 100);

                UnitAttackStats hitStats = attackStats with { IsInfinite = HitCalculator.RollInfinite(attackStats, context.Random) };

                events.Add(new BattleUnitAttackHitEvent(attackerId, targetId, attack.Id, damage) { IsCritical = isCritical });
                events.AddRange(OnHit(state, context, attackerId, targetId, attack, hitStats));
                events.AddRange(ResolveDrain(state, context, attackerId, drainHeal, DistributesDrainOverflow));

                didHit = true;
            }
        }
        else
        {
            events.Add(new BattleUnitAttackMissedEvent(attackerId, targetId, attack.Id));

            didHit = false;
        }

        return new BattleAttackResult(events, didHit, Error: null);
    }

    internal BattleCommandError? CheckTarget(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnit targetUnit,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        UnitAttackTypeInfo info = attack.Type.GetInfo();

        if (info.TargetsDead && targetUnit.IsAlive)
        {
            return BattleCommandError.TargetNotDead;
        }

        if (!info.TargetsDead && !targetUnit.IsActive())
        {
            return BattleCommandError.TargetDead;
        }

        return ValidateTarget(state, context, attackerId, targetUnit, attack, attackStats);
    }

    internal static UnitWard? GetBlockingWard(IEngineContext context, BattleUnit target, UnitAttackDefinition attack, UnitAttackStats stats)
    {
        return attack.Type.GetInfo().IsWardable
            ? BattleUnitWardCalculator.FindBlockingWard(target, attack, stats, context.Definitions, context.Globals)
            : null;
    }

    internal virtual bool CanMiss(UnitAttackTypeInfo info, GlobalVariables globals)
    {
        return info.CanMiss;
    }

    protected virtual int GetAttackDrainPercent(GlobalVariables globals)
    {
        return 0;
    }

    protected virtual BattleCommandError? ValidateTarget(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnit target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        return null;
    }

    protected virtual (int Damage, bool IsCritical) GetHitDamage(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnitId targetId,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        return (0, false);
    }

    protected abstract IReadOnlyList<BattleEvent> OnHit(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnitId targetId,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats);

    private static IReadOnlyList<BattleEvent> ResolveDrain(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        int heal,
        bool distributesOverflow)
    {
        List<BattleEvent> events = [];

        if (heal > 0)
        {
            BattleUnit attacker = state.GetUnit(attackerId);
            int attackerMaxHitpoints = context.UnitStats.GetBattleUnitStats(state, attackerId).MaxHitpoints;
            int attackerHitpointsAfter = Math.Min(attacker.Hitpoints + heal, attackerMaxHitpoints);

            if (attackerHitpointsAfter > attacker.Hitpoints)
            {
                events.Add(new BattleUnitHealedEvent(attackerId, attackerHitpointsAfter));
            }

            if (distributesOverflow)
            {
                int overflow = heal - (attackerHitpointsAfter - attacker.Hitpoints);
                events.AddRange(DistributeDrainOverflow(state, context, attacker, overflow));
            }
        }

        return events;
    }

    private static IReadOnlyList<BattleEvent> DistributeDrainOverflow(
        BattleState state,
        IEngineContext context,
        BattleUnit attacker,
        int overflow)
    {
        if (overflow <= 0)
        {
            return [];
        }

        UnitGrid<BattleUnit> unitGrid = state.GetGrid(attacker.Side);
        List<BattleUnit> targetUnits = [];
        List<int> capacities = [];

        foreach ((BattleUnit unit, _) in unitGrid.GetUnits())
        {
            if (unit.Id != attacker.Id && unit.IsActive())
            {
                int maxHitpoints = context.UnitStats.GetBattleUnitStats(state, unit.Id).MaxHitpoints;
                if (unit.Hitpoints < maxHitpoints)
                {
                    targetUnits.Add(unit);
                    capacities.Add(maxHitpoints - unit.Hitpoints);
                }
            }
        }

        List<BattleEvent> events = [];
        IReadOnlyList<int> healed = DrainOverflowCalculator.Distribute(overflow, capacities);

        for (int i = 0; i < targetUnits.Count; i++)
        {
            if (healed[i] > 0)
            {
                BattleUnit unit = targetUnits[i];
                events.Add(new BattleUnitHealedEvent(unit.Id, unit.Hitpoints + healed[i]));
            }
        }

        return events;
    }
}
