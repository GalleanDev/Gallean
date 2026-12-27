namespace Gallean.Engine;

internal sealed partial class WorldAiPlanner
{
    private sealed partial record EnterCityAction
    {
        private static class Considerations
        {
            private const int ScenarioObjectivePenalty = MaxScore / 2;

            public static UtilityScore.Consideration TargetInterest(int interest)
            {
                return UtilityScore.Flag(interest > 0);
            }

            public static UtilityScore.Consideration RouteSafety(ActionContext context, WorldPath path)
            {
                return UtilityScore.Flag(!context.Threat.Value.Threatens(path));
            }

            public static UtilityScore.Consideration ScenarioObjectiveTarget(ActionContext context, WorldAiTarget target)
            {
                bool isObjective = context.ObjectiveTargets.IsEmpty || context.ObjectiveTargets.Contains(target);

                return UtilityScore.Flag(isObjective, ScenarioObjectivePenalty);
            }

            public static UtilityScore.Consideration ScenarioBlockedTarget(ActionContext context, WorldAiTarget target)
            {
                return UtilityScore.Flag(!context.BlockedTargets.Contains(target));
            }
        }
    }
}
