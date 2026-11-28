namespace Gallean.Engine;

public sealed record WorldFortificationBattleEndingEvent(
    WorldStackId AttackerStackId,
    WorldFortificationId DefenderFortificationId,
    BattleSide WinningSide,
    UnitGrid<WorldUnit> SurvivingAttackerUnits,
    UnitGrid<WorldUnit> SurvivingDefenderUnits) : WorldEvent, IScopeBeginEvent<WorldFortificationBattleEndedEvent>
{
    public WorldFortificationBattleEndedEvent CreateScopeEndEvent()
    {
        return new WorldFortificationBattleEndedEvent(AttackerStackId, DefenderFortificationId, WinningSide);
    }

    public override TResult Accept<TContext, TResult>(IWorldEventVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
