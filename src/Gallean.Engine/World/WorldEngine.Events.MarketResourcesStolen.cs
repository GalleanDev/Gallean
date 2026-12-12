namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldMarketResourcesStolenEvent ev, WorldState state)
    {
        WorldStack stack = state.Stacks[ev.StackId];
        WorldMarketSite site = (WorldMarketSite)state.Sites[ev.SiteId];
        WorldPlayer player = state.Players[stack.OwnerId];

        WorldResourceSet playerResources = player.Resources;
        playerResources = ResourceSetCalculator.Add(playerResources, ev.Resources);
        playerResources = ResourceSetCalculator.Clamp(playerResources, Context.Globals.MaxResourceAmount);

        WorldMarketSite updatedSite = MarketSiteCalculator.Take(site, ev.Resources);

        return state with
        {
            Players = state.Players.SetItem(player.Id, player with { Resources = playerResources }),
            Sites = state.Sites.SetItem(updatedSite.Id, updatedSite)
        };
    }
}
