using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Gallean.Engine;

internal static class WorldUnitGroupCalculator
{
    private sealed record UnitPlacement(
        WorldUnit Unit,
        WorldUnitGroup Group,
        GridPosition Position);

    public static bool TryTransferUnit(
        WorldState state,
        IEngineContext context,
        WorldUnitGroup source,
        WorldUnitGroup target,
        WorldUnitId unitId,
        GridPosition targetPosition,
        [NotNullWhen(true)] out WorldState? newState,
        [NotNullWhen(false)] out WorldCommandError? error)
    {
        newState = null;

        IGameDefinitionProvider definitions = context.Definitions;

        if (!UnitGrid<WorldUnit>.IsValidPosition(targetPosition))
        {
            error = WorldCommandError.InvalidUnitPosition;
            return false;
        }

        UnitGrid<WorldUnit> sourceUnits = GetUnits(state, source);
        UnitGrid<WorldUnit> targetUnits = GetUnits(state, target);

        if (!sourceUnits.TryGetUnit(unitId, out (WorldUnit Unit, GridPosition Position) moved))
        {
            error = WorldCommandError.UnitNotFound;
            return false;
        }

        ImmutableArray<UnitPlacement> placements = PlanSwap(
            definitions,
            source,
            sourceUnits,
            target,
            targetUnits,
            moved.Unit,
            moved.Position,
            targetPosition);

        if (HasLeader(definitions, placements))
        {
            error = WorldCommandError.LeaderTransferForbidden;
            return false;
        }

        if (!TryBuildGroup(state, context, source, sourceUnits, placements, out UnitGrid<WorldUnit>? newSourceUnits, out error))
        {
            return false;
        }

        if (!TryBuildGroup(state, context, target, targetUnits, placements, out UnitGrid<WorldUnit>? newTargetUnits, out error))
        {
            return false;
        }

        LeaderEquipment sourceEquipment = GetEquipment(state, source);
        newState = WithUnits(
            state, source,
            LeaderEquipmentCalculator.UpdateUnitModifiers(newSourceUnits, sourceEquipment, definitions));

        LeaderEquipment targetEquipment = GetEquipment(state, target);
        newState = WithUnits(
            newState, target,
            LeaderEquipmentCalculator.UpdateUnitModifiers(newTargetUnits, targetEquipment, definitions));

        newState = UnitWorldModifierCalculator.UpdateUnitModifiers(newState, definitions, context.Scenario, context.Globals);
        newState = UnitGroupModifierCalculator.UpdateUnitModifiers(newState, definitions);
        newState = FortificationCalculator.UpdateUnitModifiers(newState, definitions);

        error = null;
        return true;
    }

    public static bool TryRepositionUnit(
        WorldState state,
        IEngineContext context,
        WorldUnitGroup group,
        WorldUnitId unitId,
        GridPosition targetPosition,
        [NotNullWhen(true)] out WorldState? newState,
        [NotNullWhen(false)] out WorldCommandError? error)
    {
        newState = null;

        IGameDefinitionProvider definitions = context.Definitions;

        if (!UnitGrid<WorldUnit>.IsValidPosition(targetPosition))
        {
            error = WorldCommandError.InvalidUnitPosition;
            return false;
        }

        UnitGrid<WorldUnit> units = GetUnits(state, group);

        if (!units.TryGetUnit(unitId, out (WorldUnit Unit, GridPosition Position) moved))
        {
            error = WorldCommandError.UnitNotFound;
            return false;
        }

        ImmutableArray<UnitPlacement> placements = PlanSwap(
            definitions,
            group,
            units,
            group,
            units,
            moved.Unit,
            moved.Position,
            targetPosition);

        if (!TryBuildGroup(state, context, group, units, placements, out UnitGrid<WorldUnit>? newUnits, out error))
        {
            return false;
        }

        newState = WithUnits(state, group, newUnits);
        newState = UnitWorldModifierCalculator.UpdateUnitModifiers(newState, definitions, context.Scenario, context.Globals);
        newState = UnitGroupModifierCalculator.UpdateUnitModifiers(newState, definitions);

        return true;
    }

