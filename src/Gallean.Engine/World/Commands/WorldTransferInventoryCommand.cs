using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public sealed record WorldTransferInventoryCommand(
    WorldUnitGroup Source,
    WorldUnitGroup Target) : IWorldCommand<Empty>
{
    public WorldCommandResult Execute(WorldState state, IEngineContext context)
    {
        if (!InventoryTransferCalculator.TryTransferInventory(
            state,
            Source,
            Target,
            out ImmutableArray<WorldItem> items,
            out WorldCommandError? error))
        {
            return WorldCommandResult.Fail(error.Value);
        }

        return WorldCommandResult.Success(
            Empty.Value,
            [new WorldInventoryTransferredEvent(Source, Target, new WorldInventory(items))]);
    }
}
