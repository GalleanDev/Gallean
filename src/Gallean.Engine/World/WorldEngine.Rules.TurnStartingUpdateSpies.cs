namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class TurnStartingUpdateSpiesRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldTurnStartingEvent ev, WorldState state)
        {
            WorldPlan plan = WorldPlan.For(state);

            List<WorldEvent> events = [];

            foreach (WorldPlayerId targetPlayerId in state.Players[ev.PlayerId].SpiedPlayers)
            {
                if (DiplomacyCalculator.IsHostile(state, ev.PlayerId, targetPlayerId) &&
                    !plan.IsPlayerDefeated(targetPlayerId) &&
                    SpyCalculator.RollSpyDiscover(Context.Random, Context.Globals))
                {
                    events.Add(new WorldSpyDiscoveredEvent(ev.PlayerId, targetPlayerId));
                    events.Add(new WorldSpyRemovedEvent(ev.PlayerId, targetPlayerId));
                }
            }

            foreach (WorldPlayerId targetPlayerId in state.Players.Keys)
            {
                if (!DiplomacyCalculator.IsHostile(state, ev.PlayerId, targetPlayerId) &&
                    !SpyCalculator.SpiesOnPlayer(state, ev.PlayerId, targetPlayerId))
                {
                    events.Add(new WorldSpyAddedEvent(ev.PlayerId, targetPlayerId));
                }
            }

            return EventRuleResult<WorldEvent>.Append([.. events]);
        }
    }
}
