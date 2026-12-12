namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitModifierAppliedEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);
        UnitModifierDefinition modifier = Context.Definitions.GetUnitModifier(ev.Modifier.DefinitionId);

        state = state.WithUnit(unit with
        {
            Modifiers = unit.Modifiers.Add(ev.Modifier),
            ConsumedWards = unit.ConsumedWards.RemoveRange(modifier.Effects.Wards)
        });

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
