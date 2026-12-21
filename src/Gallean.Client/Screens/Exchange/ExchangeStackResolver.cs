using Gallean.Engine;

namespace Gallean.Client;

internal static class ExchangeStackResolver
{
    public static IReadOnlyList<WorldStack> Resolve(WorldState world, WorldStack stack)
    {
        List<WorldStack> result = [];

        foreach (WorldStack other in world.Stacks.Values)
        {
            if (other.Id != stack.Id && other.OwnerId == stack.OwnerId && stack.Position.IsAdjacentTo(other.Position))
            {
                result.Add(other);
            }
        }

        return result;
    }
}
