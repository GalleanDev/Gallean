namespace Gallean.Engine;

public sealed record WorldQuickcastSpellPinnedEvent(
    WorldPlayerId PlayerId,
    int Slot,
    WorldSpellDefinitionId SpellId) : WorldEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
