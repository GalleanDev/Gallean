namespace Gallean.Engine;

internal static partial class ScenarioEventCalculator
{
    private static partial class ConditionChecker
    {
        private static bool CheckPlayerType(ScenarioEventPlayerTypeCondition condition, ScenarioEventConditionContext context)
        {
            if (!IsAffectedRace(context.TriggererId, context))
            {
                return false;
            }

            WorldPlayer player = context.State.Players[context.TriggererId];

            return player.IsAi == condition.IsAi;
        }
    }
}
