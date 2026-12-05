using Gallean.Common;

namespace Gallean.Engine;

public sealed record WorldCancelThiefActionCommand(WorldStackId StackId) : IWorldCommand<Empty>
{
    public WorldCommandResult Execute(WorldState state, IEngineContext context)
    {
        if (!WorldCommandHelpers.TryGetCurrentPlayerStack(state, StackId, out WorldStack? stack))
        {
            return WorldCommandResult.Fail(WorldCommandError.StackNotFound);
        }

        if (!ThiefCalculator.IsThief(stack, context.Definitions))
        {
            return WorldCommandResult.Fail(WorldCommandError.ThiefLeaderRequired);
        }

        StackStats stackStats = context.UnitStats.GetWorldStackStats(stack);
        int actionCost = WorldMovementCalculator.GetActionCost(stackStats, context.Globals);
        int movementPoints = Math.Max(0, stack.MovementPoints - actionCost);

        return WorldCommandResult.Success(Empty.Value, [new WorldStackMovementConsumedEvent(stack.Id, movementPoints)]);
    }
}
