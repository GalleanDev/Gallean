using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

internal sealed class TransformSelfAttackResolver : IBattleAttackResolver, IStaticInstance<TransformSelfAttackResolver>
{
    public bool EndsTurn => false;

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

        if (targetUnitId.Value != attackerId)
        {
            return BattleAttackResult.Fail(BattleCommandError.CanOnlyTransformSelf);
        }

        BattleUnit attacker = state.GetUnit(attackerId);

        if (!attacker.IsActive())
        {
            return BattleAttackResult.Fail(BattleCommandError.TargetDead);
        }

        BattleTransformStatusEffect? transformEffect = BattleTransformationCalculator.GetTransformEffect(attacker);

        if (transformEffect is not null && transformEffect.Type == BattleTransformType.Doppelganger)
        {
            return BattleAttackResult.Fail(BattleCommandError.TargetIncorrect);
        }

        ImmutableArray<UnitDefinition> forms = BattleTransformationCalculator.GetForms(context, attacker, attack);

        if (forms.IsEmpty)
        {
            return BattleAttackResult.Fail(BattleCommandError.TargetIncorrect);
        }

        UnitDefinition transformDefinition = BattleTransformationCalculator.SelectForm(state, context, attacker, forms);
        ImmutableArray<UnitModifierEffects> attackerEffects = UnitModifierCalculator.GetEffects(
            attacker.Modifiers,
            context.Definitions.GetUnit(attacker.DefinitionId),
            attacker.Level,
            attacker.Hitpoints,
            context.Definitions,
            context.Globals);
        int levelBonus = attackerEffects.Sum(modifierEffects => modifierEffects.TransformSelfLevelBonus);
        int experiencePercent = attackerEffects.Sum(modifierEffects => modifierEffects.TransformSelfExperiencePercent);
        int inheritedLevel = BattleUnitLevelInheritanceCalculator.GetLevel(
            context.Globals.TransformSelfLevelInheritance,
            state,
            context,
            transformDefinition,
            attackerId,
            attacker.Level,
            experiencePercent);
        int level = Math.Max(transformDefinition.Level, inheritedLevel + levelBonus);
        (int hitpointsAfter, int maxHitpointsAfter) = BattleTransformationCalculator.GetTransformedHitpoints(
            state,
            context,
            attackerId,
            BattleTransformType.TransformSelf,
            transformDefinition.Id,
            level);

        return new BattleAttackResult(
            [
                new BattleUnitTransformAppliedEvent(
                    attackerId,
                    attackerId,
                    BattleTransformType.TransformSelf,
                    transformDefinition.Id,
                    level,
                    hitpointsAfter,
                    maxHitpointsAfter,
                    RemainingTurns: null)
            ],
            DidHit: false,
            Error: null);
    }
}
