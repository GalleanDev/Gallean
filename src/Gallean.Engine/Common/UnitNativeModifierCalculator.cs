using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitNativeModifierCalculator
{
    public static ImmutableArray<UnitModifier> GetModifiers(UnitDefinition definition, ImmutableArray<UnitModifier> modifiers)
    {
        ImmutableArray<UnitModifier>.Builder result = ImmutableArray.CreateBuilder<UnitModifier>();

        foreach (UnitModifierDefinitionId modifierId in definition.NativeModifierIds)
        {
            result.Add(UnitModifier.Native(modifierId));
        }

        foreach (UnitModifier modifier in modifiers)
        {
            if (modifier.Source is not UnitModifierSource.Native)
            {
                result.Add(modifier);
            }
        }

        return result.ToImmutable();
    }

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

    private static UnitGrid<WorldUnit> UpdateUnitModifiers(UnitGrid<WorldUnit> units, IGameDefinitionProvider definitions)
    {
        UnitGrid<WorldUnit> result = units;

        foreach ((WorldUnit unit, _) in units.GetUnits())
        {
            UnitDefinition definition = definitions.GetUnit(unit.DefinitionId);

            if (!HasNativeModifiers(definition, unit.Modifiers))
            {
                result = result.Replace(unit, unit with { Modifiers = GetModifiers(definition, unit.Modifiers) });
            }
        }

        return result;
    }

    private static bool HasNativeModifiers(UnitDefinition definition, ImmutableArray<UnitModifier> modifiers)
    {
        if (modifiers.Length < definition.NativeModifierIds.Length)
        {
            return false;
        }

        for (int index = 0; index < definition.NativeModifierIds.Length; index++)
        {
            UnitModifier modifier = modifiers[index];

            if (modifier.Source is not UnitModifierSource.Native)
            {
                return false;
            }

            if (modifier.DefinitionId != definition.NativeModifierIds[index])
            {
                return false;
            }
        }

        for (int index = definition.NativeModifierIds.Length; index < modifiers.Length; index++)
        {
            if (modifiers[index].Source is UnitModifierSource.Native)
            {
                return false;
            }
        }

        return true;
    }
}
