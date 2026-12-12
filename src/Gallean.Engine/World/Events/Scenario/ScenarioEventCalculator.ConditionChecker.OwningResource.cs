namespace Gallean.Engine;

internal static partial class ScenarioEventCalculator
{
    private static partial class ConditionChecker
    {
        private static bool CheckResourceOwned(ScenarioEventOwningResourceCondition condition, ScenarioEventConditionContext context)
        {
            if (!IsAffectedRace(context.TriggererId, context))
            {
                return false;
            }

            WorldPlayer player = context.State.Players[context.TriggererId];

            if (condition.AtLeast)
            {
                return ResourceSetCalculator.CanAfford(player.Resources, condition.Resources);
            }
            else
            {
                return !ResourceSetCalculator.CanAfford(player.Resources, condition.Resources) ||
                       player.Resources == condition.Resources;
            }
        }
    }
}
