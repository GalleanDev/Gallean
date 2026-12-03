namespace Gallean.Engine;

internal static class WorldMovementCalculator
{
    public sealed record MovementProfile(
        UnitMoveAbility MoveAbility,
        bool IsWaterOnly,
        bool IsLeaderDead,
        bool IsThief,
        bool IsIllusion,
        bool IsRodPlanter);

    public static MovementProfile GetMovementProfile(WorldStack stack, IGameDefinitionProvider definitions)
    {
        (WorldUnit leader, GridPosition _, UnitDefinition leaderDefinition) = stack.GetLeader(definitions);
        LeaderAbility leaderAbilities = UnitStatsCalculator.GetLeaderAbilities(leaderDefinition, leader.Modifiers, definitions);

        UnitMoveAbility moveAbility = leaderDefinition.MoveAbility;

        foreach (UnitModifier modifier in leader.Modifiers)
        {
            UnitModifierDefinition modifierDefinition = definitions.GetUnitModifier(modifier.DefinitionId);

            moveAbility |= modifierDefinition.MoveAbility;
        }

        bool isWaterOnly = leaderDefinition.IsWaterOnly;
        bool leaderDead = !leader.IsAlive;
        bool isThief = leaderDefinition.LeaderCategory == UnitLeaderCategory.Thief;
        bool isIllusion = leaderDefinition.Category == UnitCategory.Illusion;
        bool isRodPlanter = leaderAbilities.HasFlag(LeaderAbility.Rod);

        return new MovementProfile(moveAbility, isWaterOnly, leaderDead, isThief, isIllusion, isRodPlanter);
    }

    public static int GetMovementCost(WorldMap map, WorldPosition position, MovementProfile profile)
    {
        WorldMapCell cell = map.GetCellAt(position);

        if (profile.IsWaterOnly)
        {
            return IsDeepWater(map, position) ? 2 : int.MaxValue;
        }
        else if (profile.IsLeaderDead)
        {
            if (cell.Terrain == WorldMapTerrain.Water)
            {
                return 12;
            }
            else
            {
                return cell.Feature switch
                {
                    WorldMapFeature.None => 4,
                    WorldMapFeature.Forest => 8,
                    WorldMapFeature.Mountain => int.MaxValue,
                    WorldMapFeature.Road => 4
                };
            }
        }
        else
        {
            if (cell.Terrain == WorldMapTerrain.Water)
            {
                return (profile.MoveAbility & UnitMoveAbility.Water) != 0 ? 2 : 6;
            }
            else
            {
                return cell.Feature switch
                {
                    WorldMapFeature.None => 2,
                    WorldMapFeature.Forest => (profile.MoveAbility & UnitMoveAbility.Forest) != 0 ? 2 : 4,
                    WorldMapFeature.Mountain => int.MaxValue,
                    WorldMapFeature.Road => (profile.MoveAbility & UnitMoveAbility.Plain) != 0 ? 2 : 1
                };
            }
        }
    }

    public static bool IsPassable(WorldMap map, WorldPosition position, MovementProfile profile)
    {
        return GetMovementCost(map, position, profile) != int.MaxValue;
    }

    public static bool CanBeginStep(int movementPoints, int stepCost, int totalCost)
    {
        if (stepCost > 0)
        {
            return totalCost < movementPoints;
        }
        else
        {
            return true;
        }
    }

    public static int GetActionCost(StackStats stackStats, GlobalVariables globals)
    {
        return (stackStats.MaxMovementPoints * globals.ActionMovementCostPercent + 99) / 100;
    }

    private static bool IsDeepWater(WorldMap map, WorldPosition position)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                WorldPosition tile = new(position.X + dx, position.Y + dy);

                if (map.IsValidPosition(tile) && map.GetCellAt(tile).Terrain != WorldMapTerrain.Water)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
