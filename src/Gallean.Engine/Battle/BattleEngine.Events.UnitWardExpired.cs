using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitWardExpiredEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);
        ImmutableArray<UnitWard> wards;

        if (ev.Modifier.Ward is not null)
        {
            wards = unit.Wards.Remove(ev.Modifier.Ward);
        }
        else
        {
            wards = unit.Wards;
        }

        BattleUnit unmodifiedUnit = unit with
        {
            Modifiers = unit.Modifiers.Remove(UnitModifier.FromAttack(ev.Modifier.ModifierId)),
            Wards = wards,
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
