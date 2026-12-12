using System.Diagnostics.CodeAnalysis;
using Gallean.Common;

namespace Gallean.Engine;

internal static partial class BattleItemCalculator
{
    public sealed record ItemInfo(
        IReadOnlyList<BattleAttackTarget> Targets,
        IReadOnlyList<BattleEvent> Events,
        BattleCommandError? Error)
    {
        [MemberNotNullWhen(true, nameof(Error))]
        public bool Failed => Error is not null;

        public static ItemInfo Fail(BattleCommandError error)
        {
            return new ItemInfo([], [], error);
        }
    }

    public sealed record UseInfo(BattleAttackTarget Target, ItemInfo Info);

    public sealed record SlotInfo(LeaderEquipmentSlot Slot, IReadOnlyList<UseInfo> Uses);

    public sealed record UserInfo(IReadOnlyList<SlotInfo> Slots, BattleCommandError? Error)
    {
        [MemberNotNullWhen(true, nameof(Error))]
        public bool Failed => Error is not null;

        public static UserInfo Fail(BattleCommandError error)
        {
            return new UserInfo([], error);
        }
    }

    public static UserInfo GetUserInfo(BattleState state, IEngineContext context, BattleUnitId unitId)
    {
        BattleUnit unit = state.GetUnit(unitId);

        if (!IsStackLeader(unit, context.Definitions))
        {
            return UserInfo.Fail(BattleCommandError.ItemUserNotLeader);
        }

        if (IsBlockedByTransform(unit, context.Globals))
        {
            return UserInfo.Fail(BattleCommandError.ItemUserTransformed);
        }

        List<SlotInfo> slots = [];

        foreach (BattleItem item in state.Items)
        {
            if (item.Side == unit.Side && !item.Used)
            {
                List<UseInfo> uses = [];

                foreach (BattleAttackTarget target in EnumerateAttackTargets(state))
                {
                    uses.Add(new UseInfo(target, GetUserItemInfo(state, context, unit, item.Slot, target)));
                }

                slots.Add(new SlotInfo(item.Slot, uses));
            }
        }

        return new UserInfo(slots, null);
    }

    public static ItemInfo GetItemInfo(
        BattleState state,
        IEngineContext context,
        BattleUnitId unitId,
        LeaderEquipmentSlot slot,
        BattleAttackTarget target)
    {
        BattleUnit unit = state.GetUnit(unitId);

        if (!IsStackLeader(unit, context.Definitions))
        {
            return ItemInfo.Fail(BattleCommandError.ItemUserNotLeader);
        }

        if (IsBlockedByTransform(unit, context.Globals))
        {
            return ItemInfo.Fail(BattleCommandError.ItemUserTransformed);
        }

        return GetUserItemInfo(state, context, unit, slot, target);
    }

    private static ItemInfo GetUserItemInfo(
        BattleState state,
        IEngineContext context,
        BattleUnit unit,
        LeaderEquipmentSlot slot,
        BattleAttackTarget target)
    {
        if (!IsAvailableInTurn(state.CurrentUnitTurn.Type))
        {
            return ItemInfo.Fail(BattleCommandError.ActionNotAvailable);
        }

        if (!TryGetItem(state, unit.Side, slot, out BattleItem? item))
        {
            return ItemInfo.Fail(BattleCommandError.ItemNotEquipped);
        }

        if (item.Used)
        {
            return ItemInfo.Fail(BattleCommandError.ItemNotEquipped);
        }

        ItemDefinition itemDefinition = context.Definitions.GetItem(item.ItemId);

        if (!HasRequiredAbility(state, context, unit.Id, itemDefinition))
        {
            return ItemInfo.Fail(BattleCommandError.MissingLeaderAbility);
        }

        if (itemDefinition.Effect is null)
        {
            return ItemInfo.Fail(BattleCommandError.ItemNotUsable);
        }

        if (!IsAvailableInRound(state.CurrentRound.Type, itemDefinition.Effect, context.Definitions))
        {
            return ItemInfo.Fail(BattleCommandError.ItemNotUsable);
        }

        BattleItemResolver.Context resolveContext = new(state, context, unit, target);
        ItemInfo effectInfo = itemDefinition.Effect.Accept(BattleItemResolver.Instance, resolveContext);

        if (effectInfo.Failed)
        {
            return effectInfo;
        }

        BattleItemUsedEvent usedEvent = new(unit.Side, slot, item.ItemId, unit.Id, target);

        if (EndsTurn(itemDefinition.Effect, context.Definitions))
        {
            return new ItemInfo(effectInfo.Targets, [usedEvent, .. effectInfo.Events, new BattleUnitTurnEndingEvent(unit.Id)], null);
        }
        else
        {
            return new ItemInfo(effectInfo.Targets, [usedEvent, .. effectInfo.Events], null);
        }
    }

