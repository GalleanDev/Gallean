using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitWardGrantedEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);
        UnitModifierDefinition modifier = Context.Definitions.GetUnitModifier(ev.Modifier.ModifierId);

        BattleUnit modifiedUnit = unit with
        {
            Modifiers = unit.Modifiers.Add(UnitModifier.FromAttack(ev.Modifier.ModifierId)),
            WardModifiers = unit.WardModifiers.Add(ev.Modifier)
        };
        ImmutableArray<UnitWard> wards = BattleUnitWardCalculator.GetModifierWards(modifiedUnit, modifier, Context.Definitions, Context.Globals);

        state = state.WithUnit(modifiedUnit with { ConsumedWards = modifiedUnit.ConsumedWards.RemoveRange(wards) });

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
