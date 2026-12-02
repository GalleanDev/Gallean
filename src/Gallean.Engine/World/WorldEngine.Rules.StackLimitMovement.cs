namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class StackLimitMovementRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldItemUnequippedEvent ev, WorldState state)
        {
            return Limit(state, ev.StackId);
        }

        public override EventRuleResult<WorldEvent> Visit(WorldUnitModifierAppliedEvent ev, WorldState state)
        {
            return ev.Group switch
            {
                WorldUnitGroup.Stack data => Limit(state, data.StackId),
                WorldUnitGroup.Fortification => EventRuleResult<WorldEvent>.Empty
            };
        }

        private EventRuleResult<WorldEvent> Limit(WorldState state, WorldStackId stackId)
        {
            WorldStack stack = state.Stacks[stackId];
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
