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
            return Limit(state, ev.Group);
        }

        public override EventRuleResult<WorldEvent> Visit(WorldUnitHealedEvent ev, WorldState state)
        {
            return Limit(state, ev.Group);
        }

        public override EventRuleResult<WorldEvent> Visit(WorldUnitResurrectedEvent ev, WorldState state)
        {
            return Limit(state, ev.Group);
        }

        public override EventRuleResult<WorldEvent> Visit(WorldUnitUpgradedEvent ev, WorldState state)
        {
            return Limit(state, ev.Group);
        }

        public override EventRuleResult<WorldEvent> Visit(WorldStackBattleEndedEvent ev, WorldState state)
        {
            EventRuleResult<WorldEvent> attacker = LimitSurvivor(state, ev.AttackerStackId);
            EventRuleResult<WorldEvent> defender = LimitSurvivor(state, ev.DefenderStackId);

            return EventRuleResult<WorldEvent>.Append([.. attacker.Events, .. defender.Events]);
        }

        public override EventRuleResult<WorldEvent> Visit(WorldFortificationBattleEndedEvent ev, WorldState state)
        {
            return LimitSurvivor(state, ev.AttackerStackId);
        }

        private EventRuleResult<WorldEvent> Limit(WorldState state, WorldUnitGroup group)
        {
            return group switch
            {
                WorldUnitGroup.Stack data => Limit(state, data.StackId),
                WorldUnitGroup.Fortification => EventRuleResult<WorldEvent>.Empty
            };
        }

        private EventRuleResult<WorldEvent> LimitSurvivor(WorldState state, WorldStackId stackId)
        {
            if (state.Stacks.ContainsKey(stackId))
            {
                return Limit(state, stackId);
            }
            else
            {
                return EventRuleResult<WorldEvent>.Empty;
            }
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
