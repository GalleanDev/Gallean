namespace Gallean.Engine;

internal sealed class BattleAiEstimator(IEngineContext context)
{
    public int EstimateUnitPower(BattleState state, BattleUnit unit)
    {
        UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);
        UnitAttacks attacks = context.UnitStats.GetBattleUnitAttacks(state, unit.Id);
        UnitAttackStats attackStats = context.UnitStats.GetBattleAttackStats(state, unit.Id, attacks.Attack);

        int power = attackStats.Damage;

        if (definition.AttacksTwice)
        {
            power *= 2;
        }

        if (attacks.Attack.Reach.Area is UnitAttackArea.All)
        {
            power *= 3;
        }

        return power;
    }
}
