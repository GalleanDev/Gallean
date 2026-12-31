namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class PlayerDefeatedAddSpiesRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldPlayerDefeatedEvent ev, WorldState state)
        {
            List<WorldEvent> events = [];
            WorldPlan plan = WorldPlan.For(state);

            foreach (WorldPlayer player in state.Players.Values)
            {
                if (WorldHelpers.IsRacePlayable(player.Race) &&
                    !plan.IsPlayerDefeated(player.Id) &&
                    !SpyCalculator.SpiesOnPlayer(state, player.Id, ev.PlayerId))
                {
                    events.Add(new WorldSpyAddedEvent(player.Id, ev.PlayerId));
                }
            }

            return EventRuleResult<WorldEvent>.Append([.. events]);
        }
    }
}
