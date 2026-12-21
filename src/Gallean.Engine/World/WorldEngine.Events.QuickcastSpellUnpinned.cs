using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldQuickcastSpellUnpinnedEvent ev, WorldState state)
    {
        WorldPlayer player = state.Players[ev.PlayerId];
        ImmutableSortedDictionary<int, WorldSpellDefinitionId> pins = player.Spellbook.QuickcastPins;
        int? slot = PlayerSpellbookCalculator.FindQuickcastPin(player.Spellbook, ev.SpellId);

        if (slot is not null)
        {
            pins = pins.Remove(slot.Value);
        }

        WorldPlayerSpellbook spellbook = player.Spellbook with { QuickcastPins = pins };

        return state with { Players = state.Players.SetItem(player.Id, player with { Spellbook = spellbook }) };
    }
}
