namespace Gallean.Engine;

internal sealed partial class BattleAiPlanner
{
    private static class AttackScorer
    {
        private const int MaxScore = UtilityScore.MaxScore;
        private const int MinTargetValue = MaxScore / 10;

        public sealed record Context(
            IEngineContext EngineContext,
            BattleAiEstimator Estimator,
            BattleState State,
            BattleUnit Unit,
            UnitAttackDefinition Attack);

        private static readonly UtilityScore.ResponseCurve WeaknessCurve =
            new UtilityScore.ResponseCurve.Polynomial(Slope: MinTargetValue - MaxScore, Exponent: 1, XShift: 0, YShift: MaxScore);

        private static readonly UtilityScore.ResponseCurve PowerCurve =
            new UtilityScore.ResponseCurve.Polynomial(Slope: MaxScore, Exponent: 1, XShift: 0, YShift: MinTargetValue);

        private static readonly UtilityScore.ResponseCurve CountCurve =
            new UtilityScore.ResponseCurve.Root(Slope: MaxScore, Exponent: 2, XShift: 0, YShift: 0);

        public static int Score(BattleAttackTarget target, Context context)
        {
            return target switch
            {
                BattleAttackUnitTarget unitTarget => ScoreUnit(unitTarget, context),
                BattleAttackTileTarget tileTarget => UtilityScore.Combine([FreePosition(context, tileTarget.Position)])
            };
        }

        private static int ScoreUnit(BattleAttackUnitTarget target, Context context)
        {
            BattleUnit targetUnit = context.State.GetUnit(target.UnitId);
            int score = UtilityScore.Combine(GetConsiderations(context, targetUnit));

            if (context.Attack is { Type: UnitAttackType.GiveProtection, Heal: > 0 })
            {
                score += UtilityScore.Combine([Wounded(context, targetUnit), Permanent(targetUnit)]);
            }

            return score;
        }

        private static IEnumerable<UtilityScore.Consideration> GetConsiderations(Context context, BattleUnit target)
        {
            return context.Attack.Type switch
            {
                UnitAttackType.Damage => [Weakness(context, target), Valuable(context, target), Unwarded(context, target), Undefended(context, target), Permanent(target)],
                UnitAttackType.DrainLife => [Weakness(context, target), Valuable(context, target), Unwarded(context, target), Undefended(context, target), Permanent(target)],
                UnitAttackType.DrainLifeOverflow => [Weakness(context, target), Valuable(context, target), Unwarded(context, target), Undefended(context, target), Permanent(target)],
                UnitAttackType.Poison => [Weakness(context, target), Unwarded(context, target), Permanent(target)],
                UnitAttackType.Frostbite => [Weakness(context, target), Unwarded(context, target), Permanent(target)],
                UnitAttackType.Blister => [Weakness(context, target), Unwarded(context, target), Permanent(target)],
                UnitAttackType.ReduceDamage => [Weakness(context, target), Unwarded(context, target), Permanent(target)],
                UnitAttackType.ReduceInitiative => [Weakness(context, target), Unwarded(context, target), Permanent(target)],
                UnitAttackType.ReduceLevel => [Weakness(context, target), Unwarded(context, target), Permanent(target)],
                UnitAttackType.ReduceArmor => [Weakness(context, target), Unwarded(context, target), Permanent(target)],
                UnitAttackType.Doppelganger => [DoppelgangerPower(context, target), Unwarded(context, target)],
                UnitAttackType.Paralyze => [Power(context, target), Unwarded(context, target), Controllable(target), Permanent(target)],
                UnitAttackType.Petrify => [Power(context, target), Unwarded(context, target), Controllable(target), Permanent(target)],
                UnitAttackType.Fear => [Power(context, target), Unwarded(context, target), Controllable(target), Permanent(target)],
                UnitAttackType.TransformEnemy => [Power(context, target), Unwarded(context, target), Controllable(target), Transformable(target), Permanent(target)],
                UnitAttackType.GiveAdditionalAttack => [Power(context, target), Permanent(target)],
                UnitAttackType.Heal => [Wounded(context, target), Permanent(target)],
                UnitAttackType.Cure => [Afflicted(target), Permanent(target)],
                UnitAttackType.Revive => [Fallen(target)],
                UnitAttackType.GiveProtection => [Protectable(context, target), Permanent(target)],
                UnitAttackType.IncreaseDamage => [Boostable(context, target), Permanent(target)],
                UnitAttackType.TransformSelf => [Transformable(target)],
                UnitAttackType.Summon => [UtilityScore.None]
            };
        }

        private static UtilityScore.Consideration Weakness(Context context, BattleUnit target)
        {
            int effectiveHitpoints = BattleAiStatCalculator.GetEffectiveHitpoints(context.EngineContext, context.State, target);

            return UtilityScore.Of(Math.Min(effectiveHitpoints, UtilityScore.MaxScore), WeaknessCurve);
        }

        private static UtilityScore.Consideration Power(Context context, BattleUnit target)
        {
            return UtilityScore.Of(context.Estimator.EstimateUnitPower(context.State, target), PowerCurve);
        }

        private static UtilityScore.Consideration DoppelgangerPower(Context context, BattleUnit target)
        {
            return UtilityScore.Of(context.Estimator.EstimateDoppelgangerPower(context.State, context.Unit, target), PowerCurve);
        }

