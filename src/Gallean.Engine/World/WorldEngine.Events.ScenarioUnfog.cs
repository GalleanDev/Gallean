namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldScenarioUnfogEvent ev, WorldState state)
    {
        return state;
    }
}
