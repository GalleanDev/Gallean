namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldAllianceStartedEvent ev, WorldState state)
    {
        WorldRelation relation = DiplomacyCalculator.GetRelation(state, ev.PlayerId, ev.TargetPlayerId);
        WorldRelation updatedRelation = relation with
        {
            Alliance = true,
            AllianceTurn = state.TurnInfo.TurnNumber,
            PermanentAlliance = ev.Permanent
        };

        state = state with { Relations = state.Relations.SetItem(relation.Id, updatedRelation) };

        state = UnitWorldModifierCalculator.UpdateUnitModifiers(state, Context.Definitions, Context.Scenario, Context.Globals);
        state = UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);

        return state;
    }
}
