using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed class BattleAiTargetProvider(IEngineContext context)
{
    private readonly IEngineContext engineContext =
        new EngineContext(new FixedRandomProvider(), context.Definitions, context.UnitStats, context.Scenario, context.Globals);

    public IReadOnlyList<(BattleAttackTarget Target, ImmutableArray<UnitAttackDefinition> Attacks)> GetUnitTargets(BattleState state, BattleUnit unit)
    {
        List<(BattleAttackTarget Target, ImmutableArray<UnitAttackDefinition> Attacks)> targets = [];

        foreach (BattleUnitId id in state.GetAllUnitIds())
        {
            BattleAttackUnitTarget target = new(id);
            BattleAttackCalculator.AttackInfo info = BattleAttackCalculator.GetUnitAttackInfo(state, engineContext, unit.Id, target);

            if (!info.Failed)
            {
                targets.Add((target, info.Attacks));
            }
        }

        foreach (GridPosition position in GridPosition.All)
        {
            BattleAttackTileTarget target = new(unit.Side, position);
            BattleAttackCalculator.AttackInfo info = BattleAttackCalculator.GetUnitAttackInfo(state, engineContext, unit.Id, target);

            if (!info.Failed)
            {
                targets.Add((target, info.Attacks));
            }
        }

        return targets;
    }

    public bool HasUnitTarget(BattleState state, BattleUnit unit, BattleUnitId targetId)
    {
        BattleAttackUnitTarget target = new(targetId);
        BattleAttackCalculator.AttackInfo info = BattleAttackCalculator.GetUnitAttackInfo(state, engineContext, unit.Id, target);

        return !info.Failed;
    }

    public IReadOnlyList<(BattleAttackTarget Target, BattleItem Item)> GetItemTargets(BattleState state, BattleUnit unit)
    {
        List<(BattleAttackTarget Target, BattleItem Item)> targets = [];

        foreach (BattleItem item in state.Items)
        {
            if (item.Side == unit.Side)
            {
                foreach (BattleUnitId id in state.GetAllUnitIds())
                {
                    BattleAttackUnitTarget target = new(id);
                    BattleItemCalculator.ItemInfo info = BattleItemCalculator.GetItemInfo(state, engineContext, unit.Id, item.Slot, target);

                    if (!info.Failed)
                    {
                        targets.Add((target, item));
                    }
                }

                foreach (GridPosition position in GridPosition.All)
                {
                    BattleAttackTileTarget target = new(unit.Side, position);
                    BattleItemCalculator.ItemInfo info = BattleItemCalculator.GetItemInfo(state, engineContext, unit.Id, item.Slot, target);

                    if (!info.Failed)
                    {
                        targets.Add((target, item));
                    }
                }
            }
        }

        return targets;
    }
}
