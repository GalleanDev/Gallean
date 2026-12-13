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
        UnitGrid<WorldUnit> result = units;

        foreach ((WorldUnit target, GridPosition targetPosition) in units.GetUnits())
        {
            ImmutableArray<UnitModifier> groupModifiers = [];

            if (target.IsAlive)
            {
                foreach ((WorldUnit unit, GridPosition position) in units.GetUnits())
                {
                    bool isBehind = IsBehind(position, targetPosition);
                    bool isLineNeighbor = IsLineNeighbor(units, position, targetPosition);

                    groupModifiers = groupModifiers.AddRange(GetGroupModifiers(unit.Modifiers, unit.IsAlive, isBehind, isLineNeighbor, definitions));
                }
            }

            if (!HasGroupModifiers(target.Modifiers, groupModifiers))
            {
                result = result.Replace(target, target with { Modifiers = SetGroupModifiers(target.Modifiers, groupModifiers) });
            }
        }

        return result;
    }

    private static UnitGrid<BattleUnit> UpdateUnitModifiers(UnitGrid<BattleUnit> units, IGameDefinitionProvider definitions)
    {
        UnitGrid<BattleUnit> result = units;

        foreach ((BattleUnit target, GridPosition targetPosition) in units.GetUnits())
        {
            ImmutableArray<UnitModifier> groupModifiers = [];

            if (target.IsActive())
            {
                foreach ((BattleUnit unit, GridPosition position) in units.GetUnits())
                {
                    if (unit.IsActive() || !unit.IsAlive)
                    {
                        bool isBehind = IsBehind(position, targetPosition);
                        bool isLineNeighbor = IsLineNeighbor(units, position, targetPosition);

                        groupModifiers = groupModifiers.AddRange(GetGroupModifiers(unit.Modifiers, unit.IsAlive, isBehind, isLineNeighbor, definitions));
                    }
                }
            }

            if (!HasGroupModifiers(target.Modifiers, groupModifiers))
            {
                result = result.Replace(target, target with { Modifiers = SetGroupModifiers(target.Modifiers, groupModifiers) });
            }
        }

        return result;
    }

    private static ImmutableArray<UnitModifier> GetGroupModifiers(
        ImmutableArray<UnitModifier> modifiers,
        bool isAlive,
        bool isBehind,
        bool isLineNeighbor,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifier> result = [];

        foreach (UnitModifier modifier in modifiers)
        {
            if (CanGrantGroupModifiers(modifier))
            {
                UnitModifierDefinition definition = definitions.GetUnitModifier(modifier.DefinitionId);

                foreach (UnitGroupModifier groupModifier in definition.GroupModifiers)
                {
                    if (Check(groupModifier, isAlive, isBehind, isLineNeighbor))
                    {
                        result = result.Add(UnitModifier.FromGroup(groupModifier.ModifierId));
                    }
                }
            }
        }

        return result;
    }

    private static bool CanGrantGroupModifiers(UnitModifier modifier)
    {
        return modifier.Source switch
        {
            UnitModifierSource.Unit => true,
            UnitModifierSource.Equipment => true,
            UnitModifierSource.Scenario => true,
            UnitModifierSource.Fortification => true,
            UnitModifierSource.Potion => true,
            UnitModifierSource.Spell => true,
            UnitModifierSource.Native => true,
            UnitModifierSource.Attack => true,
            UnitModifierSource.WeakenSpell => true,
            UnitModifierSource.Group => false,
            UnitModifierSource.World => false,
            UnitModifierSource.Chance => false,
            UnitModifierSource.Pick => false
        };
    }

    private static bool Check(UnitGroupModifier groupModifier, bool isAlive, bool isBehind, bool isLineNeighbor)
    {
        bool isTarget = groupModifier.Type switch
        {
            UnitGroupModifierType.All => true,
            UnitGroupModifierType.Behind => isBehind,
            UnitGroupModifierType.LineNeighbor => isLineNeighbor
        };

        return isTarget && groupModifier.OnDeath != isAlive;
    }

    private static bool IsBehind(GridPosition position, GridPosition targetPosition)
    {
        return position.IsFrontLine &&
               targetPosition.IsBackLine &&
               targetPosition.Flank == position.Flank;
    }

    private static bool IsLineNeighbor<T>(UnitGrid<T> units, GridPosition position, GridPosition targetPosition) where T : class
    {
        int distance = Math.Abs(targetPosition.Flank - position.Flank);

        if (distance != 1)
        {
            return false;
        }

        return targetPosition.Line == position.Line ||
               units.IsLargeAt(targetPosition) ||
               units.IsLargeAt(position);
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
