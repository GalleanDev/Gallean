namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldFortificationBattleEndedEvent ev, WorldState state)
    {
        return state;
    }
}
