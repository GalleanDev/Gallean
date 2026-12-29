using System.Collections.Immutable;
using System.Globalization;

namespace Gallean.Engine;

internal static class UnitWorldModifierCalculator
{
    private const int IdNumberLength = 4;
    private const int PercentMax = 100;
    private const int IgnoreModeInverted = 1;
    private const int IgnoreModeDisabled = 2;

    public static WorldState UpdateUnitModifiers(WorldState state, IGameDefinitionProvider definitions, IGameScenarioProvider scenario, GlobalVariables globals)
    {
        WorldPlan plan = WorldPlan.For(state);
        WorldState result = state;

        foreach (WorldStack stack in state.Stacks.Values)
        {
            WorldMapCell cell = state.Map.GetCellAt(stack.Position);
            WorldFortification? fortification = plan.GetFortificationAt(stack.Position);
            WorldFootprint footprint = GetFootprint(stack, plan);
            UnitGrid<WorldUnit> units = UpdateUnitModifiers(stack.Units, stack.OwnerId, cell, fortification, footprint, stack.Equipment, state, definitions, scenario, globals);

            if (!ReferenceEquals(units, stack.Units))
            {
                result = result with { Stacks = result.Stacks.SetItem(stack.Id, stack with { Units = units }) };
            }
        }

        foreach (WorldFortification fortification in state.Fortifications.Values)
        {
            WorldPlayerId? ownerId = FortificationCalculator.GetOwner(fortification);
            UnitGrid<WorldUnit> garrison = UpdateUnitModifiers(fortification.Garrison, ownerId, cell: null, fortification, fortification.Footprint, LeaderEquipment.Empty, state, definitions, scenario, globals);

            if (!ReferenceEquals(garrison, fortification.Garrison))
            {
                result = result with { Fortifications = result.Fortifications.SetItem(fortification.Id, fortification with { Garrison = garrison }) };
            }
        }

        return result;
    }

    private static UnitGrid<WorldUnit> UpdateUnitModifiers(
        UnitGrid<WorldUnit> units,
        WorldPlayerId? ownerId,
        WorldMapCell? cell,
        WorldFortification? fortification,
        WorldFootprint footprint,
        LeaderEquipment equipment,
        WorldState state,
        IGameDefinitionProvider definitions,
        IGameScenarioProvider scenario,
        GlobalVariables globals)
    {
        UnitGrid<WorldUnit> result = units;

        foreach ((WorldUnit unit, GridPosition position) in units.GetUnits())
        {
            ImmutableArray<UnitModifier> worldModifiers = [];

            foreach (UnitModifier modifier in unit.Modifiers)
            {
                if (modifier.Source is not (UnitModifierSource.Group or UnitModifierSource.World))
                {
                    UnitModifierDefinition definition = definitions.GetUnitModifier(modifier.DefinitionId);

                    foreach (UnitWorldModifier worldModifier in definition.WorldModifiers)
                    {
                        int count = GetCount(worldModifier.Condition, unit, position, ownerId, cell, fortification, footprint, equipment, units, state, definitions, scenario, globals);

                        if (count > 0)
                        {
                            UnitModifier unitModifier = UnitModifier.FromWorld(worldModifier.ModifierId) with
                            {
                                Multiplier = GetMultiplier(worldModifier.Condition, ownerId, state, scenario)
                            };

                            for (int index = 0; index < count; index++)
                            {
                                worldModifiers = worldModifiers.Add(unitModifier);
                            }
                        }
                    }
                }
            }

            if (!HasWorldModifiers(unit.Modifiers, worldModifiers))
            {
                result = result.Replace(unit, unit with { Modifiers = SetWorldModifiers(unit.Modifiers, worldModifiers) });
            }
        }

        return result;
    }

