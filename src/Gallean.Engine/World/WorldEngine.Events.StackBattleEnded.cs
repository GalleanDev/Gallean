namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldStackBattleEndedEvent ev, WorldState state)
    {
        return state;
    }
}
