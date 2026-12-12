namespace Gallean.Engine;

internal static class BattleUnitLevelInheritanceCalculator
{
    public static int GetLevel(
        BattleUnitLevelInheritance inheritance,
        BattleState state,
        IEngineContext context,
        UnitDefinition definition,
        BattleUnitId unitId,
        int unitLevel)
    {
        return inheritance switch
        {
            BattleUnitLevelInheritance.None => definition.Level,
            BattleUnitLevelInheritance.Level => Math.Max(unitLevel, definition.Level),
            BattleUnitLevelInheritance.Experience experience => BattleUnitExperienceCalculator.GetInheritedLevel(
                state,
                context,
                definition,
                unitId,
                experience.Percent,
                experience.MaxLevel),
            BattleUnitLevelInheritance.ScaledExperience experience => BattleUnitExperienceCalculator.GetInheritedLevel(
                state,
                context,
                definition,
                unitId,
                GetPercent(context, definition, experience),
                experience.MaxLevel)
        };
    }

    private static int GetPercent(
        IEngineContext context,
        UnitDefinition definition,
        BattleUnitLevelInheritance.ScaledExperience inheritance)
    {
        UnitStats stats = UnitStatsCalculator.GetBaseStats(definition, definition.Level, context.Definitions, context.Globals);
        int nextLevel = stats.ExperienceNextLevel + inheritance.NextLevelOffset;

        double percent = inheritance.Percent * Math.Sqrt(nextLevel / (double)inheritance.NextLevelDivisor);

        return (int)Math.Round(percent);
    }
}
