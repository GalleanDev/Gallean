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
            ImmutableBitmap fog = player.FogOfWar;

            foreach (WorldStack stack in state.Stacks.Values)
            {
                if (stack.OwnerId == player.Id)
                {
                    fog = FogOfWarCalculator.UpdateStack(fog, stack, context);
                }
            }

            foreach (WorldFortification fortification in state.Fortifications.Values)
            {
                if (FortificationCalculator.GetOwner(fortification) == player.Id)
                {
                    fog = FogOfWarCalculator.UpdateFortification(fog, fortification, context);
                }
            }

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
