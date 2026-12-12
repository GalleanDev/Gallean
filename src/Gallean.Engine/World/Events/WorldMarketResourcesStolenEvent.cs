namespace Gallean.Engine;

public sealed record WorldMarketResourcesStolenEvent(
    WorldStackId StackId,
    WorldSiteId SiteId,
    WorldResourceSet Resources) : WorldEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
