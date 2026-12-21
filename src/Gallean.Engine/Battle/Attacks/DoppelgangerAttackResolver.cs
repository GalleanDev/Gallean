using Gallean.Common;

namespace Gallean.Engine;

internal sealed class DoppelgangerAttackResolver : IBattleAttackResolver, IStaticInstance<DoppelgangerAttackResolver>
{
    public BattleAttackResult Resolve(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleAttackTarget target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        BattleUnitId? targetUnitId = target.GetUnitId();
        if (targetUnitId is null)
        {
            return BattleAttackResult.Fail(BattleCommandError.AttackRequiresUnitTarget);
        }

        BattleUnit targetUnit = state.GetUnit(targetUnitId.Value);

        if (!targetUnit.IsActive())
        {
            return BattleAttackResult.Fail(BattleCommandError.TargetDead);
        }

        if (!CanTransformInto(context, targetUnit, attack, attackStats))
        {
            return BattleAttackResult.Fail(BattleCommandError.DoppelgangerTargetInvalid);
        }

        UnitWard? ward = BattleUnitWardCalculator.FindBlockingWard(targetUnit, attack, attackStats, context.Definitions, context.Globals);

        if (ward is null)
        {
            UnitDefinition transformDefinition = context.Definitions.GetUnit(targetUnit.DefinitionId);
            int level = BattleTransformationCalculator.GetDoppelgangerLevel(state, context, attackerId, targetUnit.Id);

            (int hitpointsAfter, int maxHitpointsAfter) = BattleTransformationCalculator.GetTransformedHitpoints(
                state,
                context,
                attackerId,
                BattleTransformType.Doppelganger,
                transformDefinition.Id,
                level);

            int? remainingTurns;
            if (HitCalculator.RollInfinite(attackStats, context.Random))
            {
                remainingTurns = null;
            }
            else
            {
                remainingTurns = context.Globals.DoppelgangerEffectDurationTurns;
            }

            return new BattleAttackResult(
                [
                    new BattleUnitTransformAppliedEvent(
                        attackerId,
                        attackerId,
                        BattleTransformType.Doppelganger,
                        transformDefinition.Id,
                        level,
                        hitpointsAfter,
                        maxHitpointsAfter,
                        remainingTurns)
                ],
                DidHit: false,
                Error: null);
        }
        else
        {
            return new BattleAttackResult(
                [
                    new BattleUnitAttackedEvent(attackerId, targetUnit.Id, attack.Id),
                    new BattleUnitAttackBlockedEvent(attackerId, targetUnit.Id, attack.Id, ward),
                    new BattleUnitWardConsumedEvent(targetUnit.Id, ward)
                ],
                DidHit: false,
                Error: null);
        }
    }

    public bool CanUseAlternativeAttack(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        UnitAttackDefinition attack)
    {
        UnitAttackStats attackStats = context.UnitStats.GetBattleAttackStats(state, attackerId, attack);

        foreach (BattleUnitId unitId in state.GetAllUnitIds())
        {
            BattleUnit unit = state.GetUnit(unitId);

            if (unit.IsActive() && CanTransformInto(context, unit, attack, attackStats))
            {
                return false;
            }
        }

        return true;
    }

    private static bool CanTransformInto(IEngineContext context, BattleUnit target, UnitAttackDefinition attack, UnitAttackStats attackStats)
    {
        UnitDefinition targetDefinition = context.Definitions.GetUnit(target.DefinitionId);

        if (context.Globals.DoppelgangerBlockedUnits.Contains(targetDefinition.Id))
        {
            return false;
        }

        UnitWard? blockingWard = BattleUnitWardCalculator.FindBlockingWard(target, attack, attackStats, context.Definitions, context.Globals);
        bool isImmune = blockingWard is not null && blockingWard.Category == UnitWardCategory.Always;

        return !targetDefinition.IsLarge &&
               BattleTransformationCalculator.IsTransformableCategory(targetDefinition.Category) &&
               targetDefinition.Attack.Type != UnitAttackType.Doppelganger &&
               !isImmune;
    }
}
