using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed partial class BattleAiPlanner
{
    private sealed record RetreatAction(IEngineContext Context, int Priority) : AbstractAction(Context, Priority)
    {
        private const int MaxHitpointsLimit = 500;

        private static readonly UtilityScore.ResponseCurve PowerRatioCurve =
            new UtilityScore.ResponseCurve.Polynomial(Slope: 7 * MaxScore, Exponent: 1, XShift: 750, YShift: 0);

        private static readonly UtilityScore.ResponseCurve MaxHitpointsCurve =
            new UtilityScore.ResponseCurve.Polynomial(Slope: MaxScore - UtilityScore.MinScore, Exponent: 1, XShift: 0, YShift: UtilityScore.MinScore);

        private WorldAiEstimator Estimator { get; } = new(Context);
        private BattleAiTargetProvider TargetProvider { get; } = new(Context);

        public override BattleAiActionPlan? Plan(BattleState state, BattleUnit unit)
        {
            BattleRetreatCommand command = new(unit.Id);
            BattleCommandResult commandResult = command.Execute(state, Context);

            if (commandResult.Failed)
            {
                return null;
            }

            int score = ScoreRetreat(state, unit);

            if (score > 0)
            {
                return MakePlan(score, command);
            }
            else
            {
                return null;
            }
        }

        private int ScoreRetreat(BattleState state, BattleUnit unit)
        {
            if (CanDamage(state, unit.Side))
            {
                return UtilityScore.Combine(
                [
                    NotNeutral(state, unit.Side),
                    Leader(unit),
                    AliveAllies(state, unit),
                    Safe(state, unit),
                    MaxHitpoints(state, unit),
                    PowerRatio(state, unit.Side)
                ]);
            }
            else
            {
                return UtilityScore.Combine(
                [
                    NotNeutral(state, unit.Side),
                    Leader(unit)
                ]);
            }
        }

        private static UtilityScore.Consideration NotNeutral(BattleState state, BattleSide side)
        {
            BattleSideInfo info = side switch
            {
                BattleSide.Attacker => state.Info.Attacker,
                BattleSide.Defender => state.Info.Defender
            };

            return UtilityScore.Flag(!info.IsNeutral);
        }

        private UtilityScore.Consideration Leader(BattleUnit unit)
        {
            UnitDefinition definition = Context.Definitions.GetUnit(unit.DefinitionId);

            return UtilityScore.Flag(definition.Leadership is > 0);
        }

        private static UtilityScore.Consideration AliveAllies(BattleState state, BattleUnit unit)
        {
            foreach ((BattleUnit ally, _) in state.GetGrid(unit.Side).GetUnits())
            {
                if (ally.Id != unit.Id && ally.IsActive())
                {
                    return UtilityScore.Full;
                }
            }

            return UtilityScore.None;
        }

        private UtilityScore.Consideration Safe(BattleState state, BattleUnit unit)
        {
            bool hasFastRetreat = HasFastRetreat(unit);
            int damage = EstimateDamage(state, unit);
            int hitpoints = BattleAiStatCalculator.GetEffectiveHitpoints(Context, state, unit);
            bool isSafe = hasFastRetreat || damage < hitpoints;

            return UtilityScore.Flag(isSafe);
        }

        private UtilityScore.Consideration MaxHitpoints(BattleState state, BattleUnit unit)
        {
            UnitStats stats = Context.UnitStats.GetBattleUnitStats(state, unit.Id);

            return UtilityScore.InverseRatio(Math.Min(stats.MaxHitpoints, MaxHitpointsLimit), MaxHitpointsLimit, MaxHitpointsCurve);
        }

        private UtilityScore.Consideration PowerRatio(BattleState state, BattleSide side)
        {
            WorldAiEstimator.PowerEstimate estimate = Estimator.EstimatePower(state);
            int power = estimate.GetPower(side);
            int enemyPower = estimate.GetPower(side.GetOpposite());

            return UtilityScore.Ratio(enemyPower, power + enemyPower, PowerRatioCurve);
        }

        private int EstimateDamage(BattleState state, BattleUnit target)
        {
            BattleSide enemySide = target.Side.GetOpposite();
            UnitGrid<BattleUnit> enemies = state.GetGrid(enemySide);
            int damage = 0;

            foreach ((BattleUnit enemy, _) in enemies.GetUnits())
            {
                if (enemy.IsActive() &&
                    !enemy.IsDisabled() &&
                    !enemy.IsRetreating() &&
                    CanAttack(state, enemy, target))
                {
                    damage += GetUnitDamage(state, enemy, target);
                }
            }

            return damage;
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

        private bool HasFastRetreat(BattleUnit unit)
        {
            UnitDefinition definition = Context.Definitions.GetUnit(unit.DefinitionId);
            ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(unit.Modifiers, definition, unit.Level, Context.Definitions);

            foreach (UnitModifierEffects modifierEffects in effects)
            {
                if (modifierEffects.FastRetreat)
                {
                    return true;
                }
            }

            return false;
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

        private bool CanDamage(BattleState state, BattleSide side)
        {
            foreach ((BattleUnit unit, _) in state.GetGrid(side).GetUnits())
            {
                foreach ((BattleUnit enemy, _) in state.GetGrid(side.GetOpposite()).GetUnits())
                {
                    if (unit.IsActive() && enemy.IsActive() && CanDamage(state, unit, enemy))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool CanDamage(BattleState state, BattleUnit unit, BattleUnit target)
        {
            UnitAttackDefinition attack = Context.Definitions.GetUnit(unit.DefinitionId).Attack;
            UnitAttackStats attackStats = Context.UnitStats.GetBattleAttackStats(state, unit.Id, attack);

            return attack.Type switch
            {
                UnitAttackType.Damage => !IsImmune(target, attack, attackStats),
                UnitAttackType.DrainLife => !IsImmune(target, attack, attackStats),
                UnitAttackType.DrainLifeOverflow => !IsImmune(target, attack, attackStats),
                UnitAttackType.Poison => !IsImmune(target, attack, attackStats),
                UnitAttackType.Frostbite => !IsImmune(target, attack, attackStats),
                UnitAttackType.Blister => !IsImmune(target, attack, attackStats),
                UnitAttackType.Fear => !IsImmune(target, attack, attackStats),
                UnitAttackType.Summon => true,
                UnitAttackType.Doppelganger => true,
                UnitAttackType.TransformSelf => true,
                UnitAttackType.ReduceDamage => false,
                UnitAttackType.ReduceInitiative => false,
                UnitAttackType.ReduceLevel => false,
                UnitAttackType.ReduceArmor => false,
                UnitAttackType.Paralyze => false,
                UnitAttackType.Petrify => false,
                UnitAttackType.TransformEnemy => false,
                UnitAttackType.GiveAdditionalAttack => false,
                UnitAttackType.Heal => false,
                UnitAttackType.Cure => false,
                UnitAttackType.Revive => false,
                UnitAttackType.GiveProtection => false,
                UnitAttackType.IncreaseDamage => false
            };
        }

        private bool IsImmune(BattleUnit target, UnitAttackDefinition attack, UnitAttackStats attackStats)
        {
            UnitWard? ward = BattleUnitWardCalculator.FindBlockingWard(target, attack, attackStats, Context.Definitions, Context.Globals);

            return ward is { Category: UnitWardCategory.Always };
        }
    }
}
