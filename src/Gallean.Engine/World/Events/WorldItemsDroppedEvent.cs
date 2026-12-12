namespace Gallean.Engine;

public sealed record WorldItemsDroppedEvent(
    WorldStackId StackId,
    WorldBagId BagId,
    WorldPosition Position,
    WorldInventory Items) : WorldEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
