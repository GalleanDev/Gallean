using static Gallean.Engine.WorldAiTargetEnumerator;

namespace Gallean.Engine;

internal sealed partial class WorldAiPlanner
{
    private sealed partial record AttackAction(WorldAiContext Context, int Priority) : AbstractStackAction(Context, Priority)
    {
        private const int BlockingRadius = 1;
        private const int DefaultTargetPriority = 3;
        private const int TargetPriorityScore = 132;

        public override WorldAiActionPlan? Visit(WorldStackOrder.Normal order, ActionContext context)
        {
            return PlanNormalAttack(context, Enumerate(context.State, context.Stack, TargetType.Enemy | TargetType.Ruin, area: null, Context.Engine.Definitions));
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Stand order, ActionContext context)
        {
            return null;
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Guard order, ActionContext context)
        {
            WorldState state = context.State;
            TargetArea area = new(context.Stack.Position, Context.Engine.Globals.AiStackGuardRange / 2);
            List<WorldAiTarget> targets = [];

            foreach (WorldAiTarget target in Enumerate(state, context.Stack, TargetType.EnemyStack, area, Context.Engine.Definitions))
            {
                if (target is WorldAiTarget.Stack stackTarget &&
                    state.Stacks[stackTarget.StackId].Order is not WorldStackOrder.Stand)
                {
                    targets.Add(target);
                }
            }

            return PlanAttack(context, targets, BattleScoringType.Ordered);
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.AttackStack order, ActionContext context)
        {
            if (context.State.Stacks.TryGetValue(order.TargetId, out WorldStack? target) && !target.Concealed)
            {
                return PlanAttack(context, [new WorldAiTarget.Stack(order.TargetId)], BattleScoringType.Ordered);
            }
            else
            {
                return null;
            }
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.DefendStack order, ActionContext context)
        {
            if (!context.State.Stacks.TryGetValue(order.TargetId, out WorldStack? protectedStack))
            {
                return null;
            }

            TargetArea area = new(protectedStack.Position, Context.Engine.Globals.AiStackDefendRange / 2);
            IEnumerable<WorldAiTarget> targets = Enumerate(context.State, context.Stack, TargetType.Enemy | TargetType.Ruin, area, Context.Engine.Definitions);
            TargetArea adjacentArea = new(protectedStack.Position, 1);
            IEnumerable<WorldAiTarget> adjacentTiles = EnumerateFreeTiles(context.State, context.Stack, adjacentArea, Context.Engine.Definitions);

            return PlanAttack(context, targets.Concat(adjacentTiles), BattleScoringType.Ordered);
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.SecureCity order, ActionContext context)
        {
            return PlanAttack(context, [new WorldAiTarget.Fortification(order.TargetId)], BattleScoringType.Ordered);
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Roam order, ActionContext context)
        {
            WorldPlan plan = WorldPlan.For(context.State);
            WorldFortification? fortification = plan.GetFortificationAt(context.Stack.Position);

            if (fortification is not (WorldCity or WorldCapital { CapturedById: null }))
            {
                return PlanAttack(context, Enumerate(context.State, context.Stack, TargetType.Enemy, area: null, Context.Engine.Definitions), BattleScoringType.Roaming);
            }
            else
            {
                return null;
            }
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Explore order, ActionContext context)
        {
            IEnumerable<WorldAiTarget> targets = Enumerate(context.State, context.Stack, TargetType.Enemy | TargetType.Ruin, BlockingArea(context), Context.Engine.Definitions);

            return PlanNormalAttack(context, targets);
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.MoveToLocation order, ActionContext context)
        {
            if (context.Stack.Position.GetDistance(order.TargetPosition) > order.Radius)
            {
                TargetArea area = new(order.TargetPosition, order.Radius);

                return PlanAttack(context, EnumerateFreeTiles(context.State, context.Stack, area, Context.Engine.Definitions), BattleScoringType.Ordered);
            }
            else
            {
                return null;
            }
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.DefendLocation order, ActionContext context)
        {
            TargetArea area = new(order.TargetPosition, order.Radius);
            IEnumerable<WorldAiTarget> targets = Enumerate(context.State, context.Stack, TargetType.EnemyStack, area, Context.Engine.Definitions);

            if (context.Stack.Position.GetDistance(order.TargetPosition) > order.Radius)
            {
                targets = targets.Concat(EnumerateFreeTiles(context.State, context.Stack, area, Context.Engine.Definitions));
            }

            return PlanAttack(context, targets, BattleScoringType.Ordered);
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Berserk order, ActionContext context)
        {
            return PlanAttack(context, Enumerate(context.State, context.Stack, TargetType.Enemy, area: null, Context.Engine.Definitions), BattleScoringType.Ordered);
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
            IEnumerable<WorldAiTarget> targets = Enumerate(context.State, context.Stack, TargetType.Enemy | TargetType.Ruin, BlockingArea(context), Context.Engine.Definitions);

            return PlanNormalAttack(context, targets);
        }

