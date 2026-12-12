namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitAttackEvent ev, BattleState state)
    {
        UnitAttacks attacks = Context.UnitStats.GetBattleUnitAttacks(state, ev.AttackerId);
        UnitStats stats = Context.UnitStats.GetBattleUnitStats(state, ev.AttackerId);

        bool hasSecondAttack = stats.AttacksTwice && state.CurrentUnitTurn.Type switch
        {
            BattleUnitTurnType.Normal => true,
            BattleUnitTurnType.SecondAttack => false,
            BattleUnitTurnType.GrantedAttack => true,
            BattleUnitTurnType.Resumed => true,
            BattleUnitTurnType.Doppelganger => false
        };

        if (hasSecondAttack && ev.AttackIds[0] == attacks.Attack.Id)
        {
            state = state with
            {
                TurnQueue = state.TurnQueue.Insert(0, new BattleUnitTurn(ev.AttackerId, BattleUnitTurnType.SecondAttack))
            };
        }

        return state;
    }
}
