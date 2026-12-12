using Gallean.Common;

namespace Gallean.Engine;

internal sealed partial class WorldAiPathfinding(IEngineContext context)
{
    public WorldPathMap? GetPathMap(WorldState state, WorldStack stack, bool avoidBattles)
    {
        WorldPlan plan = WorldPlan.For(state);
        WorldPlayer player = state.Players[stack.OwnerId];
        ImmutableBitmap? fogOfWar = stack.Order.Accept(WorldAiFogOfWarVisitor.Instance, player);
        WorldMovementCalculator.MovementProfile profile = GetMovementProfile(stack);
        ImmutableBitmap? interceptingCells;

        if (avoidBattles)
        {
            interceptingCells = plan.GetInterceptingCells(stack, profile, context.Definitions);
        }
        else
        {
            interceptingCells = null;
        }

        return plan.GetPathMap(stack.Position, fogOfWar, profile, interceptingCells, context.Globals);
    }

    public WorldPosition? FindMoveTowardCell(
        WorldState state,
        WorldStack stack,
        WorldPathMap pathMap,
        WorldPosition target,
        bool avoidBattles)
    {
        WorldMovementLimit movementLimit = new(
            stack.MovementPoints,
            context.UnitStats.GetWorldStackStats(stack).MaxMovementPoints,
            TurnLimit: 1);

        if (!pathMap.TryGetPath(target, movementLimit, out WorldPath? path))
        {
            return null;
        }

        for (int count = path.Segments.Length; count >= 1; count--)
        {
            WorldPosition candidate = path.Positions[count - 1];

            WorldCommandResult commandResult = new WorldAiMoveStackCommand(stack.Id, candidate, avoidBattles).Execute(state, context);
            if (!commandResult.Failed)
            {
                PathTraversalCalculator.TraversalInfo traversal = GetTraversalInfo(state, stack, path.Truncate(count));

                if (CanEndMove(traversal.Encounter, target))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    public PathTraversalCalculator.TraversalInfo GetTraversalInfo(WorldState state, WorldStack stack, WorldPath path)
    {
        return PathTraversalCalculator.Calculate(state, stack, path, GetMovementProfile(stack), context);
    }

    public IReadOnlyList<TargetPath> GetTargetPaths(
        WorldState state,
        WorldStack stack,
        WorldPathMap pathMap,
        IEnumerable<WorldAiTarget> targets)
    {
        StackStats stackStats = context.UnitStats.GetWorldStackStats(stack);
        WorldMovementLimit movementLimit = new(stack.MovementPoints, stackStats.MaxMovementPoints, TurnLimit: int.MaxValue);
        List<TargetPath> result = [];

        foreach (WorldAiTarget target in targets)
        {
            WorldPosition? position = target.Accept(WorldAiTargetPositionVisitor.Instance, state);

            if (position is not null && pathMap.TryGetPath(position.Value, movementLimit, out WorldPath? path))
            {
                result.Add(new TargetPath(target, position.Value, path));
            }
        }

        return result;
    }

    private static bool CanEndMove(PathTraversalCalculator.Encounter? encounter, WorldPosition target)
    {
        return encounter switch
        {
            null => true,
            PathTraversalCalculator.Encounter.Bag => true,
            PathTraversalCalculator.Encounter.Thief => encounter.Position == target,
            PathTraversalCalculator.Encounter.Site => true,
            PathTraversalCalculator.Encounter.Rod => true,
            PathTraversalCalculator.Encounter.Battle => false
        };
    }

    private WorldMovementCalculator.MovementProfile GetMovementProfile(WorldStack stack)
    {
        return WorldMovementCalculator.GetMovementProfile(stack, context.Definitions);
    }
}
