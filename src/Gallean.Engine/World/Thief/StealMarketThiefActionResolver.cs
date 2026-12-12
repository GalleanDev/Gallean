using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed class StealMarketThiefActionResolver(WorldThiefStealMarketAction action) : AbstractThiefActionResolver(action.TargetPosition)
{
    protected override AttemptResult AttemptAction(
        WorldState state,
        IEngineContext context,
        WorldStack thief,
        WorldPlayerId player,
        ThiefTarget target)
    {
        if (target is not ThiefMarketSiteTarget marketTarget)
        {
            return AttemptResult.Fail(WorldCommandError.ThiefTargetInvalid);
        }

        if (!marketTarget.ActionTypes.Contains(WorldThiefActionType.StealMarket))
        {
            return AttemptResult.Fail(WorldCommandError.ThiefTargetInvalid);
        }

        WorldMarketSite marketSite = marketTarget.Site;
        ImmutableArray<WorldResourceType> types = GetAvailableResourceTypes(marketSite);

        if (types.IsEmpty)
        {
            return AttemptResult.Fail(WorldCommandError.ThiefNothingToSteal);
        }

        WorldResourceType type = types[context.Random.Next(types.Length)];
        int limit = context.Globals.StealMarketResourceLimit;

        if (!marketSite.InfiniteResources.Contains(type))
        {
            limit = Math.Min(limit, GetAmount(marketSite.Resources, type));
        }

        int amount = context.Random.Next(limit) + 1;

        return AttemptResult.Success(
            WorldThiefActionType.StealMarket,
            marketTarget.OwnerId,
            [new WorldMarketResourcesStolenEvent(thief.Id, marketSite.Id, Create(type, amount))]);
    }

    private static ImmutableArray<WorldResourceType> GetAvailableResourceTypes(WorldMarketSite site)
    {
        ImmutableArray<WorldResourceType>.Builder types = ImmutableArray.CreateBuilder<WorldResourceType>();

        foreach (WorldResourceType type in Enum.GetValues<WorldResourceType>())
        {
            if (site.InfiniteResources.Contains(type) || GetAmount(site.Resources, type) > 0)
            {
                types.Add(type);
            }
        }

        return types.ToImmutable();
    }

    private static int GetAmount(WorldResourceSet resources, WorldResourceType type)
    {
        return type switch
        {
            WorldResourceType.Gold => resources.Gold,
            WorldResourceType.DeathMana => resources.DeathMana,
            WorldResourceType.RuneMana => resources.RuneMana,
            WorldResourceType.LifeMana => resources.LifeMana,
            WorldResourceType.InfernalMana => resources.InfernalMana,
            WorldResourceType.GroveMana => resources.GroveMana
        };
    }

    private static WorldResourceSet Create(WorldResourceType type, int amount)
    {
        return type switch
        {
            WorldResourceType.Gold => new WorldResourceSet(amount, 0, 0, 0, 0, 0),
            WorldResourceType.DeathMana => new WorldResourceSet(0, amount, 0, 0, 0, 0),
            WorldResourceType.RuneMana => new WorldResourceSet(0, 0, amount, 0, 0, 0),
            WorldResourceType.LifeMana => new WorldResourceSet(0, 0, 0, amount, 0, 0),
            WorldResourceType.InfernalMana => new WorldResourceSet(0, 0, 0, 0, amount, 0),
            WorldResourceType.GroveMana => new WorldResourceSet(0, 0, 0, 0, 0, amount)
        };
    }
}
