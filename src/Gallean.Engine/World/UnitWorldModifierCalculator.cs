using System.Collections.Immutable;
using System.Globalization;

namespace Gallean.Engine;

internal static class UnitWorldModifierCalculator
{
    private const int IdNumberLength = 4;

    public static WorldState UpdateUnitModifiers(WorldState state, IGameDefinitionProvider definitions)
    {
        WorldPlan plan = WorldPlan.For(state);
        WorldState result = state;

        foreach (WorldStack stack in state.Stacks.Values)
        {
            WorldMapCell cell = state.Map.GetCellAt(stack.Position);
            WorldFortification? fortification = plan.GetFortificationAt(stack.Position);
            WorldFootprint footprint = GetFootprint(stack, plan);
            UnitGrid<WorldUnit> units = UpdateUnitModifiers(stack.Units, stack.OwnerId, cell, fortification, footprint, stack.Equipment, state, definitions);

            if (!ReferenceEquals(units, stack.Units))
            {
                result = result with { Stacks = result.Stacks.SetItem(stack.Id, stack with { Units = units }) };
            }
        }

        foreach (WorldFortification fortification in state.Fortifications.Values)
        {
            WorldPlayerId? ownerId = FortificationCalculator.GetOwner(fortification);
            UnitGrid<WorldUnit> garrison = UpdateUnitModifiers(fortification.Garrison, ownerId, cell: null, fortification, fortification.Footprint, LeaderEquipment.Empty, state, definitions);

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
        IGameDefinitionProvider definitions)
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
                        int count = GetCount(worldModifier.Condition, unit, position, ownerId, cell, fortification, footprint, equipment, units, state, definitions);

                        for (int index = 0; index < count; index++)
                        {
                            worldModifiers = worldModifiers.Add(UnitModifier.FromWorld(worldModifier.ModifierId));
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
        IGameDefinitionProvider definitions)
    {
        return condition switch
        {
            UnitWorldModifierCondition.Lord lord => Count(ownerId is not null && GetLordCategory(ownerId.Value, state, definitions) == lord.Category),
            UnitWorldModifierCondition.Terrain terrain => Count(cell is not null && cell.Value.Terrain == terrain.Value),
            UnitWorldModifierCondition.OwnTerrain => Count(cell is not null && ownerId is not null && cell.Value.Terrain == GetNativeTerrain(ownerId.Value, state)),
            UnitWorldModifierCondition.Feature feature => Count(cell is not null && cell.Value.Feature == feature.Value),
            UnitWorldModifierCondition.Fortification => Count(fortification is WorldCapital or WorldCity),
            UnitWorldModifierCondition.Ruin => Count(fortification is WorldRuin),
            UnitWorldModifierCondition.Position value => Count(position == value.Value),
            UnitWorldModifierCondition.Nearby nearby => CountNearbyModifiers(nearby, ownerId, footprint, state),
            UnitWorldModifierCondition.NearbyRuin nearby => Count(HasNearbyRuin(nearby, fortification, footprint, state)),
            UnitWorldModifierCondition.NearbyFortification nearby => Count(HasNearbyFortification(nearby, fortification, footprint, state)),
            UnitWorldModifierCondition.NearbyResourceNode nearby => CountNearbyResourceNodes(nearby, footprint, state),
            UnitWorldModifierCondition.EquipmentItem value => Count(HasEquipmentItem(equipment, value)),
            UnitWorldModifierCondition.EquipmentOccupied value => Count(equipment[value.Slot] is not null),
            UnitWorldModifierCondition.EquipmentEmpty value => Count(equipment[value.Slot] is null && CanUseEquipment(units, value.Slot, definitions)),
            UnitWorldModifierCondition.Pick value => Count(GetIdNumber(unit.Id) % value.Count == value.Index)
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
    }

    private static int GetIdNumber(WorldUnitId id)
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

    private static bool HasEquipmentItem(LeaderEquipment equipment, UnitWorldModifierCondition.EquipmentItem condition)
    {
        WorldItem? item = equipment[condition.Slot];

        return item is not null && item.DefinitionId == condition.ItemId;
    }

    private static bool CanUseEquipment(UnitGrid<WorldUnit> units, LeaderEquipmentSlot slot, IGameDefinitionProvider definitions)
    {
        foreach ((WorldUnit unit, _) in units.GetUnits())
        {
            UnitDefinition definition = definitions.GetUnit(unit.DefinitionId);

            if (definition.Leadership is > 0)
            {
                ImmutableArray<UnitModifier> modifiers = unit.Modifiers.RemoveAll(modifier => modifier.Source is UnitModifierSource.World);
                LeaderAbility abilities = UnitStatsCalculator.GetLeaderAbilities(definition, modifiers, definitions);

                if (LeaderEquipmentCalculator.CanUse(slot, abilities))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int CountNearbyModifiers(
        UnitWorldModifierCondition.Nearby nearby,
        WorldPlayerId? ownerId,
        WorldFootprint footprint,
        WorldState state)
    {
        WorldPlan plan = WorldPlan.For(state);
        int count = 0;

        foreach (WorldStack stack in state.Stacks.Values)
        {
            WorldFootprint stackFootprint = GetFootprint(stack, plan);

            if (IsNearby(nearby, ownerId, footprint, stack.OwnerId, stackFootprint, state))
            {
                count += CountModifiers(stack.Units, nearby.ModifierId);
            }
        }

        foreach (WorldFortification fortification in state.Fortifications.Values)
        {
            WorldPlayerId? fortificationOwnerId = FortificationCalculator.GetOwner(fortification);

            if (IsNearby(nearby, ownerId, footprint, fortificationOwnerId, fortification.Footprint, state))
            {
                count += CountModifiers(fortification.Garrison, nearby.ModifierId);
            }
        }

        return count;
    }

    private static bool IsNearby(
        UnitWorldModifierCondition.Nearby nearby,
        WorldPlayerId? ownerId,
        WorldFootprint footprint,
        WorldPlayerId? otherOwnerId,
        WorldFootprint otherFootprint,
        WorldState state)
    {
        if (GetDistance(footprint, otherFootprint) <= nearby.Radius)
        {
            return IsHostile() == nearby.IsHostile;
        }
        else
        {
            return false;
        }

        bool IsHostile()
        {
            if (ownerId is null || otherOwnerId is null)
            {
                return true;
            }
            else
            {
                return DiplomacyCalculator.IsHostile(state, ownerId.Value, otherOwnerId.Value);
            }
        }
    }

    private static bool HasNearbyRuin(
        UnitWorldModifierCondition.NearbyRuin nearby,
        WorldFortification? fortification,
        WorldFootprint footprint,
        WorldState state)
    {
        foreach (WorldFortification other in state.Fortifications.Values)
        {
            if (other is WorldRuin { LooterId: null } &&
                (fortification is null || other.Id != fortification.Id) &&
                GetDistance(footprint, other.Footprint) <= nearby.Radius)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasNearbyFortification(
        UnitWorldModifierCondition.NearbyFortification nearby,
        WorldFortification? fortification,
        WorldFootprint footprint,
        WorldState state)
    {
        foreach (WorldFortification other in state.Fortifications.Values)
        {
            if (other is WorldCapital or WorldCity &&
                (fortification is null || other.Id != fortification.Id) &&
                GetDistance(footprint, other.Footprint) <= nearby.Radius)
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
                count += unit.Modifiers.Count(modifier => modifier.DefinitionId == modifierId);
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
