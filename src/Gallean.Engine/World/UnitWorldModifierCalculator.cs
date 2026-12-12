using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitWorldModifierCalculator
{
    public static WorldState UpdateUnitModifiers(WorldState state, IGameDefinitionProvider definitions)
    {
        WorldPlan plan = WorldPlan.For(state);
        WorldState result = state;

        foreach (WorldStack stack in state.Stacks.Values)
        {
            WorldMapCell cell = state.Map.GetCellAt(stack.Position);
            WorldFortification? fortification = plan.GetFortificationAt(stack.Position);
            UnitGrid<WorldUnit> units = UpdateUnitModifiers(stack.Units, stack.OwnerId, cell, fortification, state, definitions);

            if (!ReferenceEquals(units, stack.Units))
            {
                result = result with { Stacks = result.Stacks.SetItem(stack.Id, stack with { Units = units }) };
            }
        }

        foreach (WorldFortification fortification in state.Fortifications.Values)
        {
            WorldPlayerId? ownerId = FortificationCalculator.GetOwner(fortification);
            UnitGrid<WorldUnit> garrison = UpdateUnitModifiers(fortification.Garrison, ownerId, cell: null, fortification, state, definitions);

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
                        if (Check(worldModifier.Condition, position, ownerId, cell, fortification, state, definitions))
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

    private static bool Check(
        UnitWorldModifierCondition condition,
        GridPosition position,
        WorldPlayerId? ownerId,
        WorldMapCell? cell,
        WorldFortification? fortification,
        WorldState state,
        IGameDefinitionProvider definitions)
    {
        return condition switch
        {
            UnitWorldModifierCondition.Lord lord => ownerId is not null && GetLordCategory(ownerId.Value, state, definitions) == lord.Category,
            UnitWorldModifierCondition.Terrain terrain => cell is not null && cell.Value.Terrain == terrain.Value,
            UnitWorldModifierCondition.Feature feature => cell is not null && cell.Value.Feature == feature.Value,
            UnitWorldModifierCondition.Fortification => fortification is WorldCapital or WorldCity,
            UnitWorldModifierCondition.Position value => position == value.Value
        };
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
        ImmutableArray<UnitModifier>.Builder result = ImmutableArray.CreateBuilder<UnitModifier>(modifiers.Length + worldModifiers.Length);

        foreach (UnitModifier modifier in modifiers)
        {
            if (modifier.Source is not UnitModifierSource.World)
            {
                result.Add(modifier);
            }
        }

        result.AddRange(worldModifiers);

        return result.ToImmutable();
    }
}
