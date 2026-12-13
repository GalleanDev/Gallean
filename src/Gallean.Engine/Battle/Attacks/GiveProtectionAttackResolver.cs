using Gallean.Common;

namespace Gallean.Engine;

internal sealed class GiveProtectionAttackResolver : BattleAbstractAttackResolver, IStaticInstance<GiveProtectionAttackResolver>
{
    protected override BattleCommandError? ValidateTarget(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnit target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        IReadOnlyList<BattleUnitWardModifier> modifiers = GetGrantableModifiers(context, attackerId, target, attackStats);
        int hitpointsAfter = GetHitpointsAfter(state, context, target, attackStats);

        if (modifiers.Count > 0 || hitpointsAfter > target.Hitpoints)
        {
            return null;
        }
        else
        {
            return BattleCommandError.TargetIncorrect;
        }
    }

    protected override IReadOnlyList<BattleEvent> OnHit(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnitId targetId,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        BattleUnit target = state.GetUnit(targetId);
        List<BattleEvent> events = [];
        int hitpointsAfter = GetHitpointsAfter(state, context, target, attackStats);

        if (hitpointsAfter > target.Hitpoints)
        {
            events.Add(new BattleUnitHealedEvent(targetId, hitpointsAfter));
        }

        foreach (BattleUnitWardModifier modifier in GetGrantableModifiers(context, attackerId, target, attackStats))
        {
            events.Add(new BattleUnitWardGrantedEvent(targetId, modifier));
        }

        return events;
    }

    private static IReadOnlyList<BattleUnitWardModifier> GetGrantableModifiers(
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnit target,
        UnitAttackStats attackStats)
    {
        if (!target.IsRetreating())
        {
            return BattleUnitWardCalculator.GetGrantableModifiers(target, attackerId, attackStats, context.Definitions, context.Globals);
        }
        else
        {
            return [];
        }
    }

    private static int GetHitpointsAfter(BattleState state, IEngineContext context, BattleUnit target, UnitAttackStats attackStats)
    {
        int maxHitpoints = context.UnitStats.GetBattleUnitStats(state, target.Id).MaxHitpoints;

        return Math.Min(target.Hitpoints + attackStats.Heal, maxHitpoints);
    }
}
