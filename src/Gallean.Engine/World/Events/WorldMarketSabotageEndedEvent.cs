namespace Gallean.Engine;

public sealed record WorldMarketSabotageEndedEvent(WorldSiteId SiteId) : WorldEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
