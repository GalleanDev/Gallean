namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitWardExpiredEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);
        BattleUnit unwardedUnit;

        if (ev.Modifier.Ward is not null)
        {
            unwardedUnit = BattleUnitWardCalculator.RemoveWard(unit, ev.Modifier.Ward);
        }
        else
        {
            unwardedUnit = unit;
        }

        BattleUnit unmodifiedUnit = unwardedUnit with
        {
            Modifiers = unit.Modifiers.Remove(UnitModifier.FromAttack(ev.Modifier.ModifierId)),
            WardModifiers = unit.WardModifiers.Remove(ev.Modifier)
        };

        BattleState unmodifiedState = state.WithUnit(unmodifiedUnit);
        UnitStats stats = Context.UnitStats.GetBattleUnitStats(unmodifiedState, ev.UnitId);

        return unmodifiedState.WithUnit(unmodifiedUnit with
        {
            Hitpoints = Math.Min(unmodifiedUnit.Hitpoints, stats.MaxHitpoints)
        });
    }
}
