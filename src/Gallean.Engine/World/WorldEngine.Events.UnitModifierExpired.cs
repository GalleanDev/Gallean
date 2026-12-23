namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldUnitModifierExpiredEvent ev, WorldState state)
    {
        UnitGrid<WorldUnit> units = WorldUnitGroupCalculator.GetUnits(state, ev.Group);
        WorldUnit target = units.GetUnit(ev.UnitId);

        WorldUnit unmodified = target with
        {
            Modifiers = target.Modifiers.RemoveAll(modifier => modifier.DefinitionId == ev.ModifierId)
        };

        UnitStats stats = Context.UnitStats.GetWorldUnitStats(unmodified);

        UnitGrid<WorldUnit> updatedUnits = units.Replace(target, unmodified with
        {
            Hitpoints = Math.Min(unmodified.Hitpoints, stats.MaxHitpoints)
        });

        state = WorldUnitGroupCalculator.WithUnits(state, ev.Group, updatedUnits);

        state = UnitWorldModifierCalculator.UpdateUnitModifiers(state, Context.Definitions, Context.Scenario, Context.Globals);
        state = UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);

        return state;
    }
}
