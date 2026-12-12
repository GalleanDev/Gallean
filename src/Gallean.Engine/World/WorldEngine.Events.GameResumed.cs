namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldGameResumedEvent ev, WorldState state)
    {
        state = UnitNativeModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
