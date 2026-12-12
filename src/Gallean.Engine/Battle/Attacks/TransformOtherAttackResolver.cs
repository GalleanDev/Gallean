using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

internal sealed class TransformOtherAttackResolver : BattleAbstractAttackResolver, IStaticInstance<TransformOtherAttackResolver>
{
    protected override BattleCommandError? ValidateTarget(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnit target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        UnitDefinition targetDefinition = context.Definitions.GetUnit(target.DefinitionId);

        if (!BattleTransformationCalculator.IsTransformableCategory(targetDefinition.Category))
        {
            return BattleCommandError.TargetIncorrect;
        }

        ImmutableArray<UnitDefinition> forms = BattleTransformationCalculator.GetForms(context, target, attack);

        if (forms.IsEmpty)
        {
            return BattleCommandError.TargetIncorrect;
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
        ImmutableArray<UnitDefinition> forms = BattleTransformationCalculator.GetForms(context, target, attack);
        UnitDefinition transformDefinition = BattleTransformationCalculator.SelectForm(state, context, target, forms);
        (int hitpointsAfter, int maxHitpointsAfter) = BattleTransformationCalculator.GetTransformedHitpoints(
            state,
            context,
            targetId,
            BattleTransformType.Transform,
            transformDefinition.Id,
            transformDefinition.Level);

        int? remainingTurns = null;
        if (attackStats.IsInfinite)
        {
            remainingTurns = context.Random.Next(
                context.Globals.TransformEffectMinDurationTurns,
                context.Globals.TransformEffectMaxDurationTurns + 1);
        }

        return
        [
            new BattleUnitTransformAppliedEvent(
                attackerId,
                targetId,
                BattleTransformType.Transform,
                transformDefinition.Id,
                transformDefinition.Level,
                hitpointsAfter,
                maxHitpointsAfter,
                remainingTurns)
        ];
    }
}
