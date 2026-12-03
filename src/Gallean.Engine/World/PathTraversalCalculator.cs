namespace Gallean.Engine;

internal static partial class PathTraversalCalculator
{
    public sealed record TraversalInfo(WorldPath Path, WorldPath Remainder, Encounter? Encounter);

    public static TraversalInfo Calculate(
        WorldState state,
        WorldStack stack,
        WorldPath path,
        WorldMovementCalculator.MovementProfile profile,
        IEngineContext context)
    {
        IGameDefinitionProvider definitions = context.Definitions;
        WorldPlan plan = WorldPlan.For(state);
        int approachCost = 0;

        for (int i = 0; i < path.Positions.Length; i++)
        {
            WorldPosition position = path.Positions[i];
            bool canBegin = approachCost < stack.MovementPoints;

            WorldBag? traverseBag = plan.GetBagAt(position);
            if (traverseBag is not null)
            {
                return new TraversalInfo(path.Truncate(i), path.Skip(i), new Encounter.Bag(traverseBag, canBegin));
            }

            WorldStack? traverseStack = plan.GetStackAt(position);
            if (traverseStack is not null && StackCalculator.IsHostile(stack, traverseStack, state))
            {
                return new TraversalInfo(path.Truncate(i), path.Skip(i), new Encounter.StackBattle(traverseStack, canBegin));
            }

            WorldFortification? traverseFortification = plan.GetFortificationAt(position);
            if (traverseFortification is not null && FortificationCalculator.IsHostile(traverseFortification, stack, state))
            {
                return new TraversalInfo(path.Truncate(i), path.Skip(i), new Encounter.FortificationBattle(traverseFortification, canBegin));
            }

            WorldSite? traverseSite = plan.GetSiteAt(position);
            if (traverseSite is not null)
            {
                Encounter encounter;

                if (profile.IsThief)
                {
                    ThiefTarget? target = ThiefCalculator.ResolveTarget(state, context, stack.OwnerId, position);

                    encounter = new Encounter.Thief(traverseSite.Entrance, canBegin && target is not null);
                }
                else
                {
                    encounter = new Encounter.Site(traverseSite, canBegin);
                }

                return new TraversalInfo(path.Truncate(i), path.Skip(i), encounter);
            }

            WorldRod? traverseRod = plan.GetRodAt(position);
            if (traverseRod is not null)
            {
                return new TraversalInfo(path.Truncate(i), path.Skip(i), new Encounter.Rod(traverseRod, canBegin));
            }

            WorldStack? interceptingStack = FindInterceptingStack(state, plan, stack, profile, position, definitions);
            if (interceptingStack is not null)
            {
                (_, _, UnitDefinition leaderDefinition) = interceptingStack.GetLeader(definitions);
                Encounter encounter;

                if (profile.IsThief && leaderDefinition.Category is not UnitCategory.Illusion)
                {
                    int totalCost = approachCost + path.Segments[i].Cost;

                    encounter = new Encounter.Thief(interceptingStack.Position, totalCost < stack.MovementPoints);
                }
                else
                {
                    encounter = new Encounter.StackBattle(interceptingStack, canBegin);
                }

                return new TraversalInfo(path.Truncate(i + 1), path.Skip(i + 1), encounter);
            }

            approachCost += path.Segments[i].Cost;
        }

        return new TraversalInfo(path, new WorldPath([]), null);
    }

    public static WorldStack? FindInterceptingStack(
        WorldState state,
        WorldPlan plan,
        WorldStack stack,
        WorldMovementCalculator.MovementProfile profile,
        WorldPosition position,
        IGameDefinitionProvider definitions)
    {
        foreach (WorldPosition adjacentPosition in position.GetAdjacentPositions())
        {
            WorldStack? adjacentStack = plan.GetStackAt(adjacentPosition);

            if (adjacentStack is not null && IsIntercepting(state, plan, stack, profile, adjacentStack, definitions))
            {
                return adjacentStack;
            }
        }

        return null;
    }

    public static bool IsIntercepting(
        WorldState state,
        WorldPlan plan,
        WorldStack stack,
        WorldMovementCalculator.MovementProfile profile,
        WorldStack other,
        IGameDefinitionProvider definitions)
    {
        return !profile.IsIllusion &&
               plan.GetFortificationAt(other.Position) is null &&
               WorldMovementCalculator.IsPassable(state.Map, other.Position, profile) &&
               StackCalculator.IsHostile(stack, other, state) &&
               !StackCalculator.IsSameLeaderSubrace(stack, other, definitions);
    }
}
