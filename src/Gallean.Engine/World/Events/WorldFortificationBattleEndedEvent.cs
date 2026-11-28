namespace Gallean.Engine;

public sealed record WorldFortificationBattleEndedEvent(
    WorldStackId AttackerStackId,
    WorldFortificationId DefenderFortificationId,
    BattleSide WinningSide) : WorldEvent, IScopeEndEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
