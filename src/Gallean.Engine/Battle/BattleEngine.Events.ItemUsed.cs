using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleItemUsedEvent ev, BattleState state)
    {
        ImmutableArray<BattleItem>.Builder items = state.Items.ToBuilder();

        for (int index = 0; index < items.Count; index++)
        {
            BattleItem item = items[index];

            if (item.Side == ev.Side && item.Slot == ev.Slot)
            {
                items[index] = item with { Used = true };
            }
        }

        state = state with { Items = items.ToImmutable() };

        ItemDefinition itemDefinition = Context.Definitions.GetItem(ev.ItemId);

        if (itemDefinition.Effect is AttackItemEffect effect)
        {
            UnitAttackDefinition attack = Context.Definitions.GetAttack(effect.AttackId);
            IBattleAttackResolver resolver = BattleAttackResolverFactory.Create(attack.Type);

            if (resolver.EndsTurn)
            {
                return SpendAttack(state, ev.UnitId);
            }
            else
            {
                return state;
            }
        }
        else
        {
            return SpendAttack(state, ev.UnitId);
        }
    }
}
