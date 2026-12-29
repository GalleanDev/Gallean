namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldUnitExperienceGainedEvent ev, WorldState state)
    {
        UnitGrid<WorldUnit> units = WorldUnitGroupCalculator.GetUnits(state, ev.Group);
        WorldUnit target = units.GetUnit(ev.UnitId);

        UnitGrid<WorldUnit> updatedUnits = units.Replace(target, target with
        {
            Experience = target.Experience + ev.Experience
        });

        state = WorldUnitGroupCalculator.WithUnits(state, ev.Group, updatedUnits);
        state = UnitWorldModifierCalculator.UpdateUnitModifiers(state, Context.Definitions, Context.Scenario, Context.Globals);

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
