using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Gallean.Common;

namespace Gallean.Engine;

internal static partial class BattleAttackCalculator
{
    public sealed record AttackInfo(
        ImmutableArray<UnitAttackDefinition> Attacks,
        IReadOnlyList<BattleAttackTarget> Targets,
        IReadOnlyList<BattleEvent> Events,
        BattleCommandError? Error)
    {
        [MemberNotNullWhen(true, nameof(Error))]
        public bool Failed => Error is not null;

        public static AttackInfo Fail(BattleCommandError error)
        {
            return new AttackInfo([], [], [], error);
        }
    }

    private sealed record TargetInfo(IReadOnlyList<BattleAttackTarget> Targets, BattleCommandError? Error)
    {
        [MemberNotNullWhen(true, nameof(Error))]
        public bool Failed => Error is not null;

        public static TargetInfo Fail(BattleCommandError error)
        {
            return new TargetInfo([], error);
        }
    }

    public static AttackInfo GetUnitAttackInfo(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleAttackTarget target)
    {
        BattleUnit attacker = state.GetUnit(attackerId);

        if (!attacker.IsActive())
        {
            return AttackInfo.Fail(BattleCommandError.AttackerDead);
        }

        if (!IsAvailableInTurn(state.CurrentUnitTurn.Type))
        {
            return AttackInfo.Fail(BattleCommandError.ActionNotAvailable);
        }

        BattleUnitId? targetUnitId = target.GetUnitId();
        if (targetUnitId is not null && state.TryGetUnit(targetUnitId.Value) is null)
        {
            return AttackInfo.Fail(BattleCommandError.TargetNotInBattle);
        }

        UnitAttacks attackerAttacks = context.UnitStats.GetBattleUnitAttacks(state, attackerId);
        UnitAttackDefinition attack = attackerAttacks.Attack;
        UnitAttackDefinition? alternativeAttack = GetAlternativeAttack(context, attack);
        ImmutableArray<UnitAttackDefinition> attacks = GetAttacks(state, context, attacker, attackerAttacks, attack);
        AttackInfo info = GetAttackInfo(state, context, attackerId, target, attacks);

        if (info.Error is null)
        {
            return info;
        }

        if (alternativeAttack is not null && CanUseAlternativeAttack(state, context, attackerId, attack))
        {
            ImmutableArray<UnitAttackDefinition> alternativeAttacks = GetAttacks(state, context, attacker, attackerAttacks, alternativeAttack);
            AttackInfo alternativeInfo = GetAttackInfo(state, context, attackerId, target, alternativeAttacks);

            if (alternativeInfo.Error is null)
            {
                return alternativeInfo;
            }
        }

        return info;
    }

    public static AttackInfo GetAttackInfo(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleAttackTarget target,
        UnitAttackDefinition attack)
    {
        return GetAttackInfo(state, context, attackerId, target, [attack]);
    }

    private static AttackInfo GetAttackInfo(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleAttackTarget target,
        ImmutableArray<UnitAttackDefinition> attacks)
    {
        UnitAttackDefinition attack = attacks[0];
        UnitAttackStats attackStats = context.UnitStats.GetBattleAttackStats(state, attackerId, attack);
        TargetInfo targets = GetTargetInfo(state, context, attackerId, target, attack, attackStats);

        if (targets.Failed)
        {
            return AttackInfo.Fail(targets.Error.Value);
        }

        if (attack.Type.GetInfo().TargetType == UnitAttackTargetType.Tile)
        {
            IBattleAttackResolver resolver = BattleAttackResolverFactory.Create(attack.Type);
            BattleAttackResult attackResult = resolver.Resolve(state, context, attackerId, target, attack, attackStats);

            if (attackResult.Failed)
            {
                return AttackInfo.Fail(attackResult.Error.Value);
            }

            return new AttackInfo(attacks, targets.Targets, attackResult.Events, null);
        }
        else
        {
            ImmutableArray<UnitAttackDefinitionId> attackIds = [.. attacks.Select(definition => definition.Id)];
            BattleUnitId[] targetIds = RollTargetIds(state, context, attackerId, target, attack, attackStats, targets);

            if (attackStats.Reach.Area is UnitAttackArea.All)
            {
                context.Random.Shuffle(targetIds);
            }

            BattleUnitAttackStepEvent step = new(attackerId, attackIds, [.. targetIds], 0, [], 0);

            if (attackStats.Reach.Area is not UnitAttackArea.All)
            {
                BattleAttackResult stepResult = ResolveAttackStep(state, context, step);

                if (stepResult.Failed)
                {
                    return AttackInfo.Fail(stepResult.Error.Value);
                }
            }

            List<BattleEvent> events = [];

            if (targetIds.Length > 0)
            {
                events.Add(step);
            }

            return new AttackInfo(attacks, targets.Targets, events, null);
        }
    }

