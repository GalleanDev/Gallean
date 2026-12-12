using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitWardExpiredEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);
        ImmutableArray<UnitWard> wards;
        ImmutableArray<UnitWard> consumedWards;

        if (ev.Modifier.Ward is null)
        {
            wards = unit.Wards;
            consumedWards = unit.ConsumedWards;
        }
        else if (unit.Wards.Contains(ev.Modifier.Ward))
        {
            wards = unit.Wards.Remove(ev.Modifier.Ward);
            consumedWards = unit.ConsumedWards;
        }
        else
        {
            wards = unit.Wards;
            consumedWards = unit.ConsumedWards.Remove(ev.Modifier.Ward);
        }

        BattleUnit unmodifiedUnit = unit with
        {
            Modifiers = unit.Modifiers.Remove(UnitModifier.FromAttack(ev.Modifier.ModifierId)),
            Wards = wards,
            ConsumedWards = consumedWards,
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
