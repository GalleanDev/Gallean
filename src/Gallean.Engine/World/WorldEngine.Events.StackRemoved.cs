namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldStackRemovedEvent ev, WorldState state)
    {
        state = WorldCommandHelpers.RemoveStack(state, ev.StackId, destroyer: null, destroyerPlayerId: null, Context.Globals);

        state = UnitWorldModifierCalculator.UpdateUnitModifiers(state, Context.Definitions, Context.Scenario, Context.Globals);
        state = UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);

        return state;
    }
}
