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
                    foreach (UnitGroupModifier groupModifier in GetGroupModifiers(unit.Modifiers, unit.DefinitionId, unit.Level, unit.Hitpoints, definitions))
                    {
                        if (IsTarget(groupModifier.Type, units, position, targetPosition))
                        {
                            groupModifiers = groupModifiers.Add(UnitModifier.FromGroup(groupModifier.ModifierId));
                        }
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
                        foreach (UnitGroupModifier groupModifier in GetGroupModifiers(unit.Modifiers, unit.DefinitionId, unit.Level, unit.Hitpoints, definitions))
                        {
                            if (IsTarget(groupModifier.Type, units, position, targetPosition))
                            {
                                groupModifiers = groupModifiers.Add(UnitModifier.FromGroup(groupModifier.ModifierId));
                            }
                        }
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

    private static ImmutableArray<UnitGroupModifier> GetGroupModifiers(
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinitionId unitDefinitionId,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions)
    {
        UnitDefinition unitDefinition = definitions.GetUnit(unitDefinitionId);
        ImmutableArray<UnitGroupModifier> result = [];

        foreach (UnitModifier modifier in modifiers)
        {
            if (CanGrantGroupModifiers(modifier))
            {
                UnitModifierDefinition definition = definitions.GetUnitModifier(modifier.DefinitionId);

                foreach (UnitGroupModifier groupModifier in definition.GroupModifiers)
                {
                    if (groupModifier.Conditions.All(condition => Check(condition, unitDefinition, level, hitpoints)))
                    {
                        result = result.Add(groupModifier);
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
            UnitModifierSource.World => true,
            UnitModifierSource.Chance => false,
            UnitModifierSource.Pick => false
        };
    }

    private static bool Check(UnitModifierCondition condition, UnitDefinition unitDefinition, int level, int hitpoints)
    {
        return condition switch
        {
            UnitModifierCondition.Hitpoints hitpointsCondition => UnitModifierCalculator.Compare(hitpoints, hitpointsCondition.Value, hitpointsCondition.Comparison),
            UnitModifierCondition.Level levelCondition => UnitModifierCalculator.Compare(level, levelCondition.Value, levelCondition.Comparison),
            UnitModifierCondition.Size size => unitDefinition.IsLarge == size.IsLarge,
            UnitModifierCondition.LeaderCategory leaderCategory => unitDefinition.LeaderCategory == leaderCategory.Category,
            UnitModifierCondition.Unit unit => unitDefinition.Id == unit.UnitId,
            UnitModifierCondition.HitpointsPercent => false,
            UnitModifierCondition.HasModifier => false,
            UnitModifierCondition.NoModifier => false,
            UnitModifierCondition.Armor => false,
            UnitModifierCondition.Initiative => false,
            UnitModifierCondition.Damage => false,
            UnitModifierCondition.Accuracy => false,
            UnitModifierCondition.AttackClass => false,
            UnitModifierCondition.AttackReach => false,
            UnitModifierCondition.AttackSource => false,
            UnitModifierCondition.SecondaryAttackClass => false,
            UnitModifierCondition.NoSecondaryAttack => false
        };
    }

    private static bool IsTarget<T>(
        UnitGroupModifierType type,
        UnitGrid<T> units,
        GridPosition position,
        GridPosition targetPosition) where T : class
    {
        return type switch
        {
            UnitGroupModifierType.All => true,
            UnitGroupModifierType.Behind => IsBehind(position, targetPosition),
            UnitGroupModifierType.LineNeighbor => IsLineNeighbor(units, position, targetPosition)
        };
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
