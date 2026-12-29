namespace Gallean.Engine;

internal static class RodCalculator
{
    public static bool CanPlant(WorldState state, WorldPlayerId playerId, WorldPosition position, GlobalVariables globals)
    {
        foreach (WorldRod rod in state.Rods.Values)
        {
            if (rod.Position.GetDistance(position) <= globals.RodSpacingRange)
            {
                return false;
            }
        }

        WorldPlan plan = WorldPlan.For(state);

        if (!plan.CanPlaceRodAt(position))
        {
            return false;
        }

        WorldPlayerId? landOwnerId = plan.GetLandOwner(position);

        if (landOwnerId is null || landOwnerId == playerId)
        {
            return true;
        }
        else
        {
            WorldRelation relation = DiplomacyCalculator.GetRelation(state, playerId, landOwnerId.Value);

            return !relation.Alliance;
        }
    }
}
