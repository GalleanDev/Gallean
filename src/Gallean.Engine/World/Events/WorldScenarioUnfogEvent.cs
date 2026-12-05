namespace Gallean.Engine;

public sealed record WorldScenarioUnfogEvent(
    ScenarioLocationId Location,
    WorldPlayerId PlayerId,
    bool Reveal) : WorldEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
