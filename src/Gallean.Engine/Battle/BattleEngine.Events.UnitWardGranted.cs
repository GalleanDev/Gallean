namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitWardGrantedEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);
        BattleUnit wardedUnit;

        if (ev.Modifier.Ward is not null)
        {
            wardedUnit = BattleUnitWardCalculator.AddWard(unit, ev.Modifier.Ward);
        }
        else
        {
            wardedUnit = unit;
        }

        return state.WithUnit(wardedUnit with
        {
            Modifiers = unit.Modifiers.Add(UnitModifier.FromAttack(ev.Modifier.ModifierId)),
            WardModifiers = unit.WardModifiers.Add(ev.Modifier)
        });
    }
}
