namespace Gallean.Engine;

internal static class BattleUnitLevelInheritanceCalculator
{
    public static int GetLevel(
        BattleUnitLevelInheritance inheritance,
        BattleState state,
        IEngineContext context,
        UnitDefinition definition,
        BattleUnitId unitId,
        int unitLevel,
        int experiencePercent)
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
                experience.Percent * (100 + experiencePercent) / 100,
                experience.MaxLevel),
            BattleUnitLevelInheritance.ScaledExperience experience => BattleUnitExperienceCalculator.GetInheritedLevel(
                state,
                context,
                definition,
                unitId,
                GetPercent(context, definition, experience, experiencePercent),
                experience.MaxLevel)
        };
    }

    private static int GetPercent(
        IEngineContext context,
        UnitDefinition definition,
        BattleUnitLevelInheritance.ScaledExperience inheritance,
        int experiencePercent)
    {
        UnitStats stats = UnitStatsCalculator.GetBaseStats(definition, definition.Level, context.Definitions, context.Globals);
        int nextLevel = stats.ExperienceNextLevel + inheritance.NextLevelOffset;

        double scale = Math.Sqrt(nextLevel / (double)inheritance.NextLevelDivisor);
        double percent = inheritance.Percent * (scale + (experiencePercent / 100.0));

        return (int)Math.Round(percent);
    }
}
