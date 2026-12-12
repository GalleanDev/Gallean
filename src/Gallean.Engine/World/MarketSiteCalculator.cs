using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

internal static class MarketSiteCalculator
{
    public sealed record ExchangeInfo(WorldResourceSet Cost, WorldResourceSet Resources, WorldCommandError? Error);

    public static ExchangeInfo GetExchangeInfo(
        WorldMarketSite site,
        WorldPlayer player,
        WorldResourceType playerResource,
        WorldResourceType marketResource,
        int count,
        IEngineContext context)
    {
        if (site.SabotageTurns > 0)
        {
            return new ExchangeInfo(WorldResourceSet.Empty, WorldResourceSet.Empty, WorldCommandError.MarketSabotaged);
        }

        if (count <= 0 || count > context.Globals.MaxResourceAmount)
        {
            return new ExchangeInfo(WorldResourceSet.Empty, WorldResourceSet.Empty, WorldCommandError.MarketExchangeInvalid);
        }

        WorldResourceExchangeRate? rate = FindRate(context.Globals.MarketExchangeRates, playerResource, marketResource);

        if (rate is null)
        {
            return new ExchangeInfo(WorldResourceSet.Empty, WorldResourceSet.Empty, WorldCommandError.MarketExchangeNotAvailable);
        }

        WorldResourceSet cost = Create(playerResource, rate.PlayerAmount * count);
        WorldResourceSet resources = Create(marketResource, rate.MarketAmount * count);

        if (!ResourceSetCalculator.CanAfford(player.Resources, cost))
        {
            return new ExchangeInfo(cost, resources, WorldCommandError.InsufficientResources);
        }

        if (!ResourceSetCalculator.CanAfford(site.Resources, Exclude(resources, site.InfiniteResources)))
        {
            return new ExchangeInfo(cost, resources, WorldCommandError.MarketInsufficientResources);
        }

        return new ExchangeInfo(cost, resources, Error: null);
    }

    public static WorldMarketSite Exchange(WorldMarketSite site, WorldResourceSet cost, WorldResourceSet resources, IEngineContext context)
    {
        WorldResourceSet marketResources = site.Resources;
        marketResources = ResourceSetCalculator.Subtract(marketResources, Exclude(resources, site.InfiniteResources));
        marketResources = ResourceSetCalculator.Add(marketResources, Exclude(cost, site.InfiniteResources));
        marketResources = ResourceSetCalculator.Clamp(marketResources, context.Globals.MaxResourceAmount);

        return site with { Resources = marketResources };
    }

    public static WorldMarketSite Take(WorldMarketSite site, WorldResourceSet resources)
    {
        return site with { Resources = ResourceSetCalculator.Subtract(site.Resources, Exclude(resources, site.InfiniteResources)) };
    }

    public static int RollSabotageTurns(IRandomProvider random, GlobalVariables globals)
    {
        return globals.SabotageMarketMinTurns + random.Next(globals.SabotageMarketMaxTurns - globals.SabotageMarketMinTurns + 1);
    }

    private static WorldResourceExchangeRate? FindRate(
        ImmutableArray<WorldResourceExchangeRate> rates,
        WorldResourceType playerResource,
        WorldResourceType marketResource)
    {
        foreach (WorldResourceExchangeRate rate in rates)
        {
            if (rate.PlayerResource == playerResource && rate.MarketResource == marketResource)
            {
                return rate;
            }
        }

        return null;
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

    private static WorldResourceSet Exclude(WorldResourceSet set, ImmutableSortedSet<WorldResourceType> types)
    {
        return new WorldResourceSet(
            types.Contains(WorldResourceType.Gold) ? 0 : set.Gold,
            types.Contains(WorldResourceType.DeathMana) ? 0 : set.DeathMana,
            types.Contains(WorldResourceType.RuneMana) ? 0 : set.RuneMana,
            types.Contains(WorldResourceType.LifeMana) ? 0 : set.LifeMana,
            types.Contains(WorldResourceType.InfernalMana) ? 0 : set.InfernalMana,
            types.Contains(WorldResourceType.GroveMana) ? 0 : set.GroveMana
        );
    }
}
