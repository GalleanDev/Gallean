using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitCuredEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);

        ImmutableArray<BattleAbstractStatusEffect>.Builder builder = ImmutableArray.CreateBuilder<BattleAbstractStatusEffect>();

        foreach (BattleAbstractStatusEffect effect in unit.StatusEffects)
        {
            if (IsRetained(effect))
            {
                builder.Add(effect);
            }
        }

        builder.Add(new BattleCureStatusEffect());

        return state.WithUnit(unit with { StatusEffects = builder.ToImmutable() });

        static bool IsRetained(BattleAbstractStatusEffect effect)
        {
            if (effect is BattleCureStatusEffect)
            {
                return false;
            }

            return !effect.IsCurable();
        }
    }
}
