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
        if (target.IsRetreating())
        {
            return BattleCommandError.TargetIncorrect;
        }

        IReadOnlyList<BattleUnitWardModifier> modifiers =
            BattleUnitWardCalculator.GetGrantableModifiers(target, attackerId, attack, context.Definitions, context.Globals);

        if (modifiers.Count > 0)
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

        foreach (BattleUnitWardModifier modifier in BattleUnitWardCalculator.GetGrantableModifiers(target, attackerId, attack, context.Definitions, context.Globals))
        {
            events.Add(new BattleUnitWardGrantedEvent(targetId, modifier));
        }

        return events;
    }
}
