namespace Gallean.Engine;

public sealed record WorldSpellResearchCost(
    LordDefinitionId LordId,
    WorldSpellDefinitionId SpellId,
    WorldResourceSet Cost);
