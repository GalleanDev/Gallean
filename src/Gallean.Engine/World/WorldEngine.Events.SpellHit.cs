namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldSpellHitEvent ev, WorldState state)
    {
        return state;
    }
}
