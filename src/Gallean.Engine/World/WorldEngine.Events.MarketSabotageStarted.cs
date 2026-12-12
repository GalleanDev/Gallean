namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldMarketSabotageStartedEvent ev, WorldState state)
    {
        WorldMarketSite site = (WorldMarketSite)state.Sites[ev.SiteId];

        return state with
        {
            Sites = state.Sites.SetItem(site.Id, site with { SabotageTurns = ev.Turns })
        };
    }
}
