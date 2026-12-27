using Gallean.Common;
using CommandResult = Gallean.Engine.ICommandResult<Gallean.Engine.BattleCommandError, Gallean.Engine.BattleEvent, Gallean.Engine.Contracts.BattleState>;

namespace Gallean.Engine;

public sealed record BattlePreviewCommand(IBattleCommand<Empty> Command) : IBattleCommand<BattleState>
{
    public CommandResult Execute(BattleState state, IEngineContext context)
    {
        EngineContext previewContext = new(new MinRandomProvider(), context.Definitions, context.UnitStats, context.Scenario, context.Globals);
        BattleEngine engine = new(previewContext, state, NullBattleUnitUpgradeResolver.Instance);
        BattleState? previewState = null;

        using IDisposable subscription = engine.Events.Subscribe(step =>
        {
            if (previewState is null && step.Event is BattleUnitTurnEndingEvent)
            {
                previewState = step.OldState;
            }
        });

        BattleCommandResult commandResult = engine.DispatchCommand(Command);

        if (commandResult.Failed)
        {
            return CommandResult.Fail(commandResult.Error.Value);
        }

        return CommandResult.Success(previewState ?? engine.State, []);
    }
}
