namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitWardExpiredEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);

        BattleUnit unmodifiedUnit = unit with
        {
            Modifiers = unit.Modifiers.Remove(UnitModifier.FromAttack(ev.Modifier.ModifierId)),
            WardModifiers = unit.WardModifiers.Remove(ev.Modifier)
        };

        BattleState unmodifiedState = state.WithUnit(unmodifiedUnit);
        UnitStats stats = Context.UnitStats.GetBattleUnitStats(unmodifiedState, ev.UnitId);

        state = unmodifiedState.WithUnit(unmodifiedUnit with
        {
            Hitpoints = Math.Min(unmodifiedUnit.Hitpoints, stats.MaxHitpoints)
        });

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
