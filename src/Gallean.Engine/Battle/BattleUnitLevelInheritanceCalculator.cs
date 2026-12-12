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
                experience.MaxLevel)
        };
    }
}
