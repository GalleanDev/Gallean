namespace Gallean.Engine;

internal sealed partial class BattleAiPlanner
{
    private sealed record HealItemAction(IEngineContext Context, int Priority) : AbstractAction(Context, Priority)
    {
        private static readonly UtilityScore.ResponseCurve WoundedCurve =
            new UtilityScore.ResponseCurve.Polynomial(Slope: MaxScore, Exponent: 3, XShift: 0, YShift: 0);

        private BattleAiEstimator Estimator { get; } = new(Context);

        public override BattleAiActionPlan? Plan(BattleState state, BattleUnit unit)
        {
            (int Score, BattleUseItemCommand Command)? best = null;

            foreach (BattleItem item in state.Items)
            {
                ItemDefinition itemDefinition = Context.Definitions.GetItem(item.ItemId);

                if (item.Side == unit.Side && itemDefinition.Effect is HealItemEffect effect)
                {
                    foreach ((BattleUnit target, GridPosition _) in state.GetGrid(unit.Side).GetUnits())
                    {
                        if (target.SummonerId is null)
                        {
                            BattleUseItemCommand command = new(unit.Id, item.Slot, new BattleAttackUnitTarget(target.Id));
                            BattleCommandResult commandResult = command.Execute(state, Context);

                            if (!commandResult.Failed)
                            {
                                int score = UtilityScore.Combine([Wounded(state, target), Stronger(state, unit, target, effect)]);

                                if (score > 0 && (best is null || score > best.Value.Score))
                                {
                                    best = (score, command);
                                }
                            }
                        }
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

        private UtilityScore.Consideration Wounded(BattleState state, BattleUnit target)
        {
            UnitStats targetStats = Context.UnitStats.GetBattleUnitStats(state, target.Id);

            return UtilityScore.Ratio(targetStats.MaxHitpoints - target.Hitpoints, targetStats.MaxHitpoints, WoundedCurve);
        }

        private UtilityScore.Consideration Stronger(BattleState state, BattleUnit unit, BattleUnit target, HealItemEffect effect)
        {
            UnitStats targetStats = Context.UnitStats.GetBattleUnitStats(state, target.Id);
            int heal = Math.Min(effect.Hitpoints, targetStats.MaxHitpoints - target.Hitpoints);
            int power = Estimator.EstimateAttackPower(state, unit);

            return UtilityScore.Flag(heal > power);
        }
    }
}
