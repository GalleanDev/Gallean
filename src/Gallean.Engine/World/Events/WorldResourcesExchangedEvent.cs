namespace Gallean.Engine;

public sealed record WorldResourcesExchangedEvent(
    WorldSiteId SiteId,
    WorldStackId StackId,
    WorldResourceSet Cost,
    WorldResourceSet Resources) : WorldEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