        public override WorldAiActionPlan? Visit(WorldStackOrder.Reinforce order, ActionContext context)
        {
            return PlanNormalAttack(context, Enumerate(context.State, context.Stack, TargetType.Enemy | TargetType.Ruin, area: null, Context.Engine.Definitions));
        }

        private WorldAiActionPlan? PlanNormalAttack(ActionContext context, IEnumerable<WorldAiTarget> targets)
        {
            if (ThiefCalculator.IsThief(context.Stack, Context.Engine.Definitions))
            {
                return null;
            }

            (int Score, BattleInfo Battle)? best = null;

            foreach (BattleInfo battle in EnumerateBattles(context, targets))
            {
                int score = ScoreBattle(context, battle, battle.ScoringType);

                if (score > 0)
                {
                    if (best is null || score > best.Value.Score)
                    {
                        int outcomeScore = ScoreBattleOutcome(context, battle, battle.ScoringType);

                        if (outcomeScore > 0)
                        {
                            best = (score, battle);
                        }
                    }
                }
            }

            if (best is null)
            {
                return null;
            }

            return MakeAttackPlan(context, best.Value.Battle, best.Value.Score);
        }

        private WorldAiActionPlan? PlanAttack(ActionContext context, IEnumerable<WorldAiTarget> targets, BattleScoringType scoring)
        {
            (int Score, BattleInfo Battle)? best = null;

            foreach (BattleInfo battle in EnumerateBattles(context, targets))
            {
                int score = ScoreBattle(context, battle, scoring);

                if (score > 0)
                {
                    if (best is null || score > best.Value.Score)
                    {
                        int outcomeScore = ScoreBattleOutcome(context, battle, scoring);

                        if (outcomeScore > 0)
                        {
                            best = (score, battle);
                        }
                    }
                }
            }

            if (best is null)
            {
                return null;
            }

            return MakeAttackPlan(context, best.Value.Battle, best.Value.Score);
        }

        private WorldAiActionPlan MakeAttackPlan(ActionContext context, BattleInfo battle, int score)
        {
            WorldCastSpellCommand? attackCast = null;
            WorldStack? attackSummon = null;
            WorldUseItemCommand? attackPotion = null;

            if (battle.BattleTarget is WorldAiTarget.Stack target)
            {
                WorldStack targetStack = context.State.Stacks[target.StackId];
                WorldPlan plan = WorldPlan.For(context.State);

                if (!plan.IsPlayerDefeated(context.Stack.OwnerId))
                {
                    attackCast = Context.Spellcasting.FindAttackCast(context.State, context.Stack, targetStack, battle.Power);
                }

                attackSummon = FindSummon(context, battle.BattleTarget);
                attackPotion = FindPotion(context, targetStack, battle.Power);
            }

            if (attackCast is not null)
            {
                return MakePlan(score, attackCast, context.Memory);
            }
            else if (attackSummon is not null)
            {
                WorldAiMoveStackCommand moveCommand = new(attackSummon.Id, battle.BattlePosition, context.AvoidBattles);

                return MakePlan(score, moveCommand, context.Memory);
            }
            else if (attackPotion is not null)
            {
                return MakePlan(score, attackPotion, context.Memory);
            }
            else
            {
                WorldAiStackMemory stackMemory = context.Memory.GetStackMemory(context.Stack);
                WorldAiMemory memory = context.Memory.WithStackMemory(context.Stack.Id, stackMemory with { Target = battle.Target });
                WorldAiMoveStackCommand moveCommand = new(context.Stack.Id, battle.TargetPosition, context.AvoidBattles);

                return MakePlan(score, moveCommand, memory);
            }
        }

        private WorldStack? FindSummon(ActionContext context, WorldAiTarget target)
        {
            foreach (WorldStack stack in context.State.Stacks.Values)
            {
                if (stack.OwnerId == context.Stack.OwnerId && IsSummon(stack))
                {
                    foreach (BattleInfo battle in EnumerateBattles(context with { Stack = stack }, [target]))
                    {
                        if (battle.BattleTarget == target)
                        {
                            return stack;
                        }
                    }
                }
            }

            return null;
        }

