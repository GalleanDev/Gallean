using System.Collections.Immutable;
using Gallean.Common;
using CommandResult = Gallean.Engine.ICommandResult<Gallean.Engine.WorldCommandError, Gallean.Engine.WorldEvent, Gallean.Engine.WorldGetRodInfoCommand.Result>;

namespace Gallean.Engine;

public sealed record WorldGetRodInfoCommand(WorldStackId StackId) : IWorldCommand<WorldGetRodInfoCommand.Result>
{
    public sealed record Result(
        WorldResourceSet Cost,
        WorldCommandError? PlantError,
        ImmutableArray<WorldPosition> PlantPositions,
        ImmutableArray<WorldPosition> RemovePositions)
    {
        public bool Equals(Result? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Cost == other.Cost &&
                   PlantError == other.PlantError &&
                   PlantPositions.SequenceEqual(other.PlantPositions) &&
                   RemovePositions.SequenceEqual(other.RemovePositions);
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.Add(Cost);
            hash.Add(PlantError);
            hash.AddSequence(PlantPositions);
            hash.AddSequence(RemovePositions);

            return hash.ToHashCode();
        }
    }

    public CommandResult Execute(WorldState state, IEngineContext context)
    {
        if (!WorldCommandHelpers.TryGetCurrentPlayerStack(state, StackId, out WorldStack? stack))
        {
            return CommandResult.Fail(WorldCommandError.StackNotFound);
        }

        ImmutableArray<WorldPosition>.Builder plantPositions = ImmutableArray.CreateBuilder<WorldPosition>();
        int range = context.Globals.RodPlantRange;

        for (int y = stack.Position.Y - range; y <= stack.Position.Y + range; y++)
        {
            for (int x = stack.Position.X - range; x <= stack.Position.X + range; x++)
            {
                WorldPosition position = new(x, y);
                WorldCreateRodCommand createCommand = new(StackId, position);
                WorldCommandResult createResult = createCommand.Execute(state, context);

                if (createResult.Error is null)
                {
                    plantPositions.Add(position);
                }
            }
        }

        WorldPlan plan = WorldPlan.For(state);
        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, context.Definitions);
        WorldPlayer player = state.Players[stack.OwnerId];
        WorldCommandError? plantError;

        if (ResourceSetCalculator.CanAfford(player.Resources, context.Globals.RodCost))
        {
            plantError = null;
        }
        else
        {
            plantError = WorldCommandError.InsufficientResources;
        }

        if (profile.IsRodPlanter && !profile.IsLeaderDead && plantError is null)
        {
            ImmutableBitmap interceptingCells = plan.GetInterceptingCells(stack, profile, context.Definitions);
            WorldPathMap? pathMap = plan.GetPathMap(stack.Position, player.FogOfWar, profile, interceptingCells, avoidBattles: true, context.Globals);

            if (pathMap is not null)
            {
                foreach (WorldPosition position in pathMap.GetReachablePositions(stack.MovementPoints))
                {
                    if (stack.Position.GetDistance(position) > range && RodCalculator.CanPlant(state, stack.OwnerId, position, context.Globals))
                    {
                        plantPositions.Add(position);
                    }
                }
            }
        }

        ImmutableArray<WorldPosition>.Builder removePositions = ImmutableArray.CreateBuilder<WorldPosition>();

        foreach (WorldRod rod in state.Rods.Values)
        {
            WorldRemoveRodCommand removeCommand = new(StackId, rod.Position);
            WorldCommandResult removeResult = removeCommand.Execute(state, context);

            if (removeResult.Error is null)
            {
                removePositions.Add(rod.Position);
            }
        }

        return CommandResult.Success(
            new Result(context.Globals.RodCost, plantError, plantPositions.ToImmutable(), removePositions.ToImmutable()),
            []);
    }
}
