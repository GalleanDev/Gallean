namespace Gallean.Engine;

internal sealed partial class BattleAiPlanner
{
    private sealed record AttackItemAction(IEngineContext Context, int Priority) : AbstractAction(Context, Priority)
    {
        private const int MaxPowerPercent = 70;

        private BattleAiEstimator BattleEstimator { get; } = new(Context);
        private WorldAiEstimator WorldEstimator { get; } = new(Context);
        private BattleAiTargetProvider TargetProvider { get; } = new(Context);

        public override BattleAiActionPlan? Plan(BattleState state, BattleUnit unit)
        {
            (int Score, BattleUseItemCommand Command)? best = null;

            foreach ((BattleAttackTarget target, BattleItem item) in TargetProvider.GetItemTargets(state, unit))
            {
                ItemDefinition itemDefinition = Context.Definitions.GetItem(item.ItemId);

                if (itemDefinition.Effect is AttackItemEffect effect)
                {
                    UnitAttackDefinition attack = Context.Definitions.GetAttack(effect.AttackId);
                    AttackScorer.Context scorerContext = new(Context, BattleEstimator, state, unit, attack);
                    int score = UtilityScore.Combine([Target(target, scorerContext), Outmatched(state, unit.Side)]);

                    if (score > 0 && (best is null || score > best.Value.Score))
                    {
                        best = (score, new BattleUseItemCommand(unit.Id, item.Slot, target));
                    }
                }
            }

            if (best is null)
            {
                return null;
            }
            else
            {
                return MakePlan(best.Value.Score, best.Value.Command);
            }
        }

        private static UtilityScore.Consideration Target(BattleAttackTarget target, AttackScorer.Context scorerContext)
        {
            return UtilityScore.Of(AttackScorer.Score(target, scorerContext));
        }

        private UtilityScore.Consideration Outmatched(BattleState state, BattleSide side)
        {
            WorldAiEstimator.PowerEstimate estimate = WorldEstimator.EstimatePower(state);

            return UtilityScore.Flag(!estimate.AtLeast(side, MaxPowerPercent));
        }
    }
}
