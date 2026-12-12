using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitGroupModifierCalculator
{
    public static WorldState UpdateUnitModifiers(WorldState state, IGameDefinitionProvider definitions)
    {
        WorldState result = state;

        foreach (WorldStack stack in state.Stacks.Values)
        {
            UnitGrid<WorldUnit> units = UpdateUnitModifiers(stack.Units, definitions);

            if (!ReferenceEquals(units, stack.Units))
            {
                result = result with { Stacks = result.Stacks.SetItem(stack.Id, stack with { Units = units }) };
            }
        }

        foreach (WorldFortification fortification in state.Fortifications.Values)
        {
            UnitGrid<WorldUnit> garrison = UpdateUnitModifiers(fortification.Garrison, definitions);

            if (!ReferenceEquals(garrison, fortification.Garrison))
            {
                result = result with { Fortifications = result.Fortifications.SetItem(fortification.Id, fortification with { Garrison = garrison }) };
            }
        }

        return result;
    }

    public static BattleState UpdateUnitModifiers(BattleState state, IGameDefinitionProvider definitions)
    {
        return state with
        {
            AttackerGrid = UpdateUnitModifiers(state.AttackerGrid, definitions),
            DefenderGrid = UpdateUnitModifiers(state.DefenderGrid, definitions)
        };
    }

    private static UnitGrid<WorldUnit> UpdateUnitModifiers(UnitGrid<WorldUnit> units, IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifier> groupModifiers = [];

        foreach ((WorldUnit unit, _) in units.GetUnits())
        {
            if (unit.IsAlive)
            {
                groupModifiers = groupModifiers.AddRange(GetGroupModifiers(unit.Modifiers, definitions));
            }
        }

        UnitGrid<WorldUnit> result = units;

        foreach ((WorldUnit unit, _) in units.GetUnits())
        {
            ImmutableArray<UnitModifier> unitGroupModifiers;
            if (unit.IsAlive)
            {
                unitGroupModifiers = groupModifiers;
            }
            else
            {
                unitGroupModifiers = [];
            }

            if (!HasGroupModifiers(unit.Modifiers, unitGroupModifiers))
            {
                result = result.Replace(unit, unit with { Modifiers = SetGroupModifiers(unit.Modifiers, unitGroupModifiers) });
            }
        }

        return result;
    }

    private static UnitGrid<BattleUnit> UpdateUnitModifiers(UnitGrid<BattleUnit> units, IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifier> groupModifiers = [];

        foreach ((BattleUnit unit, _) in units.GetUnits())
        {
            if (unit.IsActive())
            {
                groupModifiers = groupModifiers.AddRange(GetGroupModifiers(unit.Modifiers, definitions));
            }
        }

        UnitGrid<BattleUnit> result = units;

        foreach ((BattleUnit unit, _) in units.GetUnits())
        {
            ImmutableArray<UnitModifier> unitGroupModifiers;
            if (unit.IsActive())
            {
                unitGroupModifiers = groupModifiers;
            }
            else
            {
                unitGroupModifiers = [];
            }

            if (!HasGroupModifiers(unit.Modifiers, unitGroupModifiers))
            {
                result = result.Replace(unit, unit with { Modifiers = SetGroupModifiers(unit.Modifiers, unitGroupModifiers) });
            }
        }

        return result;
    }

    private static ImmutableArray<UnitModifier> GetGroupModifiers(ImmutableArray<UnitModifier> modifiers, IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifier> result = [];

        foreach (UnitModifier modifier in modifiers)
        {
            if (modifier.Source is not (UnitModifierSource.Group or UnitModifierSource.World))
            {
                UnitModifierDefinition definition = definitions.GetUnitModifier(modifier.DefinitionId);

                foreach (UnitModifierDefinitionId groupModifierId in definition.GroupModifierIds)
                {
                    result = result.Add(UnitModifier.FromGroup(groupModifierId));
                }
            }
        }

        return result;
    }

    private static bool HasGroupModifiers(ImmutableArray<UnitModifier> modifiers, ImmutableArray<UnitModifier> groupModifiers)
    {
        int count = 0;

        foreach (UnitModifier modifier in modifiers)
        {
            if (modifier.Source is UnitModifierSource.Group)
            {
                if (count == groupModifiers.Length || modifier != groupModifiers[count])
                {
                    return false;
                }

                count++;
            }
        }

        return count == groupModifiers.Length;
    }

    private static ImmutableArray<UnitModifier> SetGroupModifiers(ImmutableArray<UnitModifier> modifiers, ImmutableArray<UnitModifier> groupModifiers)
    {
        return modifiers
            .RemoveAll(modifier => modifier.Source is UnitModifierSource.Group)
            .AddRange(groupModifiers);
    }
}
