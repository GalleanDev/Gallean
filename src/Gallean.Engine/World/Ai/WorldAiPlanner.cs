using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed partial class WorldAiPlanner(WorldAiContext context)
{
    private readonly WorldAiOrderPlanner orderPlanner = new(context);
    private readonly IReadOnlyList<AbstractStackAction> stackActions = CreateStackActions(context);
    private readonly IReadOnlyList<AbstractEconomyAction> economyActions = CreateEconomyActions(context);

    public WorldAiActionPlan? DecideStackAction(WorldState state, WorldStackId stackId, WorldAiMemory memory)
    {
        WorldStack stack = state.Stacks[stackId];

        WorldStackOrder stackOrder;
        Lazy<WorldAiEstimator.ThreatEstimate> threat;
        if (stack.Order is WorldStackOrder.Normal)
        {
            WorldAiAttackPowerPercent attackPowerPercent = GetAttackPowerPercent(state.Difficulty, context.Engine.Globals);

            stackOrder = memory.GetStackMemory(stack).Order;
            threat = new(() => context.Estimator.EstimateThreat(state, stack, attackPowerPercent.HumanTarget));
        }
        else
        {
            stackOrder = stack.Order;
            threat = new(WorldAiEstimator.ThreatEstimate.None);
        }

        ImmutableHashSet<WorldAiTarget> objectiveTargets;
        if (state.TurnInfo.TurnNumber >= GetObjectiveStartTurn(state.Difficulty))
        {
            objectiveTargets = context.Scenario.GetObjectiveTargets(state, stack.OwnerId);
        }
        else
        {
            objectiveTargets = [];
        }

        AbstractStackAction.ActionContext actionContext = new(
            state,
            stack,
            memory,
            objectiveTargets,
            context.Scenario.GetBlockedTargets(state, stack),
            context.Scenario.IsStackVital(state, stack),
            threat,
            true);

        (AbstractStackAction Action, WorldAiActionPlan Plan)? result = null;

        result ??= PlanStackAction(stackOrder, actionContext with { AvoidBattles = true });
        result ??= PlanStackAction(stackOrder, actionContext with { AvoidBattles = false });

        if (result is not null && CanExecutePlan(state, result.Value.Plan))
        {
            context.Trace.SelectStackAction(stack, result.Value.Action, result.Value.Plan);

            return result.Value.Plan;
        }

        return null;
    }

    public WorldAiMemory DecideStackOrder(WorldState state, WorldStack stack, WorldAiMemory memory)
    {
        if (stack.Order is WorldStackOrder.Normal)
        {
            WorldAiStackMemory stackMemory = memory.GetStackMemory(stack);
            WorldStackOrder stackOrder = orderPlanner.Decide(state, stack, stackMemory.Order);

            return memory.WithStackMemory(stack.Id, stackMemory with { Order = stackOrder });
        }
        else
        {
            return memory;
        }
    }

    public WorldAiActionPlan? DecideEconomyAction(WorldState state, WorldPlayerId playerId, WorldAiMemory memory)
    {
        (AbstractEconomyAction Action, WorldAiActionPlan Plan)? best = null;

        foreach (AbstractEconomyAction action in economyActions)
        {
            WorldAiActionPlan? plan = action.Plan(state, playerId, memory);

            context.Trace.EvaluateEconomyAction(playerId, action, plan);

            if (plan is not null && (best is null || plan.Value.Score > best.Value.Plan.Score))
            {
                best = (action, plan.Value);
            }
        }

        if (best is not null && CanExecutePlan(state, best.Value.Plan))
        {
            context.Trace.SelectEconomyAction(playerId, best.Value.Action, best.Value.Plan);

            return best.Value.Plan;
        }

        return null;
    }

    private (AbstractStackAction Action, WorldAiActionPlan Plan)? PlanStackAction(
        WorldStackOrder order,
        AbstractStackAction.ActionContext actionContext)
    {
        (AbstractStackAction Action, WorldAiActionPlan Plan)? best = null;

        foreach (AbstractStackAction action in stackActions)
        {
            WorldAiActionPlan? plan = order.Accept(action, actionContext);

            context.Trace.EvaluateStackAction(actionContext.Stack, action, plan);

            if (plan is not null && (best is null || plan.Value.Score > best.Value.Plan.Score))
            {
                best = (action, plan.Value);
            }
        }

        return best;
    }

    private bool CanExecutePlan(WorldState state, WorldAiActionPlan plan)
    {
        WorldCommandResult commandResult = plan.Command.Execute(state, context.Engine);

        return !commandResult.Failed;
    }

    private int GetObjectiveStartTurn(WorldDifficulty difficulty)
    {
        return difficulty switch
        {
            WorldDifficulty.Easy => context.Engine.Globals.AiObjectiveTurnEasy,
            WorldDifficulty.Average => context.Engine.Globals.AiObjectiveTurnAverage,
            WorldDifficulty.Hard => context.Engine.Globals.AiObjectiveTurnHard,
            WorldDifficulty.VeryHard => context.Engine.Globals.AiObjectiveTurnVeryHard
        };
    }

    private static WorldAiAttackPowerPercent GetAttackPowerPercent(WorldDifficulty difficulty, GlobalVariables globals)
    {
        return difficulty switch
        {
            WorldDifficulty.Easy => globals.AiAttackPowerPercentEasy,
            WorldDifficulty.Average => globals.AiAttackPowerPercentAverage,
            WorldDifficulty.Hard => globals.AiAttackPowerPercentHard,
            WorldDifficulty.VeryHard => globals.AiAttackPowerPercentVeryHard
        };
    }

    private static IReadOnlyList<AbstractStackAction> CreateStackActions(WorldAiContext context)
    {
        return
        [
            new UseItemAction(context, Priority: 6),
            new ResurrectAction(context, Priority: 5),
            new HealAction(context, Priority: 4),
            new AutoFitAction(context, Priority: 3),
            new AttackAction(context, Priority: 2),
            new ThiefAction(context, Priority: 2),
            new RodAction(context, Priority: 2),
            new EnterCityAction(context, Priority: 2),
            new TakeBagAction(context, Priority: 2),
            new MoveAction(context, Priority: 1),
            new ChangeOrderAction(context, Priority: 0)
        ];
    }

    private static IReadOnlyList<AbstractEconomyAction> CreateEconomyActions(WorldAiContext context)
    {
        return
        [
            new CastSpellAction(context, Priority: 4),
            new ResearchSpellAction(context, Priority: 3),
            new PurchaseLeaderAction(context, Priority: 2),
            new ConstructBuildingAction(context, Priority: 1),
            new PurchaseUnitAction(context, Priority: 0),
            new UpgradeCityAction(context, Priority: -1)
        ];
    }
}
