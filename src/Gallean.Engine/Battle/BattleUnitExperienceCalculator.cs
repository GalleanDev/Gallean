namespace Gallean.Engine;

internal static class BattleUnitExperienceCalculator
{
    public static int GetDrainedLevel(
        BattleState state,
        IEngineContext context,
        BattleUnitId unitId,
        BattleUnitId drainerId,
        int percent,
        int levelLimit)
    {
        BattleUnit unit = state.GetUnit(unitId);
        UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);
        int drainedExperience = (GetTotalExperience(state, context, drainerId) * percent + 99) / 100;
        int experience = GetTotalExperience(state, context, unitId) - drainedExperience;
        int level = GetLevel(context, definition, experience, unit.Level - 1);

        return Math.Max(level, unit.Level - levelLimit);
    }

    public static int GetSummonedLevel(
        BattleState state,
        IEngineContext context,
        UnitDefinition definition,
        BattleUnitId summonerId,
        int percent,
        int maxLevel)
    {
        int experience = GetTotalExperience(state, context, summonerId) * percent / 100;

        return GetLevel(context, definition, experience, maxLevel);
    }

    private static int GetTotalExperience(BattleState state, IEngineContext context, BattleUnitId unitId)
    {
        BattleUnit unit = state.GetUnit(unitId);
        UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);
        UnitExperience experience = context.UnitStats.GetBattleUnitExperience(state, unitId);
        int total = experience.Current;

        for (int level = definition.Level; level < unit.Level; level++)
        {
            total += GetExperienceNextLevel(context, definition, level);
        }

        return total;
    }

    private static int GetLevel(IEngineContext context, UnitDefinition definition, int experience, int maxLevel)
    {
        int remaining = experience;
        int level = definition.Level;
        int nextLevel = GetExperienceNextLevel(context, definition, level);

        while (level < maxLevel && nextLevel > 0 && remaining >= nextLevel)
        {
            remaining -= nextLevel;
            level++;
            nextLevel = GetExperienceNextLevel(context, definition, level);
        }

        return level;
    }

    private static int GetExperienceNextLevel(IEngineContext context, UnitDefinition definition, int level)
    {
        UnitStats stats = UnitStatsCalculator.GetStats(definition, level, [], context.Definitions, context.Globals);

        return stats.ExperienceNextLevel;
    }
}
