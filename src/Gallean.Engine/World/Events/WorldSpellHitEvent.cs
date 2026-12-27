namespace Gallean.Engine;

public sealed record WorldSpellHitEvent(
    WorldPlayerId? CasterId,
    WorldSpellDefinitionId SpellId,
    WorldStackId StackId,
    int PowerPercent) : WorldEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
