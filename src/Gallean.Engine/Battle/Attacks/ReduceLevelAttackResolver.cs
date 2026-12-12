using System.Collections.Immutable;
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
            if (attackStats.IsInfinite)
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
        BattleUnit attacker = state.GetUnit(attackerId);
        UnitDefinition attackerDefinition = context.Definitions.GetUnit(attacker.DefinitionId);
        UnitAttacks attackerAttacks = context.UnitStats.GetBattleUnitAttacks(state, attackerId);
        int attackerExperiencePercent;
        int attackerExperienceBonus;
        int levelCount;

        if (IsOwnAttack(attackerAttacks, attack))
        {
            ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffects(
                attacker.Modifiers,
                attackerDefinition,
                attacker.Level,
                attacker.Hitpoints,
                context.Definitions,
                context.Globals);

            attackerExperiencePercent = context.Globals.ReduceLevelAttackerExperiencePercent;
            attackerExperienceBonus = effects.Sum(modifierEffects => modifierEffects.ReduceLevelExperience);
            levelCount = effects.Sum(modifierEffects => modifierEffects.ReduceLevelCount);
        }
        else
        {
            attackerExperiencePercent = 0;
            attackerExperienceBonus = 0;
            levelCount = 0;
        }

        UnitDefinition definition = context.Definitions.GetUnit(target.DefinitionId);

        if (target.Level > definition.Level)
        {
            int drainedLevel = BattleUnitExperienceCalculator.GetDrainedLevel(
                state,
                context,
                target.Id,
                attackerId,
                attackerExperiencePercent,
                attackerExperienceBonus,
                context.Globals.ReduceLevelPerHitLimit);

            levelCount += target.Level - drainedLevel;
        }
        else
        {
            levelCount += 1;
        }

        UnitDefinition reducedDefinition = definition;
        int reducedLevel = target.Level;

        for (int index = 0; index < levelCount; index++)
        {
            if (reducedLevel > reducedDefinition.Level)
            {
                reducedLevel--;
            }
            else if (reducedLevel > 1 &&
                     reducedDefinition.PreviousUnitId is not null &&
                     !context.Globals.ReduceLevelKeepTypeUnits.Contains(reducedDefinition.Id))
            {
                reducedDefinition = context.Definitions.GetUnit(reducedDefinition.PreviousUnitId.Value);
                reducedLevel = reducedDefinition.Level;
            }
        }

        if (reducedDefinition.Id != definition.Id || reducedLevel < target.Level)
        {
            return (reducedDefinition.Id, reducedLevel);
        }
        else
        {
            return null;
        }

        static bool IsOwnAttack(UnitAttacks attacks, UnitAttackDefinition attack)
        {
            return attacks.Attack.Id == attack.Id ||
                   attacks.Attack.AlternativeAttackId == attack.Id ||
                   attacks.SecondaryAttack?.Id == attack.Id;
        }
    }
}
