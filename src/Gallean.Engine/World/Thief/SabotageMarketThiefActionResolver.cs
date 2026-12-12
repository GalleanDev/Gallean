namespace Gallean.Engine;

internal sealed class SabotageMarketThiefActionResolver(WorldThiefSabotageMarketAction action) : AbstractThiefActionResolver(action.TargetPosition)
{
    protected override AttemptResult AttemptAction(
        WorldState state,
        IEngineContext context,
        WorldStack thief,
        WorldPlayerId player,
        ThiefTarget target)
    {
        if (target is not ThiefMarketSiteTarget marketTarget)
        {
            return AttemptResult.Fail(WorldCommandError.ThiefTargetInvalid);
        }

        if (!marketTarget.ActionTypes.Contains(WorldThiefActionType.SabotageMarket))
        {
            return AttemptResult.Fail(WorldCommandError.ThiefTargetInvalid);
        }

        WorldMarketSite marketSite = marketTarget.Site;

        if (marketSite.SabotageTurns > 0)
        {
            return AttemptResult.Fail(WorldCommandError.MarketSabotaged);
        }

        int turns = MarketSiteCalculator.RollSabotageTurns(context.Random, context.Globals);

        return AttemptResult.Success(
            WorldThiefActionType.SabotageMarket,
            marketTarget.OwnerId,
            [new WorldMarketSabotageStartedEvent(marketSite.Id, turns)]);
    }
}
