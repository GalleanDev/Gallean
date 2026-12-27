using Gallean.Common;

namespace Gallean.Engine;

internal sealed class DamageAttackResolver : BattleAbstractAttackResolver, IStaticInstance<DamageAttackResolver>
{
    protected override (int Damage, int CriticalDamage) GetHitDamage(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnitId targetId,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        return DamageCalculator.GetAttackDamage(state, context, attackerId, targetId, attackStats);
    }

    protected override IReadOnlyList<BattleEvent> OnHit(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnitId targetId,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        return [];
    }
}
