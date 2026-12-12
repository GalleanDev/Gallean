namespace Gallean.Entities;

public static partial class Db
{
    public record GlobalsResourceExchangeRate(
        ResourceType PlayerResource,
        int PlayerAmount,
        ResourceType MarketResource,
        int MarketAmount
    );
}