    public static bool TryGetCity(
        WorldState state,
        WorldUnitGroup group,
        [NotNullWhen(true)] out WorldFortification? city,
        [NotNullWhen(false)] out WorldCommandError? error)
    {
        return group switch
        {
            WorldUnitGroup.Stack stack => TryGetStackCity(state, stack.StackId, out city, out error),
            WorldUnitGroup.Fortification fortification => TryGetGarrisonCity(state, fortification.FortificationId, out city, out error)
        };
    }

    public static UnitGrid<WorldUnit> GetUnits(WorldState state, WorldUnitGroup group)
    {
        return group switch
        {
            WorldUnitGroup.Stack data => state.Stacks[data.StackId].Units,
            WorldUnitGroup.Fortification data => state.Fortifications[data.FortificationId].Garrison
        };
    }

    public static LeaderEquipment GetEquipment(WorldState state, WorldUnitGroup group)
    {
        return group switch
        {
            WorldUnitGroup.Stack data => state.Stacks[data.StackId].Equipment,
            WorldUnitGroup.Fortification => LeaderEquipment.Empty
        };
    }

    public static WorldPlayerId? GetOwner(WorldState state, WorldUnitGroup group)
    {
        return group switch
        {
            WorldUnitGroup.Stack data => state.Stacks[data.StackId].OwnerId,
            WorldUnitGroup.Fortification data => FortificationCalculator.GetOwner(state.Fortifications[data.FortificationId])
        };
    }

    public static WorldInventory GetInventory(WorldState state, WorldUnitGroup group)
    {
        return group switch
        {
            WorldUnitGroup.Stack data => state.Stacks[data.StackId].Inventory,
            WorldUnitGroup.Fortification data => state.Fortifications[data.FortificationId].Inventory
        };
    }

    public static WorldState WithUnits(WorldState state, WorldUnitGroup group, UnitGrid<WorldUnit> units)
    {
        return group switch
        {
            WorldUnitGroup.Stack stack => WithStackUnits(state, stack.StackId, units),
            WorldUnitGroup.Fortification fortification => WithGarrison(state, fortification.FortificationId, units)
        };
    }

    public static WorldState WithInventory(WorldState state, WorldUnitGroup group, WorldInventory inventory)
    {
        return group switch
        {
            WorldUnitGroup.Stack stack => WithStackInventory(state, stack.StackId, inventory),
            WorldUnitGroup.Fortification fortification => WithFortificationInventory(state, fortification.FortificationId, inventory)
        };
    }

    private static bool TryGetStackCity(
        WorldState state,
        WorldStackId stackId,
        [NotNullWhen(true)] out WorldFortification? city,
        [NotNullWhen(false)] out WorldCommandError? error)
    {
        city = null;

        if (!WorldCommandHelpers.TryGetCurrentPlayerStack(state, stackId, out WorldStack? stack))
        {
            error = WorldCommandError.StackNotFound;
            return false;
        }

        WorldPlan plan = WorldPlan.For(state);
        WorldFortification? fortification = plan.GetFortificationAt(stack.Position);

        if (fortification is not (WorldCity or WorldCapital))
        {
            error = WorldCommandError.StackNotInCity;
            return false;
        }

        if (FortificationCalculator.GetOwner(fortification) != stack.OwnerId)
        {
            error = WorldCommandError.StackNotInCity;
            return false;
        }

        if (FortificationCalculator.IsRioting(fortification))
        {
            error = WorldCommandError.CityRioting;
            return false;
        }

        city = fortification;
        error = null;

        return true;
    }

    private static bool TryGetGarrisonCity(
        WorldState state,
        WorldFortificationId fortificationId,
        [NotNullWhen(true)] out WorldFortification? city,
        [NotNullWhen(false)] out WorldCommandError? error)
    {
        city = null;

        if (!WorldCommandHelpers.TryGetCurrentPlayerFortification(state, fortificationId, out WorldFortification? fortification))
        {
            error = WorldCommandError.GarrisonNotFound;
            return false;
        }

        if (fortification is not (WorldCity or WorldCapital))
        {
            error = WorldCommandError.GarrisonNotFound;
            return false;
        }

        if (FortificationCalculator.IsRioting(fortification))
        {
            error = WorldCommandError.CityRioting;
            return false;
        }

        city = fortification;
        error = null;

        return true;
    }

