using Gallean.Common;
using CommandResult = Gallean.Engine.ICommandResult<Gallean.Engine.WorldCommandError, Gallean.Engine.WorldEvent, Gallean.Engine.WorldGetPathCommand.Result>;

namespace Gallean.Engine;

public sealed partial record WorldGetPathCommand(
    WorldStackId StackId,
    WorldPosition TargetPosition,
    bool AvoidBattles) : IWorldCommand<WorldGetPathCommand.Result>
{
    public sealed record Result(WorldPath Path, WorldPath Remainder, WorldPathEncounter? Encounter);

    public CommandResult Execute(WorldState state, IEngineContext context)
    {
        if (!WorldCommandHelpers.TryGetCurrentPlayerStack(state, StackId, out WorldStack? stack))
        {
            return CommandResult.Fail(WorldCommandError.StackNotFound);
        }

        if (!state.Map.IsValidPosition(TargetPosition))
        {
            return CommandResult.Fail(WorldCommandError.TargetOutOfBounds);
        }

        WorldPlan plan = WorldPlan.For(state);
        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, context.Definitions);
        StackStats stackStats = context.UnitStats.GetWorldStackStats(stack);
        WorldMovementLimit limit = new(stack.MovementPoints, stackStats.MaxMovementPoints, TurnLimit: int.MaxValue);

        WorldPlayer player = state.Players[stack.OwnerId];
        ImmutableBitmap? interceptingCells;

        if (AvoidBattles)
        {
            interceptingCells = plan.GetInterceptingCells(stack, profile, context.Definitions);
        }
        else
        {
            interceptingCells = null;
        }

        WorldPath? path = plan.GetPath(stack.Position, TargetPosition, player.FogOfWar, profile, limit, interceptingCells, context.Globals);
        if (path is null)
        {
            return CommandResult.Fail(WorldCommandError.PathNotFound);
        }

        PathTraversalCalculator.TraversalInfo traversal = PathTraversalCalculator.Calculate(state, stack, path, profile, context);
        WorldPathEncounter? encounter;

        if (traversal.Encounter is null)
        {
            encounter = GetTargetEncounter(state, stack, traversal.Path, plan, profile, context);
        }
        else
        {
            encounter = traversal.Encounter.Accept(EncounterVisitor.Instance, new EncounterVisitor.Context(state, stack, profile, context));
        }

        WorldPath remainder = GetRemainder(traversal, encounter, stack, stackStats, context);

        return CommandResult.Success(new Result(traversal.Path, remainder, encounter), []);
    }

    private WorldPath GetRemainder(
        PathTraversalCalculator.TraversalInfo traversal,
        WorldPathEncounter? encounter,
        WorldStack stack,
        StackStats stackStats,
        IEngineContext context)
    {
        int movementPoints = Math.Max(0, stack.MovementPoints - traversal.Path.Cost);

        if (encounter is WorldPathEncounter.Rod)
        {
            return WithFinalStep(traversal.Remainder, movementPoints);
        }
        else if (encounter is WorldPathEncounter.Bag)
        {
            return WithFinalStep(traversal.Remainder, 0);
        }
        else if (encounter == new WorldPathEncounter.Battle(TargetPosition))
        {
            int actionCost = WorldMovementCalculator.GetActionCost(stackStats, context.Globals);

            return WithFinalStep(traversal.Remainder, Math.Min(actionCost, movementPoints));
        }
        else
        {
            return traversal.Remainder;
        }

        static WorldPath WithFinalStep(WorldPath path, int cost)
        {
            int index = path.Segments.Length - 1;
            WorldPathSegment step = path.Segments[index];

            return new WorldPath(path.Segments.SetItem(index, step with { Cost = cost }));
        }
    }

    private WorldPathEncounter? GetTargetEncounter(
        WorldState state,
        WorldStack stack,
        WorldPath path,
        WorldPlan plan,
        WorldMovementCalculator.MovementProfile profile,
        IEngineContext context)
    {
        WorldSite? site = plan.GetSiteAt(TargetPosition);

        if (profile.IsThief &&
            path.Segments is [.., { } endStep] &&
            path.Cost - endStep.Cost < stack.MovementPoints &&
            ThiefCalculator.ResolveTarget(state, context, stack.OwnerId, TargetPosition) is not null)
        {
            return new WorldPathEncounter.Thief(TargetPosition);
        }
        else if (site is not null && !profile.IsThief)
        {
            return new WorldPathEncounter.Site(site.Id);
        }
        else
        {
            return null;
        }
    }
}