        private static UtilityScore.Consideration Valuable(Context context, BattleUnit target)
        {
            bool isLethal = IsLethal(context, target);
            UnitAttacks targetAttacks = context.EngineContext.UnitStats.GetBattleUnitAttacks(context.State, target.Id);
            bool isHealer = targetAttacks.HasAnyAttackType(UnitAttackType.Heal, UnitAttackType.Revive);

            return UtilityScore.Flag(isLethal || isHealer, MinTargetValue);
        }

        private static UtilityScore.Consideration Unwarded(Context context, BattleUnit target)
        {
            UnitAttackStats attackStats = context.EngineContext.UnitStats.GetBattleAttackStats(context.State, context.Unit.Id, context.Attack);
            UnitWard? ward = BattleUnitWardCalculator.FindBlockingWard(
                target,
                context.Attack,
                attackStats,
                context.EngineContext.Definitions,
                context.EngineContext.Globals);

            if (ward is not null)
            {
                return ward.Category switch
                {
                    UnitWardCategory.Once => UtilityScore.Of(MinTargetValue),
                    UnitWardCategory.Always => UtilityScore.None
                };
            }
            else
            {
                return UtilityScore.Full;
            }
        }

        private static UtilityScore.Consideration Undefended(Context context, BattleUnit target)
        {
            bool isUndefended = !target.HasStatusEffect<BattleDefendStatusEffect>();
            bool isLethal = IsLethal(context, target);

            return UtilityScore.Flag(isUndefended || isLethal, MinTargetValue);
        }

        private static bool IsLethal(Context context, BattleUnit target)
        {
            UnitAttackStats attackStats = context.EngineContext.UnitStats.GetBattleAttackStats(context.State, context.Unit.Id, context.Attack);
            int hitpoints = BattleAiStatCalculator.GetEffectiveHitpoints(context.EngineContext, context.State, target);
            UnitWard? ward = BattleUnitWardCalculator.FindBlockingWard(
                target,
                context.Attack,
                attackStats,
                context.EngineContext.Definitions,
                context.EngineContext.Globals);

            return ward is null && attackStats.Damage >= hitpoints;
        }

        private static UtilityScore.Consideration Permanent(BattleUnit target)
        {
            bool isPermanent = target.SummonerId is null;

            return UtilityScore.Flag(isPermanent, UtilityScore.MinScore);
        }

        private static UtilityScore.Consideration Controllable(BattleUnit target)
        {
            bool isControllable = !target.HasAnyStatusEffect<BattleAbstractDisableEffect, BattleRetreatStatusEffect>();

            return UtilityScore.Flag(isControllable);
        }

        private static UtilityScore.Consideration Transformable(BattleUnit target)
        {
            bool isTransformable = !target.StatusEffects.OfType<BattleTransformStatusEffect>().Any(IsTransformed);

            return UtilityScore.Flag(isTransformable);

            static bool IsTransformed(BattleTransformStatusEffect effect)
            {
                return effect.Type switch
                {
                    BattleTransformType.Transform => true,
                    BattleTransformType.TransformSelf => true,
                    BattleTransformType.Doppelganger => true,
                    BattleTransformType.LevelDrain => false
                };
            }
        }

        private static UtilityScore.Consideration Wounded(Context context, BattleUnit target)
        {
            int maxHitpoints = context.EngineContext.UnitStats.GetBattleUnitStats(context.State, target.Id).MaxHitpoints;

            return UtilityScore.Of(maxHitpoints - target.Hitpoints);
        }

        private static UtilityScore.Consideration Afflicted(BattleUnit target)
        {
            return UtilityScore.Of(target.StatusEffects.Count(effect => effect.IsCurable()), CountCurve);
        }

        private static UtilityScore.Consideration Fallen(BattleUnit target)
        {
            return UtilityScore.Of(target.Level, CountCurve);
        }

        private static UtilityScore.Consideration Protectable(Context context, BattleUnit target)
        {
            UnitAttackStats attackStats = context.EngineContext.UnitStats.GetBattleAttackStats(context.State, context.Unit.Id, context.Attack);
            IReadOnlyList<BattleUnitWardModifier> modifiers = BattleUnitWardCalculator.GetGrantableModifiers(
                target, context.Unit.Id, attackStats, context.EngineContext.Definitions, context.EngineContext.Globals);

            return UtilityScore.Of(modifiers.Count, CountCurve);
        }

        private static UtilityScore.Consideration Boostable(Context context, BattleUnit target)
        {
            if (target.HasStatusEffect<BattleIncreaseDamageStatusEffect>())
            {
                return UtilityScore.None;
            }
            else
            {
                UnitAttacks targetAttacks = context.EngineContext.UnitStats.GetBattleUnitAttacks(context.State, target.Id);

                if (targetAttacks.HasAnyAttackType(UnitAttackType.Damage, UnitAttackType.DrainLife, UnitAttackType.DrainLifeOverflow))
                {
                    UnitAttackStats stats = context.EngineContext.UnitStats.GetBattleAttackStats(context.State, target.Id, targetAttacks.Attack);
                    return UtilityScore.Of(stats.Damage);
                }
                else
                {
                    return UtilityScore.None;
                }
            }
        }

        private static UtilityScore.Consideration FreePosition(Context context, GridPosition position)
        {
            if (context.Attack.Type == UnitAttackType.Summon)
            {
                return UtilityScore.Flag(position.IsFrontLine, MinTargetValue);
            }
            else
            {
                return UtilityScore.None;
            }
        }
    }
}