    private static WorldState WithStackUnits(WorldState state, WorldStackId stackId, UnitGrid<WorldUnit> units)
    {
        WorldStack stack = state.Stacks[stackId];

        return state with { Stacks = state.Stacks.SetItem(stack.Id, stack with { Units = units }) };
    }

    private static WorldState WithGarrison(WorldState state, WorldFortificationId fortificationId, UnitGrid<WorldUnit> units)
    {
        WorldFortification fortification = state.Fortifications[fortificationId];

        return state with { Fortifications = state.Fortifications.SetItem(fortification.Id, fortification with { Garrison = units }) };
    }

    private static WorldState WithStackInventory(WorldState state, WorldStackId stackId, WorldInventory inventory)
    {
        WorldStack stack = state.Stacks[stackId];

        return state with { Stacks = state.Stacks.SetItem(stack.Id, stack with { Inventory = inventory }) };
    }

    private static WorldState WithFortificationInventory(WorldState state, WorldFortificationId fortificationId, WorldInventory inventory)
    {
        WorldFortification fortification = state.Fortifications[fortificationId];

        return state with { Fortifications = state.Fortifications.SetItem(fortification.Id, fortification with { Inventory = inventory }) };
    }

    private static ImmutableArray<UnitPlacement> PlanSwap(
        IGameDefinitionProvider definitions,
        WorldUnitGroup source,
        UnitGrid<WorldUnit> sourceUnits,
        WorldUnitGroup target,
        UnitGrid<WorldUnit> targetUnits,
        WorldUnit movedUnit,
        GridPosition sourcePosition,
        GridPosition targetPosition)
    {
        if (definitions.GetUnit(movedUnit.DefinitionId).IsLarge || targetUnits.IsLargeAt(targetPosition))
        {
            return PlanFlankSwap(definitions, source, sourceUnits, target, targetUnits, movedUnit, sourcePosition, targetPosition);
        }
        else
        {
            return PlanSlotSwap(source, target, targetUnits, movedUnit, sourcePosition, targetPosition);
        }
    }

    private static ImmutableArray<UnitPlacement> PlanSlotSwap(
        WorldUnitGroup source,
        WorldUnitGroup target,
        UnitGrid<WorldUnit> targetUnits,
        WorldUnit movedUnit,
        GridPosition sourcePosition,
        GridPosition targetPosition)
    {
        WorldUnit? targetUnit = targetUnits[targetPosition];

        if (targetUnit is null || targetUnit.Id == movedUnit.Id)
        {
            return [new UnitPlacement(movedUnit, target, targetPosition)];
        }
        else
        {
            return
            [
                new UnitPlacement(movedUnit, target, targetPosition),
                new UnitPlacement(targetUnit, source, sourcePosition)
            ];
        }
    }

    private static ImmutableArray<UnitPlacement> PlanFlankSwap(
        IGameDefinitionProvider definitions,
        WorldUnitGroup source,
        UnitGrid<WorldUnit> sourceUnits,
        WorldUnitGroup target,
        UnitGrid<WorldUnit> targetUnits,
        WorldUnit movedUnit,
        GridPosition sourcePosition,
        GridPosition targetPosition)
    {
        ImmutableArray<UnitPlacement>.Builder placements = ImmutableArray.CreateBuilder<UnitPlacement>();

        placements.Add(new UnitPlacement(movedUnit, target, targetPosition));

        if (!definitions.GetUnit(movedUnit.DefinitionId).IsLarge)
        {
            WorldUnit? flankUnit = sourceUnits[GetOppositeLinePosition(sourcePosition)];

            if (flankUnit is not null)
            {
                placements.Add(new UnitPlacement(flankUnit, target, GetOppositeLinePosition(targetPosition)));
            }
        }

        foreach ((WorldUnit unit, GridPosition position) in targetUnits.GetUnits())
        {
            if (position.Flank == targetPosition.Flank && unit.Id != movedUnit.Id)
            {
                placements.Add(new UnitPlacement(unit, source, new GridPosition(position.Line, sourcePosition.Flank)));
            }
        }

        return placements.ToImmutable();
    }

