namespace Gallean.Client;

internal readonly record struct SpellbookSpellReference(WorldSpellDefinitionId SpellId) : IDragSourceReference;
