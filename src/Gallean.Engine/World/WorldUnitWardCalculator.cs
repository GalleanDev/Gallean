using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class WorldUnitWardCalculator
{
    public static ImmutableArray<UnitWard> GetWards(WorldUnit unit, IGameDefinitionProvider definitions, GlobalVariables globals)
    {
        UnitDefinition definition = definitions.GetUnit(unit.DefinitionId);

        return UnitStatsCalculator.GetWards(definition, unit.Level, unit.Hitpoints, unit.Modifiers, definitions, globals);
    }
}
