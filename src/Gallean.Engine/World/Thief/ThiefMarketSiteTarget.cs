using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed record ThiefMarketSiteTarget(WorldMarketSite Site, ImmutableArray<WorldThiefActionType> ActionTypes)
    : ThiefTarget(OwnerId: null, Protection: 0);
