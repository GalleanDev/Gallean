namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitAttackEvent ev, BattleState state)
    {
        UnitStats stats = Context.UnitStats.GetBattleUnitStats(state, ev.AttackerId);
        UnitAttackDefinition attack = Context.Definitions.GetAttack(ev.AttackIds[0]);
        IBattleAttackResolver resolver = BattleAttackResolverFactory.Create(attack.Type);

        bool hasSecondAttack = stats.AttacksTwice && state.CurrentUnitTurn.Type switch
        {
            BattleUnitTurnType.Normal => true,
            BattleUnitTurnType.SecondAttack => false,
            BattleUnitTurnType.GrantedAttack => true,
            BattleUnitTurnType.Resumed => true,
            BattleUnitTurnType.Doppelganger => false
        };

        if (hasSecondAttack && resolver.EndsTurn)
        {
            state = state with
            {
                TurnQueue = state.TurnQueue.Insert(0, new BattleUnitTurn(ev.AttackerId, BattleUnitTurnType.SecondAttack))
            };
        }

        return state;
    }
}
