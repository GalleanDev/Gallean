using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public sealed record WorldStartGameCommand : IWorldCommand<Empty>
{
    public WorldCommandResult Execute(WorldState state, IEngineContext context)
    {
        List<WorldEvent> events = [];

        foreach (WorldPlayer player in state.Players.Values)
        {
            ImmutableBitmap fog = FogOfWarCalculator.UpdatePlayer(state, player.Id, context);
            ImmutableArray<WorldPosition> revealed = FogOfWarCalculator.Diff(player.FogOfWar, fog);

            if (!revealed.IsEmpty)
            {
                events.Add(new WorldFogRevealedEvent(player.Id, revealed));
            }
        }

        WorldPlayerId firstPlayerId = state.GetFirstPlayerId();

        events.Add(new WorldTurnStartingEvent(firstPlayerId));

        return WorldCommandResult.Success(Empty.Value, events);
    }
}
