using System.Collections.Frozen;

namespace Gallean.Engine;

internal sealed class WorldSpellResearchCosts
{
    private readonly FrozenDictionary<LordDefinitionId, FrozenDictionary<WorldSpellDefinitionId, WorldResourceSet>> costsByLord;

    public WorldSpellResearchCosts(IEnumerable<WorldSpellResearchCost> research)
    {
        Dictionary<LordDefinitionId, Dictionary<WorldSpellDefinitionId, WorldResourceSet>> builder = [];

        foreach (WorldSpellResearchCost entry in research)
        {
            if (!builder.TryGetValue(entry.LordId, out Dictionary<WorldSpellDefinitionId, WorldResourceSet>? costs))
            {
                costs = [];
                builder[entry.LordId] = costs;
            }

            costs[entry.SpellId] = entry.Cost;
        }

        costsByLord = builder.ToFrozenDictionary(
            entry => entry.Key,
            entry => entry.Value.ToFrozenDictionary());
    }

    public IReadOnlyDictionary<WorldSpellDefinitionId, WorldResourceSet> GetSpellResearchCosts(LordDefinitionId id)
    {
        if (costsByLord.TryGetValue(id, out FrozenDictionary<WorldSpellDefinitionId, WorldResourceSet>? costs))
        {
            return costs;
        }

        return FrozenDictionary<WorldSpellDefinitionId, WorldResourceSet>.Empty;
    }
}
