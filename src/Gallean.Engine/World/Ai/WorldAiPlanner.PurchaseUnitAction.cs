using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed partial class WorldAiPlanner
{
    private sealed partial record PurchaseUnitAction(WorldAiContext Context, int Priority) : AbstractEconomyAction(Context, Priority)
    {
        private const int MaxUnitsPerTurn = 1;

        public override WorldAiActionPlan? Plan(WorldState state, WorldPlayerId playerId, WorldAiMemory memory)
        {
            if (memory.Turn.UnitsPurchased >= MaxUnitsPerTurn)
            {
                return null;
            }

            WorldPlan plan = WorldPlan.For(state);
            WorldPlayer player = state.Players[playerId];
            ImmutableArray<UnitDefinitionId> purchasableUnitIds = PlayerUnitsCalculator.GetPurchasable(player, state, Context.Engine);
            WorldPurchaseUnitCommand? bestCommand = null;
            int bestScore = 0;

            foreach (WorldFortification fortification in state.Fortifications.Values)
            {
                if (fortification.Owner == playerId)
                {
                    List<UnitDefinitionId> composition = CollectComposition(plan, fortification);
                    int occupied = GarrisonCalculator.GetOccupiedCapacity(fortification.Garrison, Context.Engine.Definitions);
                    int capacity = GarrisonCalculator.GetTotalCapacity(fortification, Context.Engine.Globals);
                    WorldStack? visitingStack = plan.GetStackAt(fortification.Entrance);
                    UnitGrid<WorldUnit> groupUnits;

                    if (visitingStack is not null && visitingStack.OwnerId == playerId)
                    {
                        groupUnits = visitingStack.Units;
                    }
                    else
                    {
                        groupUnits = fortification.Garrison;
                    }

                    foreach (UnitDefinitionId unitId in purchasableUnitIds)
                    {
                        UnitDefinition unit = Context.Engine.Definitions.GetUnit(unitId);
                        GridPosition? position = FindFreePosition(fortification.Garrison, unit);

                        if (position is not null)
                        {
                            WorldPurchaseUnitCommand command = new(fortification.Id, unitId, position);
                            WorldCommandResult commandResult = command.Execute(state, Context.Engine);

                            if (!commandResult.Failed)
                            {
                                GridPosition groupPosition = FindFreePosition(groupUnits, unit) ?? position;
                                int score = ScorePurchase(unit, groupPosition, player, composition, occupied, capacity, visitingStack);

                                if (score > bestScore)
                                {
                                    bestCommand = command;
                                    bestScore = score;
                                }
                            }
                        }
                    }
                }
            }

            if (bestCommand is null)
            {
                return null;
            }

            return MakePlan(bestScore, bestCommand, memory);
        }

        private static int ScorePurchase(
            UnitDefinition unit,
            GridPosition position,
            WorldPlayer player,
            List<UnitDefinitionId> composition,
            int occupied,
            int capacity,
            WorldStack? visitingStack)
        {
            List<UtilityScore.Consideration> considerations =
            [
                Considerations.Affordability(unit, player),
                Considerations.ReachPreference(unit, position),
                Considerations.Repetition(unit, composition),
                Considerations.Occupancy(occupied, capacity),
                Considerations.VisitingStack(player, visitingStack)
            ];

            return UtilityScore.Combine(considerations);
        }

        private static List<UnitDefinitionId> CollectComposition(WorldPlan plan, WorldFortification fortification)
        {
            List<UnitDefinitionId> result = [];

            foreach ((WorldUnit unit, _) in fortification.Garrison.GetUnits())
            {
                result.Add(unit.DefinitionId);
            }

            WorldStack? stack = plan.GetStackAt(fortification.Entrance);

            if (stack is not null && stack.OwnerId == fortification.Owner)
            {
                foreach ((WorldUnit unit, _) in stack.Units.GetUnits())
                {
                    result.Add(unit.DefinitionId);
                }
            }

            return result;
        }

        private static GridPosition? FindFreePosition(UnitGrid<WorldUnit> units, UnitDefinition unit)
        {
            if (unit.IsLarge)
            {
                for (int flank = 0; flank < GridPosition.FlankCount; flank++)
                {
                    GridPosition front = GridPosition.AtFrontLine(flank);
                    GridPosition back = GridPosition.AtBackLine(flank);

                    if (units[front] is null && units[back] is null)
                    {
                        return front;
                    }
                }

                return null;
            }
            else if (unit.Attack.Reach.IsMelee)
            {
                return FindPosition(GridPosition.FrontLine) ??
                       FindPosition(GridPosition.BackLine);
            }
            else
            {
                return FindPosition(GridPosition.BackLine) ??
                       FindPosition(GridPosition.FrontLine);
            }

            GridPosition? FindPosition(int line)
            {
                for (int flank = 0; flank < GridPosition.FlankCount; flank++)
                {
                    GridPosition position = new(line, flank);

                    if (units[position] is null)
                    {
                        return position;
                    }
                }

                return null;
            }
        }
    }
}
