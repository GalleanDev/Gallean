namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitAttackEvent ev, BattleState state)
    {
        UnitAttackDefinition attack = Context.Definitions.GetAttack(ev.AttackIds[0]);
        IBattleAttackResolver resolver = BattleAttackResolverFactory.Create(attack.Type);

        if (resolver.EndsTurn)
        {
            return SpendAttack(state, ev.AttackerId);
        }
        else
        {
            return state;
        }
    }

    private BattleState SpendAttack(BattleState state, BattleUnitId unitId)
    {
        UnitStats stats = Context.UnitStats.GetBattleUnitStats(state, unitId);

        bool hasSecondAttack = stats.AttacksTwice && state.CurrentUnitTurn.Type switch
        {
            BattleUnitTurnType.Normal => true,
            BattleUnitTurnType.SecondAttack => false,
            BattleUnitTurnType.GrantedAttack => true,
            BattleUnitTurnType.Resumed => true,
            BattleUnitTurnType.Doppelganger => false
        };

        if (hasSecondAttack)
        {
            return state with
            {
                TurnQueue = state.TurnQueue.Insert(0, new BattleUnitTurn(unitId, BattleUnitTurnType.SecondAttack))
            };
        }
        else
        {
            return state;
        }
    }
}
