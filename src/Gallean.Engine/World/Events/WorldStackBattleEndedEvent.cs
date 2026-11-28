namespace Gallean.Engine;

public sealed record WorldStackBattleEndedEvent(
    WorldStackId AttackerStackId,
    WorldStackId DefenderStackId,
    WorldPosition Position,
    BattleSide WinningSide) : WorldEvent, IScopeEndEvent
{
    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
