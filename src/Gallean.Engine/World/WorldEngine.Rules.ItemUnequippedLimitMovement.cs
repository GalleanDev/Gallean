namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class ItemUnequippedLimitMovementRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldItemUnequippedEvent ev, WorldState state)
        {
            WorldStack stack = state.Stacks[ev.StackId];
            StackStats stats = Context.UnitStats.GetWorldStackStats(stack);

            if (stack.MovementPoints > stats.MaxMovementPoints)
            {
                return EventRuleResult<WorldEvent>.Append(new WorldStackMovementConsumedEvent(stack.Id, stats.MaxMovementPoints));
            }
            else
            {
                return EventRuleResult<WorldEvent>.Empty;
            }
        }
    }
}