    private static TargetInfo GetTargetInfo(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleAttackTarget target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats)
    {
        UnitAttackTargetType targetType = attack.Type.GetInfo().TargetType;

        if (targetType == UnitAttackTargetType.Tile)
        {
            return new TargetInfo(SummonAttackResolver.Instance.GetTargets(state, attackerId, target, attackStats), null);
        }

        BattleUnit attacker = state.GetUnit(attackerId);
        TargetResolver.Context resolverContext = new(state, context, attacker, attack, attackStats);

        return TargetResolver.Resolve(target, resolverContext);
    }

    private static BattleUnitId[] RollTargetIds(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleAttackTarget target,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats,
        TargetInfo targets)
    {
        BattleUnitId[] hitIds = [.. targets.Targets.GetUnitIds()];
        BattleUnit attacker = state.GetUnit(attackerId);
        TargetResolver.Context resolverContext = new(state, context, attacker, attack, attackStats);
        ImmutableArray<BattleUnitId> rolledIds = TargetResolver.RollUnitIds(target, hitIds, resolverContext, context.Random);
        BattleUnitId[] targetIds = [.. hitIds, .. rolledIds];

        return TargetResolver.RollProtectorIds(targetIds, resolverContext, context.Random);
    }

    public static BattleAttackResult ResolveAttackStep(BattleState state, IEngineContext context, BattleUnitAttackStepEvent step)
    {
        BattleUnitId targetId = step.TargetIds[step.TargetIndex];
        ImmutableArray<BattleUnitId> nextTargetIds = step.NextTargetIds;
        UnitAttacks attackerAttacks = context.UnitStats.GetBattleUnitAttacks(state, step.AttackerId);
        UnitAttackDefinition attack = GetAttack(context, attackerAttacks, step.AttackIds[0]);
        UnitAttackStats attackStats = context.UnitStats.GetBattleAttackStats(state, step.AttackerId, attack);
        BattleUnit attacker = state.GetUnit(step.AttackerId);
        BattleAttackResult attackResult;

        if (state.TryGetUnit(targetId) is null)
        {
            attackResult = BattleAttackResult.Fail(BattleCommandError.TargetNotInBattle);
        }
        else
        {
            attackResult = ResolveAttack(
                state,
                context,
                step.AttackerId,
                targetId,
                attack,
                attackStats,
                step.AccuracyReduction,
                step.TargetIndex,
                step.TargetIds.Length);

            if (attackResult.Failed || attackResult.DidHit || attacker.EquipmentAttackIds.Contains(attack.Id))
            {
                nextTargetIds = nextTargetIds.Add(targetId);
            }
        }

        int accuracyReduction = step.AccuracyReduction + attackStats.AccuracyReductionPerTarget;
        int nextTargetIndex = step.TargetIndex + 1;
        ImmutableArray<UnitAttackDefinitionId> nextAttackIds = step.AttackIds[1..];
        BattleUnitAttackStepEvent? nextStep;

        if (nextTargetIndex < step.TargetIds.Length)
        {
            nextStep = step with { TargetIndex = nextTargetIndex, NextTargetIds = nextTargetIds, AccuracyReduction = accuracyReduction };
        }
        else if (!nextAttackIds.IsEmpty && !nextTargetIds.IsEmpty)
        {
            nextStep = new BattleUnitAttackStepEvent(step.AttackerId, nextAttackIds, nextTargetIds, 0, [], accuracyReduction);
        }
        else
        {
            nextStep = null;
        }

        if (nextStep is null)
        {
            return attackResult;
        }
        else if (attackResult.Failed)
        {
            BattleAttackResult nextResult = ResolveAttackStep(state, context, nextStep);

            if (nextResult.Failed)
            {
                return attackResult;
            }
            else
            {
                return nextResult;
            }
        }
        else
        {
            return attackResult with { Events = [.. attackResult.Events, nextStep] };
        }
    }

    private static BattleAttackResult ResolveAttack(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        BattleUnitId targetId,
        UnitAttackDefinition attack,
        UnitAttackStats attackStats,
        int accuracyReduction,
        int targetIndex,
        int targetCount)
    {
        IBattleAttackResolver resolver = BattleAttackResolverFactory.Create(attack.Type);

        BattleUnit attacker = state.GetUnit(attackerId);
        BattleSideModifiers sideModifiers = state.Modifiers.GetModifiers(attacker.Side);

        int accuracyBonus = context.Globals.AiAccuracyBonusType switch
        {
            AiAccuracyBonusType.Absolute => sideModifiers.AccuracyBonus,
            AiAccuracyBonusType.Percent => attackStats.Accuracy * sideModifiers.AccuracyBonus / 100
        };

        int accuracy = Math.Clamp(attackStats.Accuracy + accuracyBonus, 0, context.Globals.MaxAttackAccuracy);
        accuracy = Math.Max(0, accuracy - accuracyReduction);

        if (attacker.EquipmentAttackIds.Contains(attack.Id))
        {
            accuracy /= targetCount;
        }

        double damageShare = GetDamageShare(attackStats.DamageRatio, targetIndex, targetCount, context.Globals);
        UnitAttackStats rolledStats = attackStats with { Accuracy = accuracy, DamageShare = damageShare };

        return resolver.Resolve(state, context, attackerId, new BattleAttackUnitTarget(targetId), attack, rolledStats);
    }

