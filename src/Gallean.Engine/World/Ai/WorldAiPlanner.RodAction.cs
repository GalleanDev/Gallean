using Gallean.Common;

namespace Gallean.Engine;

internal sealed partial class WorldAiPlanner
{
    private sealed partial record RodAction(WorldAiContext Context, int Priority) : AbstractStackAction(Context, Priority)
    {
        private readonly record struct Target(WorldPosition Position, int Range, int Interest, IWorldCommand<Empty> Command);

        private readonly record struct Candidate(Target Target, WorldPosition Position, int Cost, int Score);

        private const int MoveTurnLimit = 10;

        public override WorldAiActionPlan? Visit(WorldStackOrder.Normal order, ActionContext context)
        {
            return PlanRod(context);
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Stand order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Guard order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.AttackStack order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.DefendStack order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.SecureCity order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Roam order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Explore order, ActionContext context)
        {
            return PlanRod(context);
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.MoveToLocation order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.DefendLocation order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Berserk order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Assist order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Steal order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.DefendCity order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Heal order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Reinforce order, ActionContext context)
        {
            return null;
        }

        private WorldAiActionPlan? PlanRod(ActionContext context)
        {
            WorldState state = context.State;
            WorldStack stack = context.Stack;
            (WorldUnit leader, _, _) = stack.GetLeader(Context.Engine.Definitions);
            LeaderAbility leaderAbilities = Context.Engine.UnitStats.GetWorldUnitAbilities(leader);

            if (!leaderAbilities.HasFlag(LeaderAbility.Rod) || !leader.IsAlive || stack.MovementPoints <= 0)
            {
                return null;
            }

            WorldPathMap? pathMap = Context.Pathfinding.GetPathMap(state, stack, context.AvoidBattles);

            if (pathMap is null)
            {
                return null;
            }

            StackStats stackStats = Context.Engine.UnitStats.GetWorldStackStats(stack);
            Candidate? best = null;

            foreach (Target target in EnumerateTargets(state, stack, pathMap))
            {
                Candidate? candidate = FindBestCandidate(context, pathMap, stackStats, target);

                if (candidate is not null && (best is null || candidate.Value.Score > best.Value.Score))
                {
                    best = candidate;
                }
            }

            if (best is null)
            {
                return null;
            }

            if (best.Value.Position == stack.Position)
            {
                return MakePlan(best.Value.Score, best.Value.Target.Command, context.Memory);
            }
            else
            {
                return PlanMoveToward(context, pathMap, best.Value);
            }
        }

        private Candidate? FindBestCandidate(ActionContext context, WorldPathMap pathMap, StackStats stackStats, Target target)
        {
            WorldState state = context.State;
            WorldStack stack = context.Stack;

            if (stack.Position.GetDistance(target.Position) <= target.Range)
            {
                WorldCommandResult commandResult = target.Command.Execute(state, Context.Engine);

                if (!commandResult.Failed)
                {
                    int score = Score(context, stackStats, target, new WorldPath([]));

                    if (score > 0)
                    {
                        return new Candidate(target, stack.Position, 0, score);
                    }
                }

                return null;
            }

            WorldPlan plan = WorldPlan.For(state);
            WorldMovementLimit movementLimit = new(stack.MovementPoints, stackStats.MaxMovementPoints, TurnLimit: int.MaxValue);
            WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, Context.Engine.Definitions);
            Candidate? best = null;

            foreach (WorldPosition position in ScenarioLocationCalculator.EnumerateTiles(target.Position, target.Range, state.Map))
            {
                if (position != target.Position &&
                    plan.CanPlaceStackAt(position, profile) &&
                    pathMap.TryGetPath(position, movementLimit, out WorldPath? path))
                {
                    int score = Score(context, stackStats, target, path);

                    if (score > 0 && (best is null || score > best.Value.Score))
                    {
                        PathTraversalCalculator.TraversalInfo traversal = Context.Pathfinding.GetTraversalInfo(state, stack, path);

                        if (traversal.Encounter is not PathTraversalCalculator.Encounter.Battle)
                        {
                            best = new Candidate(target, position, path.Cost, score);
                        }
                    }
                }
            }

            return best;
        }

        private static int Score(ActionContext context, StackStats stackStats, Target target, WorldPath path)
        {
            return UtilityScore.Combine(
            [
                Considerations.TargetInterest(target.Interest),
                Considerations.TargetMoveCost(path.Cost, stackStats.MaxMovementPoints * MoveTurnLimit),
                Considerations.RouteSafety(context, path)
            ]);
        }

        private IEnumerable<Target> EnumerateTargets(WorldState state, WorldStack stack, WorldPathMap pathMap)
        {
            WorldPlayer player = state.Players[stack.OwnerId];
            WorldAiAttitudeDefinition attitude = Context.Engine.Definitions.GetAiAttitude(player.AiAttitude);

            foreach (WorldRod rod in state.Rods.Values)
            {
                if (DiplomacyCalculator.IsHostile(state, stack.OwnerId, rod.OwnerId))
                {
                    WorldRemoveRodCommand command = new(stack.Id, rod.Position);

                    yield return new Target(rod.Position, Context.Engine.Globals.RodRemoveRange, attitude.RemoveRodInterest, command);
                }
            }

            if (ResourceSetCalculator.CanAfford(player.Resources, Context.Engine.Globals.RodCost))
            {
                WorldPlan plan = WorldPlan.For(state);

                foreach (WorldResourceNode node in state.ResourceNodes.Values)
                {
                    WorldPlayerId? landOwner = plan.GetLandOwner(node.Position);

                    if (landOwner is null || DiplomacyCalculator.IsHostile(state, stack.OwnerId, landOwner.Value))
                    {
                        if (!HasAdjacentRod(state, plan, node))
                        {
                            foreach (WorldPosition position in ScenarioLocationCalculator.EnumerateTiles(node.Position, 1, state.Map))
                            {
                                WorldMapCell cell = state.Map.GetCellAt(position);

                                if (cell.Feature is not (WorldMapFeature.Forest or WorldMapFeature.Road))
                                {
                                    if (pathMap.TryGetPath(position, WorldMovementLimit.Unlimited, out WorldPath? _))
                                    {
                                        WorldCreateRodCommand command = new(stack.Id, position);

                                        yield return new Target(position, Context.Engine.Globals.RodPlantRange, attitude.CreateRodInterest, command);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private static bool HasAdjacentRod(WorldState state, WorldPlan plan, WorldResourceNode node)
        {
            foreach (WorldPosition position in ScenarioLocationCalculator.EnumerateTiles(node.Position, 1, state.Map))
            {
                if (plan.GetRodAt(position) is not null)
                {
                    return true;
                }
            }

            return false;
        }

        private WorldAiActionPlan? PlanMoveToward(ActionContext context, WorldPathMap pathMap, Candidate candidate)
        {
            WorldStack stack = context.Stack;

            WorldPosition? movePosition = Context.Pathfinding.FindMoveTowardCell(context.State, stack, pathMap, candidate.Position, context.AvoidBattles);

            if (movePosition is not null)
            {
                WorldAiMoveStackCommand command = new(stack.Id, movePosition.Value, context.AvoidBattles);

                return MakePlan(candidate.Score, command, context.Memory);
            }

            return null;
        }
    }
}