        private WorldUseItemCommand? FindPotion(ActionContext context, WorldStack target, WorldAiEstimator.PowerEstimate power)
        {
            WorldStack stack = context.Stack;
            WorldPlayer owner = context.State.Players[stack.OwnerId];
            WorldPlayer targetOwner = context.State.Players[target.OwnerId];

            if (WorldHelpers.IsRacePlayable(owner.Race) &&
                WorldHelpers.IsRacePlayable(targetOwner.Race) &&
                !power.AtLeast(BattleSide.Attacker, Context.Engine.Globals.AiBoostPotionMaxPowerPercent))
            {
                (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(Context.Engine.Definitions);
                WorldUnitGroup.Stack stackGroup = new(stack.Id);
                WorldItemTarget.Unit leaderTarget = new(stackGroup, leader.Id);

                foreach (WorldItem item in stack.Inventory.Items)
                {
                    ItemDefinition itemDefinition = Context.Engine.Definitions.GetItem(item.DefinitionId);

                    if (itemDefinition.Effect is TemporaryBoostItemEffect)
                    {
                        WorldUseItemCommand command = new(stackGroup, item.Id, leaderTarget);
                        WorldCommandResult commandResult = command.Execute(context.State, Context.Engine);

                        if (!commandResult.Failed)
                        {
                            return command;
                        }
                    }
                }
            }

            return null;
        }

        private int ScoreBattle(ActionContext context, BattleInfo battle, BattleScoringType scoring)
        {
            return scoring switch
            {
                BattleScoringType.Ordered => ScoreOrderedBattle(context, battle),
                BattleScoringType.Roaming => WithTargetPriority(context, battle, ScoreRoamingBattle(context, battle)),
                BattleScoringType.Prefiltered => WithTargetPriority(context, battle, ScorePrefilteredBattle(context, battle)),
                BattleScoringType.Simulated => WithTargetPriority(context, battle, ScoreSimulatedBattle(context, battle)),
                BattleScoringType.Summon => WithTargetPriority(context, battle, ScoreSummonBattle(context, battle))
            };

            static int WithTargetPriority(ActionContext context, BattleInfo battle, int score)
            {
                if (score > 0)
                {
                    int priority = battle.BattleTarget.Accept(new WorldAiTargetPriorityVisitor(), new WorldAiTargetPriorityVisitor.Context(context.State));

                    return Math.Max(score + ((priority - DefaultTargetPriority) * TargetPriorityScore), 0);
                }
                else
                {
                    return 0;
                }
            }
        }

        private int ScoreOrderedBattle(ActionContext context, BattleInfo battle)
        {
            return UtilityScore.Combine(
            [
                Considerations.PowerRatio(battle.Power),
                Considerations.ScenarioObjective(context, battle.Target),
                Considerations.ScenarioBlockedTarget(context, battle.BattleTarget)
            ]);
        }

        private int ScoreSummonBattle(ActionContext context, BattleInfo battle)
        {
            int distance = context.Stack.Position.GetDistance(battle.TargetPosition);

            return UtilityScore.Combine(
            [
                Considerations.SummonRange(distance),
                Considerations.PlayableDefender(context, battle),
                Considerations.PowerRatio(battle.Power),
                Considerations.ScenarioObjective(context, battle.Target),
                Considerations.ScenarioBlockedTarget(context, battle.BattleTarget),
                Considerations.Survival(Context.Estimator, context, battle)
            ]);
        }

        private int ScoreRoamingBattle(ActionContext context, BattleInfo battle)
        {
            WorldState state = context.State;
            WorldPlayer player = state.Players[context.Stack.OwnerId];
            WorldAiAttitudeDefinition attitude = Context.Engine.Definitions.GetAiAttitude(player.AiAttitude);
            WorldAiTargetInterestVisitor interestVisitor = new(attitude);
            int interest = battle.Target.Accept(interestVisitor, new WorldAiTargetInterestVisitor.Context(state, context.Stack.OwnerId));
            int distance = context.Stack.Position.GetDistance(battle.TargetPosition);

            return UtilityScore.Combine(
            [
                Considerations.PowerFilter(battle.Power),
                Considerations.PowerRatio(battle.Power),
                Considerations.Proximity(interest, distance),
                Considerations.ScenarioObjective(context, battle.Target),
                Considerations.ScenarioBlockedTarget(context, battle.BattleTarget)
            ]);
        }

        private int ScorePrefilteredBattle(ActionContext context, BattleInfo battle)
        {
            UtilityScore.Consideration prefilter = Considerations.PowerPrefilter(battle);

            if (prefilter.Score > 0)
            {
                return UtilityScore.Combine(
                [
                    Considerations.PowerRatio(battle.Power),
                    Considerations.ScenarioObjective(context, battle.Target),
                    Considerations.ScenarioBlockedTarget(context, battle.BattleTarget),
                    Considerations.Survival(Context.Estimator, context, battle)
                ]);
            }
            else
            {
                Context.Trace.SkipStackBattle(context.Stack, battle.TargetPosition, battle.BattlePosition, battle.Power);

                return 0;
            }
        }

        private int ScoreSimulatedBattle(ActionContext context, BattleInfo battle)
        {
            UtilityScore.Consideration prefilter = Considerations.PowerPrefilter(battle);

            if (prefilter.Score > 0)
            {
                WorldAiEstimator.BattleEstimate estimate = Context.Estimator.EstimateBattle(battle.BattleState);

                int score = UtilityScore.Combine(
                [
                    Considerations.Victory(estimate),
                    Considerations.TradeExperience(estimate),
                    Considerations.TradeUnits(estimate),
                    Considerations.LeaderRetained(context, battle, estimate),
                    Considerations.ExperienceScore(estimate),
                    Considerations.ExperienceRetained(estimate),
                    Considerations.HitpointsRetained(estimate),
                    Considerations.UnitsRetained(estimate),
                    Considerations.HitpointsRecoverability(estimate),
                    Considerations.UnitsRecoverability(estimate),
                    Considerations.ScenarioObjective(context, battle.Target),
                    Considerations.ScenarioBlockedTarget(context, battle.BattleTarget),
                    Considerations.Survival(Context.Estimator, context, battle)
                ]);

                Context.Trace.EstimateStackBattle(context.Stack, battle.TargetPosition, battle.BattlePosition, estimate, score);

                return score;
            }
            else
            {
                Context.Trace.SkipStackBattle(context.Stack, battle.TargetPosition, battle.BattlePosition, battle.Power);

                return 0;
            }
        }

        private int ScoreBattleOutcome(ActionContext context, BattleInfo battle, BattleScoringType scoring)
        {
            return scoring switch
            {
                BattleScoringType.Ordered => UtilityScore.Combine(EnumerateOrderedConsiderations()),
                BattleScoringType.Roaming => UtilityScore.Combine(EnumerateRoamingConsiderations()),
                BattleScoringType.Prefiltered => MaxScore,
                BattleScoringType.Simulated => MaxScore,
                BattleScoringType.Summon => MaxScore
            };

            IEnumerable<UtilityScore.Consideration> EnumerateOrderedConsiderations()
            {
                WorldAiEstimator.BattleEstimate estimate = Context.Estimator.EstimateBattle(battle.BattleState);

                yield return Considerations.Progress(estimate);
            }

            IEnumerable<UtilityScore.Consideration> EnumerateRoamingConsiderations()
            {
                WorldAiEstimator.BattleEstimate estimate = Context.Estimator.EstimateBattle(battle.BattleState);

                yield return Considerations.Progress(estimate);
                yield return Considerations.Survival(Context.Estimator, context, battle);
            }
        }

        private IEnumerable<BattleInfo> EnumerateBattles(ActionContext context, IEnumerable<WorldAiTarget> targets)
        {
            WorldStack stack = context.Stack;

            if (stack.MovementPoints <= 0)
            {
                yield break;
            }

            WorldPathMap? pathMap = Context.Pathfinding.GetPathMap(context.State, stack, context.AvoidBattles);

            if (pathMap is null)
            {
                yield break;
            }

            IReadOnlyList<WorldAiPathfinding.TargetPath> targetPaths = Context.Pathfinding.GetTargetPaths(context.State, stack, pathMap, targets);

            foreach (WorldAiPathfinding.TargetPath targetPath in targetPaths)
            {
                WorldAiMoveStackCommand moveCommand = new(stack.Id, targetPath.Position, context.AvoidBattles);
                WorldCommandResult moveResult = moveCommand.Execute(context.State, Context.Engine);

                if (!moveResult.Failed)
                {
                    PathTraversalCalculator.TraversalInfo traversal = Context.Pathfinding.GetTraversalInfo(context.State, stack, targetPath.Path);

                    if (traversal.Encounter is PathTraversalCalculator.Encounter.Battle { CanBegin: true })
                    {
                        BattleInfo? battleInfo = GetBattleInfo(
                            Context, context.State, stack, targetPath.Target, targetPath.Position, traversal.Encounter);

                        if (battleInfo is not null)
                        {
                            yield return battleInfo;
                        }
                    }
                }
            }
        }

        private static TargetArea BlockingArea(ActionContext context)
        {
            return new TargetArea(context.Stack.Position, BlockingRadius);
        }

        private bool IsSummon(WorldStack stack)
        {
            (_, _, UnitDefinition leaderDefinition) = stack.GetLeader(Context.Engine.Definitions);

            return leaderDefinition.Category is UnitCategory.Summon;
        }
    }
}