    private static GridPosition GetOppositeLinePosition(GridPosition position)
    {
        if (position.IsFrontLine)
        {
            return GridPosition.AtBackLine(position.Flank);
        }
        else
        {
            return GridPosition.AtFrontLine(position.Flank);
        }
    }

    private static bool HasLeader(IGameDefinitionProvider definitions, ImmutableArray<UnitPlacement> placements)
    {
        foreach (UnitPlacement placement in placements)
        {
            if (definitions.GetUnit(placement.Unit.DefinitionId).Leadership is > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryBuildGroup(
        WorldState state,
        IEngineContext context,
        WorldUnitGroup group,
        UnitGrid<WorldUnit> units,
        ImmutableArray<UnitPlacement> placements,
        [NotNullWhen(true)] out UnitGrid<WorldUnit>? newUnits,
        [NotNullWhen(false)] out WorldCommandError? error)
    {
        if (!TryPlaceUnits(context.Definitions, group, units, placements, out UnitGrid<WorldUnit>? placedUnits))
        {
            newUnits = null;
            error = WorldCommandError.TargetOccupied;
            return false;
        }

        if (group is WorldUnitGroup.Fortification)
        {
            WorldGarrisonBuilder builder = CreateGarrisonBuilder(state, context, group, units);

            foreach ((WorldUnit unit, GridPosition position) in placedUnits.GetUnits())
            {
                builder.PlaceUnit(unit, position);
            }

            return builder.TryBuild(out newUnits, out error);
        }
        else if (HasNewUnits(group, units, placements))
        {
            WorldStackBuilder builder = new(context.Definitions);

            foreach ((WorldUnit unit, GridPosition position) in placedUnits.GetUnits())
            {
                builder.PlaceUnit(unit, position);
            }

            return builder.TryBuild(out newUnits, out error);
        }
        else
        {
            newUnits = placedUnits;
            error = null;
            return true;
        }
    }

    private static bool TryPlaceUnits(
        IGameDefinitionProvider definitions,
        WorldUnitGroup group,
        UnitGrid<WorldUnit> units,
        ImmutableArray<UnitPlacement> placements,
        [NotNullWhen(true)] out UnitGrid<WorldUnit>? result)
    {
        UnitGrid<WorldUnit>.Builder builder = new();

        foreach ((WorldUnit unit, GridPosition position) in units.GetUnits())
        {
            if (!FindUnit(placements, unit))
            {
                if (!builder.TryPlace(unit, position, definitions.GetUnit(unit.DefinitionId).IsLarge))
                {
                    result = null;
                    return false;
                }
            }
        }

        foreach (UnitPlacement placement in placements)
        {
            if (placement.Group == group)
            {
                if (!builder.TryPlace(placement.Unit, placement.Position, definitions.GetUnit(placement.Unit.DefinitionId).IsLarge))
                {
                    result = null;
                    return false;
                }
            }
        }

        result = builder.Build();
        return true;
    }

    private static bool HasNewUnits(WorldUnitGroup group, UnitGrid<WorldUnit> units, ImmutableArray<UnitPlacement> placements)
    {
        foreach (UnitPlacement placement in placements)
        {
            if (placement.Group == group && !units.TryGetUnit(placement.Unit.Id, out _))
            {
                return true;
            }
        }

        return false;
    }

    private static WorldGarrisonBuilder CreateGarrisonBuilder(
        WorldState state,
        IEngineContext context,
        WorldUnitGroup group,
        UnitGrid<WorldUnit> units)
    {
        WorldUnitGroup.Fortification fortificationGroup = (WorldUnitGroup.Fortification)group;
        WorldFortification fortification = state.Fortifications[fortificationGroup.FortificationId];
        int capacity = GarrisonCalculator.GetTotalCapacity(fortification, context.Globals);

        return new WorldGarrisonBuilder(context.Definitions, units, capacity);
    }

    private static bool FindUnit(ImmutableArray<UnitPlacement> placements, WorldUnit unit)
    {
        foreach (UnitPlacement placement in placements)
        {
            if (placement.Unit.Id == unit.Id)
            {
                return true;
            }
        }

        return false;
    }
}
