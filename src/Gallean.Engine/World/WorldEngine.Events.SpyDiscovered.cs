namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldSpyDiscoveredEvent ev, WorldState state)
    {
        return state;
    }
}
