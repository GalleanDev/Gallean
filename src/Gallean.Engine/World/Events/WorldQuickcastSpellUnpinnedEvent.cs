namespace Gallean.Engine;

public sealed record WorldQuickcastSpellUnpinnedEvent(
    WorldPlayerId PlayerId,
    WorldSpellDefinitionId SpellId) : WorldEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
