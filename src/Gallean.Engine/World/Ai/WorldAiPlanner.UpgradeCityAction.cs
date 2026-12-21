namespace Gallean.Engine;

internal sealed partial class WorldAiPlanner
{
    private sealed record UpgradeCityAction(WorldAiContext Context, int Priority) : AbstractEconomyAction(Context, Priority)
    {
        private const int ReserveMultiplier = 2;

        public override WorldAiActionPlan? Plan(WorldState state, WorldPlayerId playerId, WorldAiMemory memory)
        {
            WorldPlayer player = state.Players[playerId];
            WorldUpgradeCityCommand? bestCommand = null;
            int bestCost = 0;

            foreach (WorldFortification fortification in state.Fortifications.Values)
            {
                if (fortification is WorldCity city && city.Owner == playerId)
                {
                    if (city.GrowthTurn == state.TurnInfo.TurnNumber)
                    {
                        return null;
                    }

                    WorldUpgradeCityCommand command = new(city.Id);
                    WorldCommandResult commandResult = command.Execute(state, Context.Engine);

                    if (!commandResult.Failed)
                    {
                        WorldCityDefinition definition = Context.Engine.Definitions.GetCity(city.DefinitionId);
                        int cost = CityCalculator.GetGrowthCost(definition, player, Context.Engine).Gold;

                        if (player.Resources.Gold >= cost * ReserveMultiplier && (bestCommand is null || cost < bestCost))
                        {
                            bestCommand = command;
                            bestCost = cost;
                        }
                    }
                }
            }

            if (bestCommand is null)
            {
                return null;
            }

            int score = UtilityScore.InverseRatio(bestCost, player.Resources.Gold).Score;

            return MakePlan(score, bestCommand, memory);
        }
    }
}