    private static double GetDamageShare(UnitAttackDamageRatio ratio, int targetIndex, int targetCount, GlobalVariables globals)
    {
        return ratio switch
        {
            UnitAttackDamageRatio.Additional additional => GetAdditionalDamageShare(additional, targetIndex),
            UnitAttackDamageRatio.Repeat repeat => GetRepeatDamageShare(repeat, targetIndex),
            UnitAttackDamageRatio.Split => 1.0 / targetCount * globals.SplitDamageMultiplier
        };
    }

    private static double GetAdditionalDamageShare(UnitAttackDamageRatio.Additional ratio, int targetIndex)
    {
        if (targetIndex > 0)
        {
            return ratio.Percent / 100.0;
        }
        else
        {
            return 1.0;
        }
    }

    private static double GetRepeatDamageShare(UnitAttackDamageRatio.Repeat ratio, int targetIndex)
    {
        double share = 1.0;

        for (int index = 0; index < targetIndex; index++)
        {
            share *= ratio.Percent / 100.0;
        }

        return share;
    }

    private static UnitAttackDefinition GetAttack(IEngineContext context, UnitAttacks attackerAttacks, UnitAttackDefinitionId attackId)
    {
        if (attackerAttacks.Attack.Id == attackId)
        {
            return attackerAttacks.Attack;
        }
        else if (attackerAttacks.SecondaryAttack is not null && attackerAttacks.SecondaryAttack.Id == attackId)
        {
            return attackerAttacks.SecondaryAttack;
        }
        else
        {
            return context.Definitions.GetAttack(attackId);
        }
    }

    private static UnitAttackDefinition? GetAlternativeAttack(IEngineContext context, UnitAttackDefinition attack)
    {
        if (attack.AlternativeAttackId is { } alternativeAttackId)
        {
            return context.Definitions.GetAttack(alternativeAttackId);
        }
        else
        {
            return null;
        }
    }

    private static ImmutableArray<UnitAttackDefinition> GetAttacks(
        BattleState state,
        IEngineContext context,
        BattleUnit attacker,
        UnitAttacks attackerAttacks,
        UnitAttackDefinition attack)
    {
        UnitAttackTargetType targetType = attack.Type.GetInfo().TargetType;
        ImmutableArray<UnitAttackDefinition>.Builder attacks = ImmutableArray.CreateBuilder<UnitAttackDefinition>();

        attacks.Add(attack);

        if (attackerAttacks.SecondaryAttack is not null)
        {
            UnitAttackDefinition secondaryAttack = attackerAttacks.SecondaryAttack;
            UnitAttackDefinition alternativeAttack = GetAlternativeAttack(context, secondaryAttack) ?? secondaryAttack;

            if (alternativeAttack.Type.GetInfo().TargetType == targetType)
            {
                if (CanUseAlternativeAttack(state, context, attacker.Id, secondaryAttack))
                {
                    attacks.Add(alternativeAttack);
                }
                else
                {
                    attacks.Add(secondaryAttack);
                }
            }
        }

        foreach (UnitAttackDefinitionId equipmentAttackId in attacker.EquipmentAttackIds)
        {
            UnitAttackDefinition equipmentAttack = context.Definitions.GetAttack(equipmentAttackId);

            if (equipmentAttack.Type.GetInfo().TargetType == targetType)
            {
                attacks.Add(equipmentAttack);
            }
        }

        return attacks.ToImmutable();
    }

    private static bool CanUseAlternativeAttack(
        BattleState state,
        IEngineContext context,
        BattleUnitId attackerId,
        UnitAttackDefinition attack)
    {
        IBattleAttackResolver resolver = BattleAttackResolverFactory.Create(attack.Type);

        return resolver.CanUseAlternativeAttack(state, context, attackerId, attack);
    }

    private static bool IsAvailableInTurn(BattleUnitTurnType type)
    {
        return type switch
        {
            BattleUnitTurnType.Normal => true,
            BattleUnitTurnType.SecondAttack => true,
            BattleUnitTurnType.GrantedAttack => true,
            BattleUnitTurnType.Resumed => true,
            BattleUnitTurnType.Doppelganger => true
        };
    }
}
