namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class LeaderUpgradeGrantedRemovedStackRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldLeaderUpgradeGrantedEvent ev, WorldState state)
        {
            if (state.Stacks.ContainsKey(ev.StackId))
            {
                return EventRuleResult<WorldEvent>.Empty;
            }
            else
            {
                return EventRuleResult<WorldEvent>.Consume();
            }
        }
    }
}
