namespace Gallean.Engine;

internal sealed record ThiefMarketSiteTarget(WorldMarketSite Site)
    : ThiefTarget(OwnerId: null, Protection: 0);
