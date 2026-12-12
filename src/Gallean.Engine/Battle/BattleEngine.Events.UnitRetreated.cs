namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitRetreatedEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);

        state = state.WithUnit(unit with
        {
            StatusEffects = unit.StatusEffects
                .RemoveAll(effect => effect is BattleRetreatStatusEffect)
                .Add(new BattleRetreatedStatusEffect())
        });

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
