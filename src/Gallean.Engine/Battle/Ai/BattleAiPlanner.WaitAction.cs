using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed partial class BattleAiPlanner
{
    private sealed record WaitAction(IEngineContext Context, int Priority) : AbstractAction(Context, Priority)
    {
        private const int MinTargetValue = MaxScore / 10;

        private static readonly UtilityScore.ResponseCurve WeaknessCurve =
            new UtilityScore.ResponseCurve.Polynomial(Slope: MinTargetValue - MaxScore, Exponent: 1, XShift: 0, YShift: MaxScore);

        private AttackAction Attack { get; } = new(Context, Priority);
        private BattleAiTargetProvider TargetProvider { get; } = new(Context);

        public override BattleAiActionPlan? Plan(BattleState state, BattleUnit unit)
        {
            BattleWaitCommand command = new(unit.Id);
            BattleCommandResult commandResult = command.Execute(state, Context);

            if (commandResult.Failed)
            {
                return null;
            }

            BattleAiActionPlan? attackPlan = Attack.Plan(state, unit);
            int score = ScoreWait(state, unit, attackPlan);

            if (score > 0)
            {
                return MakePlan(score, command);
            }
            else
            {
                return null;
            }
        }

        private int ScoreWait(BattleState state, BattleUnit unit, BattleAiActionPlan? attackPlan)
        {
            if (attackPlan is null)
            {
                return UtilityScore.Combine(
                [
                    Wounded(state, unit),
                    Safe(state, unit)
                ]);
            }
            else if (attackPlan.Value.Command is BattleAttackCommand { Target: BattleAttackUnitTarget attackTarget })
            {
                BattleUnit target = state.GetUnit(attackTarget.UnitId);

                return UtilityScore.Combine(
                [
                    Weakness(state, target),
                    Surviving(state, unit, target),
                    Killable(state, unit, target),
                    Healed(state, unit, target),
                    Safe(state, unit)
                ]);
            }
            else
            {
                return 0;
            }
        }

        private UtilityScore.Consideration Weakness(BattleState state, BattleUnit target)
        {
            int effectiveHitpoints = BattleAiStatCalculator.GetEffectiveHitpoints(Context, state, target);

            return UtilityScore.Of(Math.Min(effectiveHitpoints, UtilityScore.MaxScore), WeaknessCurve);
        }

        private UtilityScore.Consideration Surviving(BattleState state, BattleUnit unit, BattleUnit target)
        {
            int damage = GetUnitDamage(state, unit, target);
            int hitpoints = BattleAiStatCalculator.GetEffectiveHitpoints(Context, state, target);
            bool isSurviving = damage < hitpoints;

            return UtilityScore.Flag(isSurviving);
        }

        private UtilityScore.Consideration Killable(BattleState state, BattleUnit unit, BattleUnit target)
        {
            UnitStats targetStats = Context.UnitStats.GetBattleUnitStats(state, target.Id);
            BattleUnit healthyTarget = target with { Hitpoints = targetStats.MaxHitpoints };
            int damage = GetUnitDamage(state, unit, target) * 2;
            int hitpoints = BattleAiStatCalculator.GetEffectiveHitpoints(Context, state, healthyTarget);
            bool isKillable = damage >= hitpoints;

            return UtilityScore.Flag(isKillable);
        }

        private UtilityScore.Consideration Healed(BattleState state, BattleUnit unit, BattleUnit target)
        {
            int heal = EstimateRoundHeal(state, target.Side);
            BattleUnit healedTarget = target with { Hitpoints = target.Hitpoints + heal };
            int damage = GetUnitDamage(state, unit, target) * 2;
            int hitpoints = BattleAiStatCalculator.GetEffectiveHitpoints(Context, state, healedTarget);
            bool isHealed = damage < hitpoints;

            return UtilityScore.Flag(isHealed);
        }

        private UtilityScore.Consideration Wounded(BattleState state, BattleUnit unit)
        {
            BattleState woundedState = EstimateWoundedState(state, unit.Side);
            BattleAiActionPlan? attackPlan = Attack.Plan(woundedState, unit);

            if (attackPlan is not null)
            {
                return UtilityScore.Of(attackPlan.Value.Score.Value);
            }
            else
            {
                return UtilityScore.None;
            }
        }

        private UtilityScore.Consideration Safe(BattleState state, BattleUnit unit)
        {
            int damage = EstimateRoundDamage(state, unit);
            int hitpoints = BattleAiStatCalculator.GetEffectiveHitpoints(Context, state, unit);
            bool isSafe = damage < hitpoints;

            return UtilityScore.Flag(isSafe);
        }

        private BattleState EstimateWoundedState(BattleState state, BattleSide side)
        {
            BattleState woundedState = state;

            foreach ((BattleUnit unit, _) in state.GetGrid(side).GetUnits())
            {
                if (unit.IsActive())
                {
                    int damage = EstimateRoundDamage(state, unit);
                    int hitpoints = Math.Max(unit.Hitpoints - damage, 1);

                    woundedState = woundedState.WithUnit(unit with { Hitpoints = hitpoints });
                }
            }

            return woundedState;
        }

        private int EstimateRoundHeal(BattleState state, BattleSide side)
        {
            ImmutableArray<BattleUnitTurn> turns = state.TurnQueue.AddRange(state.WaitingQueue);
            int heal = 0;

            foreach (BattleUnitTurn turn in turns)
            {
                BattleUnit? unit = state.TryGetUnit(turn.UnitId);

                if (unit is not null &&
                    unit.Side == side &&
                    unit.IsActive() &&
                    !unit.IsDisabled() &&
                    !unit.IsRetreating())
                {
                    heal += GetUnitHeal(state, unit);
                }
            }

            return heal;
        }

        private int EstimateRoundDamage(BattleState state, BattleUnit target)
        {
            ImmutableArray<BattleUnitTurn> turns = state.TurnQueue.AddRange(state.WaitingQueue);
            int damage = 0;

            foreach (BattleUnitTurn turn in turns)
            {
                BattleUnit? unit = state.TryGetUnit(turn.UnitId);

                if (unit is not null &&
                    unit.Side != target.Side &&
                    unit.IsActive() &&
                    !unit.IsDisabled() &&
                    !unit.IsRetreating() &&
                    CanAttack(state, unit, target))
                {
                    damage += GetUnitDamage(state, unit, target);
                }
            }

            return damage;
        }

        private int GetUnitHeal(BattleState state, BattleUnit unit)
        {
            UnitAttacks attacks = Context.UnitStats.GetBattleUnitAttacks(state, unit.Id);
            int heal = 0;

            if (attacks.Attack.Type == UnitAttackType.Heal)
            {
                UnitAttackStats attackStats = Context.UnitStats.GetBattleAttackStats(state, unit.Id, attacks.Attack);

                heal += attackStats.Heal;
            }

            if (attacks.SecondaryAttack is not null && attacks.SecondaryAttack.Type == UnitAttackType.Heal)
            {
                UnitAttackStats attackStats = Context.UnitStats.GetBattleAttackStats(state, unit.Id, attacks.SecondaryAttack);

                heal += attackStats.Heal;
            }

            return heal;
        }

        private int GetUnitDamage(BattleState state, BattleUnit unit, BattleUnit target)
        {
            UnitDefinition definition = Context.Definitions.GetUnit(unit.DefinitionId);
            UnitAttacks attacks = Context.UnitStats.GetBattleUnitAttacks(state, unit.Id);
            UnitAttackStats attackStats = Context.UnitStats.GetBattleAttackStats(state, unit.Id, attacks.Attack);
            UnitWard? ward = BattleUnitWardCalculator.FindBlockingWard(target, attacks.Attack, attackStats, Context.Definitions, Context.Globals);

            if (ward is null && attacks.HasAnyAttackType(UnitAttackType.Damage, UnitAttackType.DrainLife, UnitAttackType.DrainLifeOverflow))
            {
                int damage = attackStats.Damage;

                if (definition.AttacksTwice)
                {
                    damage *= 2;
                }

                return damage;
            }
            else
            {
                return 0;
            }
        }

        private bool CanAttack(BattleState state, BattleUnit unit, BattleUnit target)
        {
            foreach ((BattleAttackTarget attackTarget, _) in TargetProvider.GetUnitTargets(state, unit))
            {
                if (attackTarget is BattleAttackUnitTarget unitTarget && unitTarget.UnitId == target.Id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
