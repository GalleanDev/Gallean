namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class BattleEndedCaptureFortificationRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldFortificationBattleEndedEvent ev, WorldState state)
        {
            if (ev.WinningSide != BattleSide.Attacker)
            {
                return EventRuleResult<WorldEvent>.Empty;
            }
            
            if (!state.Stacks.TryGetValue(ev.AttackerStackId, out WorldStack? attackerStack))
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            if (!FortificationCalculator.CanCapture(attackerStack, Context.Definitions))
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            WorldFortification fortification = state.Fortifications[ev.DefenderFortificationId];
            WorldPlayerId? owner = FortificationCalculator.GetOwner(fortification);

            if (owner is not null)
            {
                WorldEvent captureEvent = fortification switch
                {
                    WorldCapital => new WorldFortificationCapturingEvent(fortification.Id, owner.Value, attackerStack.OwnerId, attackerStack.Id),
                    WorldCity or WorldRuin => new WorldStackMovingEvent(
                        attackerStack.Id,
                        attackerStack.Position,
                        fortification.Entrance,
                        StackStepCalculator.GetDirection(attackerStack.Position, fortification.Entrance),
                        attackerStack.MovementPoints,
                        [],
                        null)
                };

                return EventRuleResult<WorldEvent>.Append(captureEvent);
            }
            else
            {
                return EventRuleResult<WorldEvent>.Empty;
            }
        }

        public override EventRuleResult<WorldEvent> Visit(WorldStackBattleEndedEvent ev, WorldState state)
        {
            WorldPlan plan = WorldPlan.For(state);

            if (ev.WinningSide != BattleSide.Attacker)
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            if (state.Stacks.ContainsKey(ev.DefenderStackId))
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            if (!state.Stacks.TryGetValue(ev.AttackerStackId, out WorldStack? attackerStack))
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            if (FortificationCalculator.CanCapture(attackerStack, Context.Definitions))
            {
                WorldFortification? fortification = plan.GetFortificationAt(ev.Position);

                if (fortification is not null &&
                    FortificationCalculator.CanEnter(fortification) &&
                    !fortification.Garrison.HasAliveUnits())
                {
                    return EventRuleResult<WorldEvent>.Append(
                        new WorldStackMovingEvent(
                            attackerStack.Id,
                            attackerStack.Position,
                            fortification.Entrance,
                            StackStepCalculator.GetDirection(attackerStack.Position, fortification.Entrance),
                            attackerStack.MovementPoints,
                            [],
                            null));
                }
            }

            return EventRuleResult<WorldEvent>.Empty;
        }
    }
}
