using Gallean.Common;

namespace Gallean.Engine;

public sealed record WorldPinQuickcastSpellCommand(
    WorldPlayerId PlayerId,
    int Slot,
    WorldSpellDefinitionId SpellId) : IWorldCommand<Empty>
{
    public WorldCommandResult Execute(WorldState state, IEngineContext context)
    {
        if (PlayerId != state.TurnInfo.CurrentPlayerId)
        {
            return WorldCommandResult.Fail(WorldCommandError.NotPlayerTurn);
        }

        if (Slot < 0 || Slot >= context.Globals.QuickcastSlotCount)
        {
            return WorldCommandResult.Fail(WorldCommandError.QuickcastSlotInvalid);
        }

        if (!state.CurrentPlayer.Spellbook.Acquired.Contains(SpellId))
        {
            return WorldCommandResult.Fail(WorldCommandError.SpellNotKnown);
        }

        return WorldCommandResult.Success(
            Empty.Value,
            [new WorldQuickcastSpellPinnedEvent(PlayerId, Slot, SpellId)]);
    }
}
