using Gallean.Common;

namespace Gallean.Engine;

internal sealed class ReduceLevelAttackResolver : BattleAbstractAttackResolver, IStaticInstance<ReduceLevelAttackResolver>
{
    protected override BattleCommandError? ValidateTarget(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnit target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        if (target.IsRetreating())
        {
            return BattleCommandError.TargetIncorrect;
        }

        if (GetReducedUnit(state, context, attackerId, target, attack) is null)
        {
            return BattleCommandError.TargetAtMinLevel;
        }

        return null;
    }

    protected override IReadOnlyList<BattleEvent> OnHit(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnitId targetId,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        BattleUnit target = state.GetUnit(targetId);

        (UnitDefinitionId DefinitionId, int Level)? unit = GetReducedUnit(state, context, attackerId, target, attack);

        if (unit is not null)
        {
            (UnitDefinitionId definitionId, int level) = unit.Value;
            (int hitpointsAfter, int maxHitpointsAfter) = BattleTransformationCalculator.GetTransformedHitpoints(
                state,
                context,
                targetId,
                BattleTransformType.LevelDrain,
                definitionId,
                level);

            int? remainingTurns;
            if (attack.IsInfinite)
            {
                remainingTurns = null;
            }
            else
            {
                remainingTurns = context.Globals.ReduceLevelEffectDurationTurns;
            }

            return
            [
                new BattleUnitTransformAppliedEvent(
                    attackerId,
                    targetId,
                    BattleTransformType.LevelDrain,
                    definitionId,
                    level,
                    hitpointsAfter,
                    maxHitpointsAfter,
                    remainingTurns)
            ];
        }

        return [];
    }

    private static (UnitDefinitionId DefinitionId, int Level)? GetReducedUnit(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnit target,
        UnitAttackDefinition attack)
    {
        if (target.Level <= 1)
        {
            return null;
        }

        UnitDefinition definition = context.Definitions.GetUnit(target.DefinitionId);

        if (target.Level > definition.Level)
        {
            BattleUnit attacker = state.GetUnit(attackerId);
            UnitDefinition attackerDefinition = context.Definitions.GetUnit(attacker.DefinitionId);
            int attackerExperiencePercent;

            if (IsOwnAttack(attackerDefinition, attack))
            {
                attackerExperiencePercent = context.Globals.ReduceLevelAttackerExperiencePercent;
            }
            else
            {
                attackerExperiencePercent = 0;
            }

            int level = BattleUnitExperienceCalculator.GetDrainedLevel(
                state,
                context,
                target.Id,
                attackerId,
                attackerExperiencePercent,
                context.Globals.ReduceLevelPerHitLimit);

            return (target.DefinitionId, level);
        }

        if (definition.PreviousUnitId is null || context.Globals.ReduceLevelKeepTypeUnits.Contains(definition.Id))
        {
            return null;
        }

        UnitDefinition previousDefinition = context.Definitions.GetUnit(definition.PreviousUnitId.Value);

        return (previousDefinition.Id, previousDefinition.Level);

        static bool IsOwnAttack(UnitDefinition definition, UnitAttackDefinition attack)
        {
            return definition.Attack.Id == attack.Id ||
                   definition.Attack.AlternativeAttackId == attack.Id ||
                   definition.SecondaryAttack?.Id == attack.Id;
        }
    }
}
