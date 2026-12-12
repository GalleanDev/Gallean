namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class RoundStartedMarketSabotageRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldRoundStartedEvent ev, WorldState state)
        {
            List<WorldEvent> events = [];

            foreach (WorldSite site in state.Sites.Values)
            {
                if (site is WorldMarketSite marketSite && marketSite.SabotageTurns > 0)
                {
                    if (marketSite.SabotageTurns > 1)
                    {
                        events.Add(new WorldMarketSabotageTurnsDecreasedEvent(marketSite.Id, marketSite.SabotageTurns - 1));
                    }
                    else
                    {
                        events.Add(new WorldMarketSabotageEndedEvent(marketSite.Id));
                    }
                }
            }

            return EventRuleResult<WorldEvent>.Append([.. events]);
        }
    }
}
