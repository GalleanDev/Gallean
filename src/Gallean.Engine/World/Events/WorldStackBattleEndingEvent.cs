namespace Gallean.Engine;

public sealed record WorldStackBattleEndingEvent(
    WorldStackId AttackerStackId,
    WorldStackId DefenderStackId,
    WorldPosition Position,
    BattleSide WinningSide,
    UnitGrid<WorldUnit> SurvivingAttackerUnits,
    UnitGrid<WorldUnit> SurvivingDefenderUnits) : WorldEvent, IScopeBeginEvent<WorldStackBattleEndedEvent>
{
    public WorldStackBattleEndedEvent CreateScopeEndEvent()
    {
        return new WorldStackBattleEndedEvent(AttackerStackId, DefenderStackId, Position, WinningSide);
    }

    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
