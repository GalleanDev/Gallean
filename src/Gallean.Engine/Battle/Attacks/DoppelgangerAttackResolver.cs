using System.Collections.Immutable;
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

        BattleUnit attacker = state.GetUnit(attackerId);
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
            int level = GetLevel(state, context, attacker, targetUnit, transformDefinition);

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

    private static int GetLevel(
        BattleState state,
        IEngineContext context,
        BattleUnit attacker,
        BattleUnit target,
        UnitDefinition transformDefinition)
    {
        if (!context.Globals.DoppelgangerDefinitionLevelCategories.Contains(transformDefinition.Category))
        {
            int unitLevel = Math.Min(attacker.Level, target.Level);
            ImmutableArray<UnitModifierEffects> attackerEffects = UnitModifierCalculator.GetEffects(
                attacker.Modifiers,
                context.Definitions.GetUnit(attacker.DefinitionId),
                attacker.Level,
                attacker.Hitpoints,
                context.Definitions,
                context.Globals);
            int levelBonus = attackerEffects.Sum(modifierEffects => modifierEffects.DoppelgangerLevelBonus);
            int experiencePercent = attackerEffects.Sum(modifierEffects => modifierEffects.DoppelgangerExperiencePercent);
            int inheritedLevel = BattleUnitLevelInheritanceCalculator.GetLevel(
                context.Globals.DoppelgangerLevelInheritance,
                state,
                context,
                transformDefinition,
                attacker.Id,
                unitLevel,
                experiencePercent);

            return Math.Max(transformDefinition.Level, inheritedLevel + levelBonus);
        }
        else
        {
            return transformDefinition.Level;
        }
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
