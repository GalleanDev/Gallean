namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitDiedEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);

        state = state.WithUnit(unit with
            {
                StatusEffects = unit.StatusEffects.RemoveAll(effect => !IsRetained(effect))
            }) with
            {
                TurnQueue = state.TurnQueue.RemoveAll(turn => turn.UnitId == ev.UnitId),
                WaitingQueue = state.WaitingQueue.RemoveAll(turn => turn.UnitId == ev.UnitId)
            };

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);

        static bool IsRetained(BattleAbstractStatusEffect effect)
        {
            return effect switch
            {
                BattleDefendStatusEffect => false,
                BattleParalyzeStatusEffect => false,
                BattlePetrifyStatusEffect => false,
                BattlePoisonStatusEffect => false,
                BattleFrostbiteStatusEffect => false,
                BattleBlisterStatusEffect => false,
                BattleRetreatStatusEffect => false,
                BattleRetreatedStatusEffect => true,
                BattleFortificationStatusEffect => true,
                BattleIncreaseDamageStatusEffect => false,
                BattleReduceDamageStatusEffect => false,
                BattleReduceInitiativeStatusEffect => false,
                BattleShatterArmorStatusEffect => true,
                BattleCureStatusEffect => true,
                BattleTransformStatusEffect => true
            };
        }
    }
}
