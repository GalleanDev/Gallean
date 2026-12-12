using Gallean.Engine;

namespace Gallean.Client;

internal sealed record SpellDetailsViewModel(
    IconViewModel.Spell Icon,
    TextSpans Name,
    string LevelText,
    TextSpans Description,
    SummonViewModel? Summon,
    TextSpans EffectText,
    OfferPriceViewModel CastingCost)
{
    public static SpellDetailsViewModel Create(WorldSpellDefinitionId spellId, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        WorldSpellDefinition definition = definitions.GetSpell(spellId);
        GlobalText name = texts.GetGlobalText(definition.NameTextId);
        GlobalText description = texts.GetGlobalText(definition.DescriptionTextId);
        GlobalText effect = texts.GetGlobalText(definition.EffectDescriptionTextId);

        return new SpellDetailsViewModel(
            SpellIconResolver.Resolve(definitions, spellId),
            GlobalTextFormatter.Format(name),
            Tr("Level {0}", definition.Level),
            GlobalTextFormatter.Format(description),
            CreateSummon(definition, definitions, texts),
            GlobalTextFormatter.Format(effect),
            new OfferPriceViewModel(definition.CastingCost));
    }

    private static SummonViewModel? CreateSummon(WorldSpellDefinition definition, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        if (definition.Effect is WorldSummonStackSpellEffect effect)
        {
            UnitDefinition unit = definitions.GetUnit(effect.Unit);

            return SummonViewModel.Create(unit, definitions, texts);
        }
        else
        {
            return null;
        }
    }
}
