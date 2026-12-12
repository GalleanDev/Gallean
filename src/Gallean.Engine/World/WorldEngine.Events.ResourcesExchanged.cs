namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldResourcesExchangedEvent ev, WorldState state)
    {
        WorldStack stack = state.Stacks[ev.StackId];
        WorldMarketSite site = (WorldMarketSite)state.Sites[ev.SiteId];
        WorldPlayer player = state.Players[stack.OwnerId];

        WorldResourceSet playerResources = player.Resources;
        playerResources = ResourceSetCalculator.Subtract(playerResources, ev.Cost);
        playerResources = ResourceSetCalculator.Add(playerResources, ev.Resources);
        playerResources = ResourceSetCalculator.Clamp(playerResources, Context.Globals.MaxResourceAmount);

        WorldMarketSite updatedSite = MarketSiteCalculator.Exchange(site, ev.Cost, ev.Resources, Context);

        return state with
        {
            Players = state.Players.SetItem(player.Id, player with { Resources = playerResources }),
            Sites = state.Sites.SetItem(updatedSite.Id, updatedSite)
        };
    }
}
