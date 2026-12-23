using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class PlayerUnitsCalculator
{
    private const int DefaultMaxLevel = 1;

    public static ImmutableArray<UnitDefinitionId> GetPurchasable(WorldPlayer player, WorldState state, IEngineContext context)
    {
        WorldRaceDefinition race = context.Definitions.GetRace(player.Race);
        string name = context.Globals.ScenarioVariableNames.MaxPurchasableUnitLevel;
        int maxLevel = ScenarioVariableCalculator.FindValue(name, state, context.Scenario) ?? DefaultMaxLevel;

        if (maxLevel > DefaultMaxLevel)
        {
            return AddBuildingUnits(race, player.Buildings, maxLevel, context.Definitions);
        }
        else
        {
            return race.Units;
        }
    }

    private static ImmutableArray<UnitDefinitionId> AddBuildingUnits(
        WorldRaceDefinition race,
        WorldPlayerBuildings buildings,
        int maxLevel,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitDefinitionId> result = race.Units;

        foreach (WorldPlayerBuildingDefinitionId buildingId in buildings.Acquired)
        {
            WorldPlayerBuildingDefinition building = definitions.GetPlayerBuilding(buildingId);

            if (building.Level <= maxLevel)
            {
                foreach (UnitDefinitionId unitId in building.UnitIds)
                {
                    UnitDefinition unit = definitions.GetUnit(unitId);

                    if (unit.Race == race.Race)
                    {
                        if (!result.Contains(unitId))
                        {
                            result = result.Add(unitId);
                        }
                    }
                }
            }
        }

        return result;
    }
}
