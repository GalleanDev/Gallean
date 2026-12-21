using System.Collections.Immutable;

namespace Gallean.Engine;

internal partial class WorldEngine
{
    WorldState IWorldEventVisitor<WorldState, WorldState>.Visit(WorldQuickcastSpellPinnedEvent ev, WorldState state)
    {
        WorldPlayer player = state.Players[ev.PlayerId];
        ImmutableSortedDictionary<int, WorldSpellDefinitionId> pins = player.Spellbook.QuickcastPins;
        int? previousSlot = PlayerSpellbookCalculator.FindQuickcastPin(player.Spellbook, ev.SpellId);

        if (previousSlot is not null && previousSlot != ev.Slot)
        {
            if (pins.TryGetValue(ev.Slot, out WorldSpellDefinitionId displacedSpellId))
            {
                pins = pins.SetItem(previousSlot.Value, displacedSpellId);
            }
            else
            {
                pins = pins.Remove(previousSlot.Value);
            }
        }

        WorldPlayerSpellbook spellbook = player.Spellbook with { QuickcastPins = pins.SetItem(ev.Slot, ev.SpellId) };

        return state with { Players = state.Players.SetItem(player.Id, player with { Spellbook = spellbook }) };
    }
}
