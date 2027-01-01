namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldLeaderUpgradeGrantedEvent ev, WorldState state)
    {
        // The scenario may have removed the stack right after its battle, see LeaderUpgradeGrantedRemovedStackRule.
        if (!state.Stacks.TryGetValue(ev.StackId, out WorldStack? stack))
        {
            return state;
        }

        return state with
        {
            Stacks = state.Stacks.SetItem(
                ev.StackId,
                stack with { PendingLeaderUpgrades = stack.PendingLeaderUpgrades + 1, LeaderUpgradePostponed = false })
        };
    }
}