    private static bool IsStackLeader(BattleUnit unit, IGameDefinitionProvider definitions)
    {
        if (unit.SummonerId is not null)
        {
            return false;
        }

        BattleTransformStatusEffect? transform = BattleTransformationCalculator.GetTransformEffect(unit);
        UnitDefinitionId definitionId;

        if (transform is null)
        {
            definitionId = unit.DefinitionId;
        }
        else
        {
            definitionId = transform.RestoreDefinitionId;
        }

        UnitDefinition definition = definitions.GetUnit(definitionId);

        return definition.Leadership is > 0;
    }

    private static bool IsBlockedByTransform(BattleUnit unit, GlobalVariables globals)
    {
        BattleTransformStatusEffect? transform = BattleTransformationCalculator.GetTransformEffect(unit);

        return transform is not null && !globals.BattleItemAllowedTransformTypes.Contains(transform.Type);
    }

    private static bool TryGetItem(BattleState state, BattleSide side, LeaderEquipmentSlot slot, [NotNullWhen(true)] out BattleItem? result)
    {
        foreach (BattleItem item in state.Items)
        {
            if (item.Side == side && item.Slot == slot)
            {
                result = item;
                return true;
            }
        }

        result = null;
        return false;
    }

    private static bool HasRequiredAbility(BattleState state, IEngineContext context, BattleUnitId unitId, ItemDefinition itemDefinition)
    {
        LeaderAbility? requiredAbility = LeaderEquipmentCalculator.GetRequiredAbility(itemDefinition.Category);

        if (requiredAbility is not null)
        {
            BattleState restoredState = BattleTransformationCalculator.Restore(state, context, unitId);
            LeaderAbility abilities = context.UnitStats.GetBattleUnitAbilities(restoredState, unitId);
            return abilities.HasFlag(requiredAbility.Value);
        }
        else
        {
            return true;
        }
    }

    private static bool IsAvailableInTurn(BattleUnitTurnType type)
    {
        return type switch
        {
            BattleUnitTurnType.Normal => true,
            BattleUnitTurnType.SecondAttack => false,
            BattleUnitTurnType.GrantedAttack => true,
            BattleUnitTurnType.Resumed => true,
            BattleUnitTurnType.Doppelganger => true
        };
    }

    private static bool IsAvailableInRound(BattleRoundType type, ItemEffect effect, IGameDefinitionProvider definitions)
    {
        return type switch
        {
            BattleRoundType.Opening => true,
            BattleRoundType.Normal => true,
            BattleRoundType.Recovery => effect.Accept(RecoveryEffectVisitor.Instance, definitions)
        };
    }

    private static bool EndsTurn(ItemEffect effect, IGameDefinitionProvider definitions)
    {
        return effect switch
        {
            HealItemEffect => true,
            AttackItemEffect attackEffect => AttackEndsTurn(attackEffect, definitions),
            ReviveItemEffect => true,
            TemporaryBoostItemEffect => true,
            PermanentBoostItemEffect => true,
            SpellItemEffect => true
        };
    }

    private static bool AttackEndsTurn(AttackItemEffect effect, IGameDefinitionProvider definitions)
    {
        UnitAttackDefinition attack = definitions.GetAttack(effect.AttackId);
        IBattleAttackResolver resolver = BattleAttackResolverFactory.Create(attack.Type);

        return resolver.EndsTurn;
    }

    private static IEnumerable<BattleAttackTarget> EnumerateAttackTargets(BattleState state)
    {
        foreach (BattleUnitId id in state.GetAllUnitIds())
        {
            yield return new BattleAttackUnitTarget(id);
        }

        foreach (BattleSide side in Enum.GetValues<BattleSide>())
        {
            foreach (GridPosition position in GridPosition.All)
            {
                yield return new BattleAttackTileTarget(side, position);
            }
        }
    }
}
