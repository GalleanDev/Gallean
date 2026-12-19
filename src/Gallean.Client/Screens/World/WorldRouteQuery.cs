using Gallean.Engine;

namespace Gallean.Client;

// Each screen keeps just the last successful path and reach query. The command
// records include the stack, destination (for paths) and battle avoidance.
internal sealed class WorldRouteQuery<TResult>
{
    private (WorldState State, IWorldCommand<TResult> Command, ICommandResult<WorldCommandError, WorldEvent, TResult> Result)? last;

    public ICommandResult<WorldCommandError, WorldEvent, TResult> Execute(
        WorldModel world, WorldState snapshot, IWorldCommand<TResult> command)
    {
        bool isCurrent = ReferenceEquals(snapshot, world.State);

        if (isCurrent && last is { } cached && ReferenceEquals(snapshot, cached.State) && command.Equals(cached.Command))
        {
            return cached.Result;
        }

        last = null;
        ICommandResult<WorldCommandError, WorldEvent, TResult> result = world.DryRunCommand(command);

        if (isCurrent && !result.Failed && result.Data is not null && ReferenceEquals(snapshot, world.State))
        {
            last = (snapshot, command, result);
        }

        return result;
    }
}
