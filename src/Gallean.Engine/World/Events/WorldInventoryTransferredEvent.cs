namespace Gallean.Engine;

public sealed record WorldInventoryTransferredEvent(
    WorldUnitGroup Source,
    WorldUnitGroup Target,
    WorldInventory Items) : WorldEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
