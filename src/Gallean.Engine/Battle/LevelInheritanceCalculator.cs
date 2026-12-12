namespace Gallean.Engine;

internal static class LevelInheritanceCalculator
{
    public static int GetLevel(
        LevelInheritance inheritance,
        BattleState state,
        IEngineContext context,
        UnitDefinition definition,
        BattleUnitId unitId,
        int unitLevel)
    {
        return inheritance switch
        {
            LevelInheritance.None => definition.Level,
            LevelInheritance.Level => Math.Max(unitLevel, definition.Level),
            LevelInheritance.Experience experience => BattleUnitExperienceCalculator.GetInheritedLevel(
                state,
                context,
                definition,
                unitId,
                experience.Percent,
                experience.MaxLevel)
        };
    }
}
