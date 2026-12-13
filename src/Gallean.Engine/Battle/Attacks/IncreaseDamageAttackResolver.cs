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
        if (CanIncreaseDamage(state, context, target, attackStats))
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
        BattleIncreaseDamageStatusEffect statusEffect = new(attackStats.IncreaseDamagePercent, attackStats.IsInfinite);

        return [new BattleUnitEffectAppliedEvent(attackerId, targetId, statusEffect)];
    }

    private static bool CanIncreaseDamage(BattleState state, IEngineContext context, BattleUnit target, UnitAttackStats attackStats)
    {
        if (target.IsRetreating())
        {
            return false;
        }

        if (target.IsDisabled() && !attackStats.IsInfinite)
        {
            return false;
        }

        if (IsDamageIncreased(target, attackStats.IncreaseDamagePercent))
        {
            return false;
        }

        UnitAttacks targetAttacks = context.UnitStats.GetBattleUnitAttacks(state, target.Id);
        UnitAttackDefinitionId? alternativeAttackId = targetAttacks.Attack.AlternativeAttackId;

        if (alternativeAttackId is null)
        {
            return targetAttacks.HasAnyAttackType(UnitAttackType.Damage, UnitAttackType.DrainLife, UnitAttackType.DrainLifeOverflow);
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
