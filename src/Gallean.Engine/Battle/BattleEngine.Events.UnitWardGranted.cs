using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitWardGrantedEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);
        ImmutableArray<UnitWard> wards;

        if (ev.Modifier.Ward is not null)
        {
            wards = unit.Wards.Add(ev.Modifier.Ward);
        }
        else
        {
            wards = unit.Wards;
        }

        return state.WithUnit(unit with
        {
            Modifiers = unit.Modifiers.Add(UnitModifier.FromAttack(ev.Modifier.ModifierId)),
            Wards = wards,
            WardModifiers = unit.WardModifiers.Add(ev.Modifier)
        });
    }
}
