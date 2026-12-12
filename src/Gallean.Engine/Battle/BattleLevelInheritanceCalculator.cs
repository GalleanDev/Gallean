namespace Gallean.Engine;

internal static class BattleLevelInheritanceCalculator
{
    public static int GetLevel(
        BattleLevelInheritance inheritance,
        BattleState state,
        IEngineContext context,
        UnitDefinition definition,
        BattleUnitId unitId,
        int unitLevel)
    {
        return inheritance switch
        {
            BattleLevelInheritance.None => definition.Level,
            BattleLevelInheritance.Level => Math.Max(unitLevel, definition.Level),
            BattleLevelInheritance.Experience experience => BattleUnitExperienceCalculator.GetInheritedLevel(
                state,
                context,
                definition,
                unitId,
                experience.Percent,
                experience.MaxLevel)
        };
    }
}
