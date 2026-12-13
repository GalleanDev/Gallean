namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleEndedEvent ev, BattleState state)
    {
        foreach (BattleUnitId unitId in state.GetAllUnitIds())
        {
            BattleUnit unit = state.GetUnit(unitId);

            BattleUnit settledUnit = unit with
            {
                Modifiers = unit.Modifiers.RemoveAll(modifier => modifier.Source is UnitModifierSource.Attack or UnitModifierSource.Chance or UnitModifierSource.Pick),
                StatusEffects = unit.StatusEffects.RemoveAll(effect => !IsRetained(effect))
            };

            BattleState settledState = state.WithUnit(settledUnit);
            UnitStats stats = Context.UnitStats.GetBattleUnitStats(settledState, unitId);

            state = settledState.WithUnit(settledUnit with
            {
                Hitpoints = Math.Min(settledUnit.Hitpoints, stats.MaxHitpoints)
            });
        }

        state = state with { Outcome = new BattleOutcome(ev.WinningSide) };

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
                BattleShatterArmorStatusEffect => false,
                BattleCureStatusEffect => false,
                BattleTransformStatusEffect => true
            };
        }
    }
}
