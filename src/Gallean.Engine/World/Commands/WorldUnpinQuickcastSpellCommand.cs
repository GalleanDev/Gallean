using Gallean.Common;

namespace Gallean.Engine;

public sealed record WorldUnpinQuickcastSpellCommand(
    WorldPlayerId PlayerId,
    WorldSpellDefinitionId SpellId) : IWorldCommand<Empty>
{
    public WorldCommandResult Execute(WorldState state, IEngineContext context)
    {
        if (PlayerId != state.TurnInfo.CurrentPlayerId)
        {
            return WorldCommandResult.Fail(WorldCommandError.NotPlayerTurn);
        }

        if (PlayerSpellbookCalculator.FindQuickcastPin(state.CurrentPlayer.Spellbook, SpellId) is null)
        {
            return WorldCommandResult.Fail(WorldCommandError.QuickcastSpellNotPinned);
        }

        return WorldCommandResult.Success(
            Empty.Value,
            [new WorldQuickcastSpellUnpinnedEvent(PlayerId, SpellId)]);
    }
}
