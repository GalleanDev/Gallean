using Gallean.Common;

namespace Gallean.Engine;

internal sealed class IncreaseDamageAttackResolver : BattleAbstractAttackResolver, IStaticInstance<IncreaseDamageAttackResolver>
{
    protected override BattleCommandError? ValidateTarget(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnit target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        if (CanIncreaseDamage(context, target, attack, attackStats.IncreaseDamagePercent))
        {
            return null;
        }
        else
        {
            return BattleCommandError.TargetIncorrect;
        }
    }

    protected override IReadOnlyList<BattleEvent> OnHit(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnitId targetId,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        BattleIncreaseDamageStatusEffect statusEffect = new(attackStats.IncreaseDamagePercent, attack.IsInfinite);

        return [new BattleUnitEffectAppliedEvent(attackerId, targetId, statusEffect)];
    }

    private static bool CanIncreaseDamage(IEngineContext context, BattleUnit target, UnitAttackDefinition attack, int percent)
    {
        if (target.IsRetreating())
        {
            return false;
        }

        if (target.IsDisabled() && !attack.IsInfinite)
        {
            return false;
        }

        if (IsDamageIncreased(target, percent))
        {
            return false;
        }

        UnitDefinition targetDefinition = context.Definitions.GetUnit(target.DefinitionId);
        UnitAttackDefinitionId? alternativeAttackId = targetDefinition.Attack.AlternativeAttackId;

        if (alternativeAttackId is null)
        {
            return targetDefinition.HasAnyAttackType(UnitAttackType.Damage, UnitAttackType.DrainLife, UnitAttackType.DrainLifeOverflow);
        }
        else
        {
            UnitAttackDefinition alternativeAttack = context.Definitions.GetAttack(alternativeAttackId.Value);

            return alternativeAttack.Type is UnitAttackType.Damage or UnitAttackType.DrainLife or UnitAttackType.DrainLifeOverflow;
        }
    }

    private static bool IsDamageIncreased(BattleUnit target, int percent)
    {
        return target.StatusEffects.OfType<BattleIncreaseDamageStatusEffect>().Any(effect => effect.Percent >= percent);
    }
}
