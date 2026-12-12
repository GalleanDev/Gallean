namespace Gallean.Engine;

internal sealed record WorldResourceExchangeRate(
    WorldResourceType PlayerResource,
    int PlayerAmount,
    WorldResourceType MarketResource,
    int MarketAmount);
