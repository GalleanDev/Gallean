using Gallean.Common;

namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldStackCreatedEvent ev, WorldState state)
    {
        WorldPlan plan = WorldPlan.For(state);

        if (plan.GetStackAt(ev.Stack.Position) is not null)
        {
            throw new InvalidOperationException($"Position {ev.Stack.Position} is already occupied by a stack.");
        }

        WorldPlayer owner = state.Players[ev.Stack.OwnerId];

        state = state with
        {
            Stacks = state.Stacks.SetItem(ev.Stack.Id, ev.Stack),
            Players = state.Players.SetItem(
                owner.Id,
                owner with { Resources = ResourceSetCalculator.Subtract(owner.Resources, ev.Cost) })
        };

        WorldPlayer updatedOwner = state.Players[ev.Stack.OwnerId];
        ImmutableBitmap updatedFog = FogOfWarCalculator.UpdateStack(updatedOwner.FogOfWar, ev.Stack, Context);

        WorldState updatedState = state with
        {
            Players = state.Players.SetItem(updatedOwner.Id, updatedOwner with { FogOfWar = updatedFog })
        };

        updatedState = UnitNativeModifierCalculator.UpdateUnitModifiers(updatedState, Context.Definitions);
        updatedState = UnitWorldModifierCalculator.UpdateUnitModifiers(updatedState, Context.Definitions, Context.Scenario, Context.Globals);
        updatedState = UnitGroupModifierCalculator.UpdateUnitModifiers(updatedState, Context.Definitions);
        updatedState = FortificationCalculator.UpdateUnitModifiers(updatedState, Context.Definitions);

        return updatedState;
    }
}
