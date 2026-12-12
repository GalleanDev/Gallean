using Gallean.Common;

namespace Gallean.Engine;

public sealed record WorldExchangeResourcesCommand(
    WorldStackId StackId,
    WorldSiteId SiteId,
    WorldResourceType PlayerResource,
    WorldResourceType MarketResource,
    int Count) : IWorldCommand<Empty>
{
    public WorldCommandResult Execute(WorldState state, IEngineContext context)
    {
        WorldPlayer player = state.CurrentPlayer;

        if (!WorldCommandHelpers.TryGetCurrentPlayerStack(state, StackId, out WorldStack? stack))
        {
            return WorldCommandResult.Fail(WorldCommandError.StackNotFound);
        }

        if (!state.Sites.TryGetValue(SiteId, out WorldSite? site))
        {
            return WorldCommandResult.Fail(WorldCommandError.SiteNotFound);
        }

        if (site is not WorldMarketSite marketSite)
        {
            return WorldCommandResult.Fail(WorldCommandError.SiteNotFound);
        }

        if (!marketSite.IsEntranceAt(stack.Position))
        {
            return WorldCommandResult.Fail(WorldCommandError.StackNotAtSite);
        }

        if (ThiefCalculator.IsThief(stack, context.Definitions))
        {
            return WorldCommandResult.Fail(WorldCommandError.ThiefSiteVisitForbidden);
        }

        MarketSiteCalculator.ExchangeInfo exchange =
            MarketSiteCalculator.GetExchangeInfo(marketSite, player, PlayerResource, MarketResource, Count, context);

        if (exchange.Error is { } error)
        {
            return WorldCommandResult.Fail(error);
        }

        return WorldCommandResult.Success(
            Empty.Value, [new WorldResourcesExchangedEvent(SiteId, StackId, exchange.Cost, exchange.Resources)]);
    }
}
