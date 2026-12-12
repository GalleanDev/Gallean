namespace Gallean.Engine;

internal static partial class ScenarioEventCalculator
{
    private static partial class ConditionChecker
    {
        private static bool CheckGameMode(ScenarioEventGameModeCondition condition, ScenarioEventConditionContext context)
        {
            int humanPlayers = 0;

            foreach (WorldPlayer player in context.State.Players.Values)
            {
                if (!player.IsAi)
                {
                    humanPlayers++;
                }
            }

            return condition.Mode switch
            {
                ScenarioEventGameMode.SinglePlayer => humanPlayers <= 1,
                ScenarioEventGameMode.Hotseat => humanPlayers > 1
            };
        }
    }
}
