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

        if (attacker.HasStatusEffect<BattleTransformStatusEffect>())
        {
            return BattleAttackResult.Fail(BattleCommandError.UnitAlreadyTransformed);
        }

        ImmutableArray<UnitDefinition> forms = BattleTransformationCalculator.GetForms(context, attacker, attack);

        if (forms.IsEmpty)
        {
            return BattleAttackResult.Fail(BattleCommandError.TargetIncorrect);
        }

        UnitDefinition transformDefinition = BattleTransformationCalculator.SelectForm(state, context, attacker, forms);
        int level = GetLevel(context, attacker, transformDefinition);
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

    private static int GetLevel(IEngineContext context, BattleUnit unit, UnitDefinition form)
    {
        if (context.Globals.KeepLevelOnTransformSelf)
        {
            return Math.Max(unit.Level, form.Level);
        }
        else
        {
            return form.Level;
        }
    }
}
