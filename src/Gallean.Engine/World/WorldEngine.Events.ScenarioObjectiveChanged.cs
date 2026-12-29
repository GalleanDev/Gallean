namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldScenarioObjectiveChangedEvent ev, WorldState state)
    {
        return state with
        {
            ScenarioState = state.ScenarioState with { ObjectiveTextId = ev.TextId }
        };
    }
}
