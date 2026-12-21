using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class PlayerSpellbookCalculator
{
    public sealed record QuickcastSpell(WorldSpellDefinitionId SpellId, bool IsPinned);

    public static ImmutableArray<QuickcastSpell?> GetQuickcastSlots(WorldPlayerSpellbook spellbook, IEngineContext context)
    {
        List<WorldSpellDefinitionId> frequent = [.. spellbook.Acquired.Except(spellbook.QuickcastPins.Values)];

        frequent.Sort((left, right) => CompareCastFrequency(spellbook, left, right, context.Definitions));

        ImmutableArray<QuickcastSpell?>.Builder slots = ImmutableArray.CreateBuilder<QuickcastSpell?>(context.Globals.QuickcastSlotCount);
        int frequentIndex = 0;

        for (int slot = 0; slot < context.Globals.QuickcastSlotCount; slot++)
        {
            if (spellbook.QuickcastPins.TryGetValue(slot, out WorldSpellDefinitionId pinnedSpellId))
            {
                slots.Add(new QuickcastSpell(pinnedSpellId, IsPinned: true));
            }
            else if (frequentIndex < frequent.Count)
            {
                slots.Add(new QuickcastSpell(frequent[frequentIndex], IsPinned: false));
                frequentIndex++;
            }
            else
            {
                slots.Add(null);
            }
        }

        return slots.MoveToImmutable();
    }

    public static int? FindQuickcastPin(WorldPlayerSpellbook spellbook, WorldSpellDefinitionId spellId)
    {
        foreach (KeyValuePair<int, WorldSpellDefinitionId> pin in spellbook.QuickcastPins)
        {
            if (pin.Value == spellId)
            {
                return pin.Key;
            }
        }

        return null;
    }

    private static int CompareCastFrequency(
        WorldPlayerSpellbook spellbook,
        WorldSpellDefinitionId left,
        WorldSpellDefinitionId right,
        IGameDefinitionProvider definitions)
    {
        int leftCount = spellbook.CastCounts.GetValueOrDefault(left);
        int rightCount = spellbook.CastCounts.GetValueOrDefault(right);
        WorldSpellDefinition leftSpell = definitions.GetSpell(left);
        WorldSpellDefinition rightSpell = definitions.GetSpell(right);
        int rv;

        rv = rightCount.CompareTo(leftCount);
        if (rv != 0)
        {
            return rv;
        }

        rv = leftSpell.Level.CompareTo(rightSpell.Level);
        if (rv != 0)
        {
            return rv;
        }

        rv = left.CompareTo(right);
        if (rv != 0)
        {
            return rv;
        }

        return 0;
    }
}
