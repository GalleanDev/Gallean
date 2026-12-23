namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldAllianceEndedEvent ev, WorldState state)
    {
        WorldRelation relation = DiplomacyCalculator.GetRelation(state, ev.PlayerId, ev.TargetPlayerId);
        WorldRelation updatedRelation = relation with { Alliance = false, AllianceTurn = 0 };

        state = state with { Relations = state.Relations.SetItem(relation.Id, updatedRelation) };

        state = UnitWorldModifierCalculator.UpdateUnitModifiers(state, Context.Definitions, Context.Scenario, Context.Globals);
        state = UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);

        return state;
    }
}
