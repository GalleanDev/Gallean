namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldFortificationPoisonedEvent ev, WorldState state)
    {
        WorldFortification fortification = state.Fortifications[ev.FortificationId];
        WorldFortification updatedFortification = fortification with { Garrison = ev.PoisonedGarrison };

        state = state with { Fortifications = state.Fortifications.SetItem(ev.FortificationId, updatedFortification) };

        state = UnitWorldModifierCalculator.UpdateUnitModifiers(state, Context.Definitions, Context.Scenario, Context.Globals);

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
