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

        summon = summon with
        {
            Wards = BattleUnitWardCalculator.GetInitialWards(summon, Context.Definitions)
        };

        UnitGrid<BattleUnit> grid = new UnitGrid<BattleUnit>.Builder(state.GetGrid(ev.Side))
            .PlaceOverlay(summon, ev.Position, definition.IsLarge)
            .Build();

        if (ev.Side == BattleSide.Attacker)
        {
            return state with { AttackerGrid = grid };
        }
        else
        {
            return state with { DefenderGrid = grid };
        }
    }
}
