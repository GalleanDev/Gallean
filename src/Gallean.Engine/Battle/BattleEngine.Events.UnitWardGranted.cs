namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitWardGrantedEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);
        UnitModifierDefinition modifier = Context.Definitions.GetUnitModifier(ev.Modifier.ModifierId);

        return state.WithUnit(unit with
        {
            Modifiers = unit.Modifiers.Add(UnitModifier.FromAttack(ev.Modifier.ModifierId)),
            ConsumedWards = unit.ConsumedWards.RemoveRange(modifier.Effects.Wards),
            WardModifiers = unit.WardModifiers.Add(ev.Modifier)
        });
    }
}
