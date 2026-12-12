namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitSummonedEvent ev, BattleState state)
    {
        UnitDefinition definition = Context.Definitions.GetUnit(ev.DefinitionId);
        BattleUnit summon = new(
            ev.UnitId,
            null,
            ev.DefinitionId,
            ev.Side,
            ev.Hitpoints,
            0,
            0,
            ev.Level,
            UnitNativeModifierCalculator.GetModifiers(definition, []),
            [],
            ev.SummonerId,
            [],
            Name: null,
            IsTypeLocked: false);

        UnitGrid<BattleUnit> grid = new UnitGrid<BattleUnit>.Builder(state.GetGrid(ev.Side))
            .PlaceOverlay(summon, ev.Position, definition.IsLarge)
            .Build();

        if (ev.Side == BattleSide.Attacker)
        {
            state = state with { AttackerGrid = grid };
        }
        else
        {
            state = state with { DefenderGrid = grid };
        }

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
