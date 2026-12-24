using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldUnitModifierAppliedEvent ev, WorldState state)
    {
        UnitGrid<WorldUnit> units = WorldUnitGroupCalculator.GetUnits(state, ev.Group);
        WorldUnit target = units.GetUnit(ev.UnitId);

        WorldUnit modified = target with
        {
            Modifiers = target.Modifiers.Add(ev.Modifier)
        };

        int addedHitpoints = GetFlatHitpoints(modified) - GetFlatHitpoints(target);
        UnitGrid<WorldUnit> updatedUnits = units.Replace(target, UpdateHitpoints(modified, addedHitpoints));

        state = WorldUnitGroupCalculator.WithUnits(state, ev.Group, updatedUnits);

        state = UnitWorldModifierCalculator.UpdateUnitModifiers(state, Context.Definitions, Context.Scenario, Context.Globals);
        state = UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);

        return state;
    }

    private int GetFlatHitpoints(WorldUnit unit)
    {
        UnitDefinition definition = Context.Definitions.GetUnit(unit.DefinitionId);
        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(unit.Modifiers, definition, unit.Level, Context.Definitions);
        int flatHitpoints = 0;

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            flatHitpoints += modifierEffects.Hitpoints.Flat;
        }

        return flatHitpoints;
    }

    private WorldUnit UpdateHitpoints(WorldUnit unit, int addedHitpoints)
    {
        UnitStats stats = Context.UnitStats.GetWorldUnitStats(unit);

        return unit with { Hitpoints = Math.Min(unit.Hitpoints + Math.Max(0, addedHitpoints), stats.MaxHitpoints) };
    }
}
