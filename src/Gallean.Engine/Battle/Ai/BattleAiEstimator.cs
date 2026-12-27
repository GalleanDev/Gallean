using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed class BattleAiEstimator(IEngineContext context)
{
    public int EstimateUnitPower(BattleState state, BattleUnit unit)
    {
        UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);
        UnitAttacks attacks = context.UnitStats.GetBattleUnitAttacks(state, unit.Id);
        UnitAttackStats attackStats = context.UnitStats.GetBattleAttackStats(state, unit.Id, attacks.Attack);

        return GetPower(definition, attacks, attackStats);
    }

    public int EstimateAttackPower(BattleState state, BattleUnit unit)
    {
        UnitAttacks attacks = context.UnitStats.GetBattleUnitAttacks(state, unit.Id);
        UnitAttackStats attackStats = context.UnitStats.GetBattleAttackStats(state, unit.Id, attacks.Attack);

        return GetAttackPower(attacks, attackStats);
    }

    public int EstimateDoppelgangerPower(BattleState state, BattleUnit unit, BattleUnit target)
    {
        UnitDefinition definition = context.Definitions.GetUnit(target.DefinitionId);
        int level = BattleTransformationCalculator.GetDoppelgangerLevel(state, context, unit.Id, target.Id);
        ImmutableArray<UnitModifier> modifiers = UnitNativeModifierCalculator.GetModifiers(definition, unit.Modifiers);
        LeaderAbility abilities = UnitStatsCalculator.GetLeaderAbilities(definition, level, modifiers, context.Definitions);
        UnitAttacks attacks = UnitStatsCalculator.GetAttacks(definition, level, unit.Hitpoints, modifiers, context.Definitions, context.Globals);
        UnitAttackStats attackStats = UnitAttackStatsCalculator.CalculateForUnit(
            definition,
            attacks.Attack,
            level,
            unit.Hitpoints,
            modifiers,
            abilities,
            context.Definitions,
            context.Globals);

        int power = GetPower(definition, attacks, attackStats);

        if (IsAnyEnemyReachable(state, unit, attackStats.Reach))
        {
            return power;
        }
        else
        {
            return power / 2;
        }
    }

    private bool IsAnyEnemyReachable(BattleState state, BattleUnit unit, UnitAttackReach reach)
    {
        UnitGrid<BattleUnit> enemies = state.GetGrid(unit.Side.GetOpposite());

        foreach ((BattleUnit enemy, _) in enemies.GetUnits())
        {
            if (enemy.IsActive() && ReachCalculator.IsTargetReachable(state, context, unit, enemy, reach))
            {
                return true;
            }
        }

        return false;
    }

    private static int GetPower(UnitDefinition definition, UnitAttacks attacks, UnitAttackStats attackStats)
    {
        int power = GetAttackPower(attacks, attackStats);

        if (definition.AttacksTwice)
        {
            power *= 2;
        }

        return power;
    }

    private static int GetAttackPower(UnitAttacks attacks, UnitAttackStats attackStats)
    {
        int power = attackStats.Damage;

        if (attacks.Attack.Reach.Area is UnitAttackArea.All)
        {
            power *= 3;
        }

        return power;
    }
}
