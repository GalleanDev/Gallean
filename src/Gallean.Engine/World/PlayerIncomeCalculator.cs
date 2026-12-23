namespace Gallean.Engine;

internal static class PlayerIncomeCalculator
{
    public sealed record IncomeInfo(
        WorldResourceSet Total,
        WorldResourceSet Capital,
        WorldResourceSet Cities,
        WorldResourceSet ResourceNodes);

    private const int PercentMax = 100;

    public static IncomeInfo GetIncomeInfo(WorldPlayer player, WorldState state, IEngineContext context)
    {
        WorldPlan plan = WorldPlan.For(state);

        if (WorldHelpers.IsRacePlayable(player.Race) && !plan.IsPlayerDefeated(player.Id))
        {
            WorldResourceSet raceIncome = context.Definitions.GetRace(player.Race).Income;
            WorldResourceSet nodesIncome = WorldResourceSet.Empty;

            foreach (WorldResourceNode node in state.ResourceNodes.Values)
            {
                if (plan.GetLandOwner(node.Position) == player.Id)
                {
                    nodesIncome = ResourceSetCalculator.Add(nodesIncome, ResourceNodeCalculator.GetIncome(node, context.Globals));
                }
            }

            WorldResourceSet income = Scale(ResourceSetCalculator.Add(raceIncome, nodesIncome), player, state, context);
            WorldResourceSet paidRaceIncome = Scale(raceIncome, player, state, context);
            WorldResourceSet paidNodesIncome = ResourceSetCalculator.Subtract(income, paidRaceIncome);
            WorldResourceSet scenarioIncome = GetScenarioIncome(player, context.Globals.ScenarioVariableNames.CapitalIncome, state, context);
            WorldResourceSet capitalIncome = ResourceSetCalculator.Add(paidRaceIncome, scenarioIncome);
            WorldResourceSet citiesIncome = GetCitiesIncome(player, state, context);
            WorldResourceSet total = ResourceSetCalculator.Add(ResourceSetCalculator.Add(capitalIncome, citiesIncome), paidNodesIncome);

            return new IncomeInfo(total with { Gold = Math.Max(0, total.Gold) }, capitalIncome, citiesIncome, paidNodesIncome);
        }
        else
        {
            return new IncomeInfo(WorldResourceSet.Empty, WorldResourceSet.Empty, WorldResourceSet.Empty, WorldResourceSet.Empty);
        }
    }

    public static WorldResourceSet GetResourceNodeIncome(WorldPlayer player, WorldResourceNode node, WorldState state, IEngineContext context)
    {
        WorldResourceSet income = ResourceNodeCalculator.GetIncome(node, context.Globals);

        return Scale(income, player, state, context);
    }

    private static WorldResourceSet GetCitiesIncome(WorldPlayer player, WorldState state, IEngineContext context)
    {
        WorldResourceSet income = WorldResourceSet.Empty;

        foreach (WorldFortification fortification in state.Fortifications.Values)
        {
            if (fortification is WorldCity city && city.OwnerId == player.Id)
            {
                income = ResourceSetCalculator.Add(income, GetCityIncome(player, city.DefinitionId.Level, state, context));
            }
        }

        return income;
    }

    private static WorldResourceSet GetCityIncome(WorldPlayer player, int cityLevel, WorldState state, IEngineContext context)
    {
        ScenarioVariableNames names = context.Globals.ScenarioVariableNames;

        return cityLevel switch
        {
            1 => GetScenarioIncome(player, names.CityIncomeLevel1, state, context),
            2 => GetScenarioIncome(player, names.CityIncomeLevel2, state, context),
            3 => GetScenarioIncome(player, names.CityIncomeLevel3, state, context),
            4 => GetScenarioIncome(player, names.CityIncomeLevel4, state, context),
            5 => GetScenarioIncome(player, names.CityIncomeLevel5, state, context),
            _ => WorldResourceSet.Empty
        };
    }

    private static WorldResourceSet GetScenarioIncome(WorldPlayer player, string name, WorldState state, IEngineContext context)
    {
        int commonGold = ScenarioVariableCalculator.FindValue(name, state, context.Scenario) ?? 0;
        int raceGold = ScenarioVariableCalculator.FindRaceValue(player.Race, name, state, context.Scenario) ?? 0;

        return WorldResourceSet.Empty with { Gold = commonGold + raceGold };
    }

    private static WorldResourceSet Scale(WorldResourceSet income, WorldPlayer player, WorldState state, IEngineContext context)
    {
        WorldResourceSet result = ResourceSetCalculator.ScalePercent(income, PercentMax + GetDifficultyBonusPercent(state.Difficulty, context.Globals));

        if (player.IsAi)
        {
            WorldAiAttitudeDefinition attitude = context.Definitions.GetAiAttitude(player.AiAttitude);

            result = ResourceSetCalculator.ScalePercent(result, GetAttitudePercent(attitude, state.Difficulty));
        }

        return result;
    }

    private static int GetDifficultyBonusPercent(WorldDifficulty difficulty, GlobalVariables globals)
    {
        return difficulty switch
        {
            WorldDifficulty.Easy => globals.IncomeBonusPercentEasy,
            WorldDifficulty.Average => globals.IncomeBonusPercentAverage,
            WorldDifficulty.Hard => globals.IncomeBonusPercentHard,
            WorldDifficulty.VeryHard => globals.IncomeBonusPercentVeryHard
        };
    }

    private static int GetAttitudePercent(WorldAiAttitudeDefinition attitude, WorldDifficulty difficulty)
    {
        return difficulty switch
        {
            WorldDifficulty.Easy => attitude.EasyIncomePercent,
            WorldDifficulty.Average => attitude.AverageIncomePercent,
            WorldDifficulty.Hard => attitude.HardIncomePercent,
            WorldDifficulty.VeryHard => attitude.VeryHardIncomePercent
        };
    }
}
