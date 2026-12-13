using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class StackMovedStepRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldStackMovedEvent ev, WorldState state)
        {
            if (!state.Stacks.TryGetValue(ev.StackId, out WorldStack? stack))
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            ScenarioEventTrigger trigger = new ScenarioEventStackMovedTrigger(ev.StackId);

            ImmutableArray<WorldEvent> cascadeEvents = ScenarioEventCalculator.CascadeEvents(
                Context.Scenario,
                Context.Definitions,
                Context.Random,
                Context.Globals,
                state,
                trigger,
                []);

            if (!cascadeEvents.IsEmpty)
            {
                return EventRuleResult<WorldEvent>.Append([.. cascadeEvents]);
            }

            WorldPlan plan = WorldPlan.For(state);

            if (ev.RemainingPath.IsEmpty)
            {
                if (ev.EncounterPosition is not null)
                {
                    return TryResolveEncounter(state, stack, plan, ev.EncounterPosition.Value) ?? EventRuleResult<WorldEvent>.Empty;
                }
                else
                {
                    return EventRuleResult<WorldEvent>.Empty;
                }
            }

            WorldPosition nextPosition = ev.RemainingPath[0];

            WorldStack? traverseStack = plan.GetStackAt(nextPosition);
            if (traverseStack is not null && !StackCalculator.IsHostile(stack, traverseStack, state))
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            EventRuleResult<WorldEvent>? encounter = TryResolveEncounter(state, stack, plan, nextPosition);
            if (encounter is not null)
            {
                return encounter.Value;
            }

            WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, Context.Definitions);
            WorldStackMovingEvent nextStep = WorldCommandHelpers.CreateMoveStepEvent(stack, plan, profile, ev.RemainingPath, ev.EncounterPosition, Context.Globals);

            return EventRuleResult<WorldEvent>.Append(nextStep);
        }

        private EventRuleResult<WorldEvent>? TryResolveEncounter(WorldState state, WorldStack stack, WorldPlan plan, WorldPosition position)
        {
            WorldBag? bag = plan.GetBagAt(position);

            if (bag is not null)
            {
                return EventRuleResult<WorldEvent>.Append(new WorldBagPickedUpEvent(stack.Id, bag.Id, bag.Inventory));
            }

            WorldStack? enemyStack = plan.GetStackAt(position);

            if (enemyStack is not null && StackCalculator.IsHostile(stack, enemyStack, state))
            {
                (_, _, UnitDefinition leaderDefinition) = enemyStack.GetLeader(Context.Definitions);

                List<WorldEvent> events;
                if (leaderDefinition.Category == UnitCategory.Illusion)
                {
                    events = WorldCommandHelpers.CreateDestroyIllusionEvents(stack, enemyStack, Context);
                }
                else
                {
                    events = WorldCommandHelpers.CreateBattleStartEvents(state, stack, enemyStack, null, Context);
                }

                return new EventRuleResult<WorldEvent>(false, events);
            }

            WorldFortification? enemyFortification = plan.GetFortificationAt(position);

            if (enemyFortification is not null && FortificationCalculator.IsHostile(enemyFortification, stack, state))
            {
                List<WorldEvent> battleEvents = WorldCommandHelpers.CreateBattleStartEvents(
                    state, stack, null, enemyFortification, Context);

                return new EventRuleResult<WorldEvent>(false, battleEvents);
            }

            WorldSite? site = plan.GetSiteAt(position);

            if (site is not null)
            {
                return EventRuleResult<WorldEvent>.Append([.. WorldCommandHelpers.CreateSiteVisitEvents(stack, site, Context)]);
            }

            return null;
        }
    }
}