    private static int GetCount(
        UnitWorldModifierCondition condition,
        WorldUnit unit,
        GridPosition position,
        WorldPlayerId? ownerId,
        WorldMapCell? cell,
        WorldFortification? fortification,
        WorldFootprint footprint,
        LeaderEquipment equipment,
        UnitGrid<WorldUnit> units,
        WorldState state,
        IGameDefinitionProvider definitions,
        IGameScenarioProvider scenario,
        GlobalVariables globals)
    {
        return condition switch
        {
            UnitWorldModifierCondition.Lord data => Count(ownerId is not null && GetLordCategory(ownerId.Value, state, definitions) == data.Category),
            UnitWorldModifierCondition.Terrain data => Count(cell is not null && cell.Value.Terrain == data.Value),
            UnitWorldModifierCondition.OwnTerrain => Count(cell is not null && ownerId is not null && cell.Value.Terrain == GetNativeTerrain(ownerId.Value, state)),
            UnitWorldModifierCondition.Feature data => Count(cell is not null && cell.Value.Feature == data.Value),
            UnitWorldModifierCondition.Fortification data => Count(IsFortification(data, fortification, state)),
            UnitWorldModifierCondition.Ruin => Count(fortification is WorldRuin),
            UnitWorldModifierCondition.Position data => Count(position == data.Value),
            UnitWorldModifierCondition.Nearby data => CountNearbyModifiers(data, ownerId, footprint, state),
            UnitWorldModifierCondition.NearbyRuin data => Count(HasNearbyRuin(data, fortification, footprint, state)),
            UnitWorldModifierCondition.NearbyFortification data => Count(HasNearbyFortification(data, fortification, footprint, state)),
            UnitWorldModifierCondition.NearbyResourceNode data => CountNearbyResourceNodes(data, footprint, state),
            UnitWorldModifierCondition.EquipmentItem data => CountEquipmentItems(data, equipment),
            UnitWorldModifierCondition.EquipmentOccupied data => CountOccupiedEquipment(data, equipment),
            UnitWorldModifierCondition.EquipmentEmpty data => CountEmptyEquipment(data, equipment, units, definitions),
            UnitWorldModifierCondition.EquipmentValue data => Count(LeaderEquipmentCalculator.GetGoldValue(equipment, data.Slots, definitions) >= data.Gold),
            UnitWorldModifierCondition.Pick data => Count(GetIdNumber(unit.Id) % data.Count == data.Index),
            UnitWorldModifierCondition.TotalExperience data => Count(GetTotalExperience(unit, definitions) >= data.Value),
            UnitWorldModifierCondition.ScenarioVariable data => Count(GetBonus(data, ownerId, state, scenario) != 0 && !IsIgnored(data, unit, ownerId, state, scenario, globals))
        };

        static int Count(bool value)
        {
            if (value)
            {
                return 1;
            }
            else
            {
                return 0;
            }
        }

        static int GetIdNumber(WorldUnitId id)
        {
            string value = id.Value;
            int start = value.Length;

            while (start > 0 && value.Length - start < IdNumberLength && char.IsAsciiHexDigit(value[start - 1]))
            {
                start--;
            }

            if (start < value.Length)
            {
                return int.Parse(value.AsSpan(start), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            }
            else
            {
                return 0;
            }
        }
    }

    private static int GetTotalExperience(WorldUnit unit, IGameDefinitionProvider definitions)
    {
        UnitDefinition definition = definitions.GetUnit(unit.DefinitionId);

        return UnitExperienceCalculator.GetTotalExperience(definition, unit.Level, unit.Experience, definitions);
    }

    private static int? GetMultiplier(
        UnitWorldModifierCondition condition,
        WorldPlayerId? ownerId,
        WorldState state,
        IGameScenarioProvider scenario)
    {
        if (condition is UnitWorldModifierCondition.ScenarioVariable data)
        {
            return GetBonus(data, ownerId, state, scenario);
        }
        else
        {
            return null;
        }
    }

    private static int GetBonus(
        UnitWorldModifierCondition.ScenarioVariable condition,
        WorldPlayerId? ownerId,
        WorldState state,
        IGameScenarioProvider scenario)
    {
        int value = ScenarioVariableCalculator.FindRaceValue(GetRace(ownerId, state), condition.Name, state, scenario) ?? PercentMax;

        return value - PercentMax;
    }

    private static bool IsIgnored(
        UnitWorldModifierCondition.ScenarioVariable condition,
        WorldUnit unit,
        WorldPlayerId? ownerId,
        WorldState state,
        IGameScenarioProvider scenario,
        GlobalVariables globals)
    {
        bool isIgnored = HasAnyModifier(unit, condition.IgnoredByModifierIds);

        return ScenarioVariableCalculator.FindRaceValue(GetRace(ownerId, state), globals.ScenarioVariableNames.IgnoreMode, state, scenario) switch
        {
            IgnoreModeInverted => !isIgnored,
            IgnoreModeDisabled => false,
            _ => isIgnored
        };
    }

    private static bool HasAnyModifier(WorldUnit unit, ImmutableArray<UnitModifierDefinitionId> modifierIds)
    {
        foreach (UnitModifier modifier in unit.Modifiers)
        {
            if (modifierIds.Contains(modifier.DefinitionId))
            {
                return true;
            }
        }

        return false;
    }

    private static WorldRace GetRace(WorldPlayerId? ownerId, WorldState state)
    {
        if (ownerId is not null)
        {
            return state.Players[ownerId.Value].Race;
        }
        else
        {
            return WorldRace.Neutral;
        }
    }

    private static bool IsFortification(UnitWorldModifierCondition.Fortification condition, WorldFortification? fortification, WorldState state)
    {
        if (fortification is WorldCapital or WorldCity)
        {
            WorldPlayerId? fortificationOwnerId = FortificationCalculator.GetOwner(fortification);

            return condition.OwnerRace is null || GetRace(fortificationOwnerId, state) == condition.OwnerRace;
        }
        else
        {
            return false;
        }
    }

    private static int CountEquipmentItems(UnitWorldModifierCondition.EquipmentItem condition, LeaderEquipment equipment)
    {
        int count = 0;

        foreach (LeaderEquipmentSlot slot in condition.Slots)
        {
            WorldItem? item = equipment[slot];

            if (item is not null && item.DefinitionId == condition.ItemId)
            {
                count++;
            }
        }

        return count;
    }

    private static int CountOccupiedEquipment(UnitWorldModifierCondition.EquipmentOccupied condition, LeaderEquipment equipment)
    {
        int count = 0;

        foreach (LeaderEquipmentSlot slot in condition.Slots)
        {
            if (equipment[slot] is not null)
            {
                count++;
            }
        }

        return count;
    }

    private static int CountEmptyEquipment(
        UnitWorldModifierCondition.EquipmentEmpty condition,
        LeaderEquipment equipment,
        UnitGrid<WorldUnit> units,
        IGameDefinitionProvider definitions)
    {
        int count = 0;

        foreach (LeaderEquipmentSlot slot in condition.Slots)
        {
            if (equipment[slot] is null && CanUseEquipment(units, slot, definitions))
            {
                count++;
            }
        }

        return count;
    }

    private static bool CanUseEquipment(UnitGrid<WorldUnit> units, LeaderEquipmentSlot slot, IGameDefinitionProvider definitions)
    {
        foreach ((WorldUnit unit, _) in units.GetUnits())
        {
            UnitDefinition definition = definitions.GetUnit(unit.DefinitionId);

            if (definition.Leadership is > 0)
            {
                ImmutableArray<UnitModifier> modifiers = unit.Modifiers.RemoveAll(modifier => modifier.Source is UnitModifierSource.World);
                LeaderAbility abilities = UnitStatsCalculator.GetLeaderAbilities(definition, unit.Level, modifiers, definitions);

                if (LeaderEquipmentCalculator.CanUse(slot, abilities))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int CountNearbyModifiers(
        UnitWorldModifierCondition.Nearby condition,
        WorldPlayerId? ownerId,
        WorldFootprint footprint,
        WorldState state)
    {
        WorldPlan plan = WorldPlan.For(state);
        int count = 0;

        foreach (WorldStack stack in plan.GetStacksWithModifier(condition.ModifierId))
        {
            WorldFootprint stackFootprint = GetFootprint(stack, plan);

            if (IsNearby(condition, ownerId, footprint, stack.OwnerId, stackFootprint, state))
            {
                count += CountModifiers(stack.Units, condition.ModifierId);
            }
        }

        foreach (WorldFortification fortification in plan.GetFortificationsWithModifier(condition.ModifierId))
        {
            WorldPlayerId? fortificationOwnerId = FortificationCalculator.GetOwner(fortification);

            if (IsNearby(condition, ownerId, footprint, fortificationOwnerId, fortification.Footprint, state))
            {
                count += CountModifiers(fortification.Garrison, condition.ModifierId);
            }
        }

        return count;
    }

    private static bool IsNearby(
        UnitWorldModifierCondition.Nearby condition,
        WorldPlayerId? ownerId,
        WorldFootprint footprint,
        WorldPlayerId? otherOwnerId,
        WorldFootprint otherFootprint,
        WorldState state)
    {
        if (GetDistance(footprint, otherFootprint) <= condition.Radius)
        {
            return IsHostile() == condition.IsHostile;
        }
        else
        {
            return false;
        }

        bool IsHostile()
        {
            if (ownerId is not null && otherOwnerId is not null)
            {
                return DiplomacyCalculator.IsHostile(state, ownerId.Value, otherOwnerId.Value);
            }
            else
            {
                return GetRace(ownerId, state) != GetRace(otherOwnerId, state);
            }
        }
    }

    private static bool HasNearbyRuin(
        UnitWorldModifierCondition.NearbyRuin condition,
        WorldFortification? fortification,
        WorldFootprint footprint,
        WorldState state)
    {
        foreach (WorldFortification other in state.Fortifications.Values)
        {
            if (other is WorldRuin { LooterId: null } &&
                (fortification is null || other.Id != fortification.Id) &&
                GetDistance(footprint, other.Footprint) <= condition.Radius)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasNearbyFortification(
        UnitWorldModifierCondition.NearbyFortification condition,
        WorldFortification? fortification,
        WorldFootprint footprint,
        WorldState state)
    {
        foreach (WorldFortification other in state.Fortifications.Values)
        {
            if (other is WorldCapital or WorldCity &&
                (fortification is null || other.Id != fortification.Id) &&
                GetDistance(footprint, other.Footprint) <= condition.Radius)
            {
                return true;
            }
        }

        return false;
    }

    private static int CountNearbyResourceNodes(
        UnitWorldModifierCondition.NearbyResourceNode nearby,
        WorldFootprint footprint,
        WorldState state)
    {
        int count = 0;

        foreach (WorldResourceNode node in state.ResourceNodes.Values)
        {
            WorldFootprint nodeFootprint = new(node.Position, 1, 1);

            if (GetDistance(footprint, nodeFootprint) <= nearby.Radius)
            {
                count++;
            }
        }

        return count;
    }

    private static WorldFootprint GetFootprint(WorldStack stack, WorldPlan plan)
    {
        WorldFortification? fortification = plan.GetFortificationAt(stack.Position);

        if (fortification is null)
        {
            return new WorldFootprint(stack.Position, 1, 1);
        }
        else
        {
            return fortification.Footprint;
        }
    }

    private static int GetDistance(WorldFootprint footprint, WorldFootprint other)
    {
        int right = footprint.TopLeft.X + footprint.Width - 1;
        int bottom = footprint.TopLeft.Y + footprint.Height - 1;
        int otherRight = other.TopLeft.X + other.Width - 1;
        int otherBottom = other.TopLeft.Y + other.Height - 1;
        int horizontal = Math.Max(other.TopLeft.X - right, footprint.TopLeft.X - otherRight);
        int vertical = Math.Max(other.TopLeft.Y - bottom, footprint.TopLeft.Y - otherBottom);

        return Math.Max(0, Math.Max(horizontal, vertical));
    }

    private static int CountModifiers(UnitGrid<WorldUnit> units, UnitModifierDefinitionId modifierId)
    {
        int count = 0;

        foreach ((WorldUnit unit, _) in units.GetUnits())
        {
            if (unit.IsAlive)
            {
                foreach (UnitModifier modifier in unit.Modifiers)
                {
                    if (modifier.DefinitionId == modifierId)
                    {
                        count++;
                    }
                }
            }
        }

        return count;
    }

    private static WorldMapTerrain GetNativeTerrain(WorldPlayerId playerId, WorldState state)
    {
        WorldPlayer player = state.Players[playerId];

        return WorldHelpers.GetNativeTerrain(player.Race);
    }

    private static LordCategory GetLordCategory(WorldPlayerId playerId, WorldState state, IGameDefinitionProvider definitions)
    {
        WorldPlayer player = state.Players[playerId];
        LordDefinition lord = definitions.GetLord(player.LordId);

        return lord.Category;
    }

    private static bool HasWorldModifiers(ImmutableArray<UnitModifier> modifiers, ImmutableArray<UnitModifier> worldModifiers)
    {
        int count = 0;

        foreach (UnitModifier modifier in modifiers)
        {
            if (modifier.Source is UnitModifierSource.World)
            {
                if (count == worldModifiers.Length || modifier != worldModifiers[count])
                {
                    return false;
                }

                count++;
            }
        }

        return count == worldModifiers.Length;
    }

    private static ImmutableArray<UnitModifier> SetWorldModifiers(ImmutableArray<UnitModifier> modifiers, ImmutableArray<UnitModifier> worldModifiers)
    {
        return modifiers
            .RemoveAll(modifier => modifier.Source is UnitModifierSource.World)
            .AddRange(worldModifiers);
    }
}
