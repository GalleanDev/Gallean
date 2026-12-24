using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public sealed record BattleRetreatCommand(BattleUnitId UnitId) : IBattleCommand<Empty>
{
    public BattleCommandResult Execute(BattleState state, IEngineContext context)
    {
        if (UnitId != state.CurrentUnitId)
        {
            return BattleCommandResult.Fail(BattleCommandError.NotUnitTurn);
        }

        BattleUnit unit = state.GetUnit(UnitId);
        BattleSideModifiers sideModifiers = state.Modifiers.GetModifiers(unit.Side);

        if (!sideModifiers.CanRetreat)
        {
            return BattleCommandResult.Fail(BattleCommandError.UnitRetreatNotAllowed);
        }

        if (unit.SummonerId is not null)
        {
            return BattleCommandResult.Fail(BattleCommandError.UnitRetreatNotAllowed);
        }

        if (!IsAvailableInRound(state.CurrentRound.Type))
        {
            return BattleCommandResult.Fail(BattleCommandError.ActionNotAvailable);
        }

        if (!IsAvailableInTurn(state.CurrentUnitTurn.Type))
        {
            return BattleCommandResult.Fail(BattleCommandError.ActionNotAvailable);
        }

        if (unit.IsRetreating())
        {
            return BattleCommandResult.Fail(BattleCommandError.UnitAlreadyRetreating);
        }

        if (HasFastRetreat(state, unit, context))
        {
            return BattleCommandResult.Success(
                Empty.Value,
                [new BattleUnitRetreatedEvent(UnitId), new BattleUnitTurnEndingEvent(UnitId)]);
        }
        else
        {
            int remainingTurns = context.Globals.RetreatDurationTurns;

            if (state.WaitingQueue.Any(turn => turn.UnitId == UnitId))
            {
                remainingTurns += 1;
            }

            return BattleCommandResult.Success(
                Empty.Value,
                [new BattleUnitRetreatingEvent(UnitId, remainingTurns), new BattleUnitTurnEndingEvent(UnitId)]);
        }
    }

    private static bool IsAvailableInRound(BattleRoundType type)
    {
        return type switch
        {
            BattleRoundType.Opening => true,
            BattleRoundType.Normal => true,
            BattleRoundType.Recovery => false
        };
    }

    private static bool IsAvailableInTurn(BattleUnitTurnType type)
    {
        return type switch
        {
            BattleUnitTurnType.Normal => true,
            BattleUnitTurnType.SecondAttack => false,
            BattleUnitTurnType.GrantedAttack => true,
            BattleUnitTurnType.Resumed => true,
            BattleUnitTurnType.Doppelganger => false
        };
    }

    private static bool HasFastRetreat(BattleState state, BattleUnit unit, IEngineContext context)
    {
        UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(unit.Modifiers, definition, unit.Level, context.Definitions);

        bool isGranted = false;
        foreach (UnitModifierEffects modifierEffects in effects)
        {
            if (modifierEffects.FastRetreat)
            {
                isGranted = true;
            }
        }

        int aliveCount = 0;
        foreach ((BattleUnit groupUnit, _) in state.GetGrid(unit.Side).GetUnits())
        {
            if (groupUnit.IsAlive)
            {
                aliveCount += 1;
            }
        }

        if (!isGranted)
        {
            return false;
        }
        else if (context.Globals.AllowSingleUnitFastRetreat)
        {
            return true;
        }
        else if (definition.LeaderCategory == UnitLeaderCategory.Thief)
        {
            return true;
        }
        else
        {
            return aliveCount > 1;
        }
    }
}
