using System.Collections.Immutable;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record ItemDetailsViewModel(
    AssetSpriteKey.ItemIcon IconKey,
    TextSpans Name,
    string CategoryText,
    TextSpans Description,
    IReadOnlyList<TextSpans> Effects,
    ItemAttackViewModel? Attack,
    IReadOnlyList<SummonViewModel> Summons,
    IReadOnlyList<StatRowViewModel> Stats,
    string? SpellEffect,
    OfferPriceViewModel? CastingCost,
    ResourceSetViewModel? Value)
{
    public bool Equals(ItemDetailsViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return IconKey == other.IconKey &&
               Name == other.Name &&
               CategoryText == other.CategoryText &&
               Description == other.Description &&
               Effects.SequenceEqual(other.Effects) &&
               Attack == other.Attack &&
               Summons.SequenceEqual(other.Summons) &&
               Stats.SequenceEqual(other.Stats) &&
               SpellEffect == other.SpellEffect &&
               CastingCost == other.CastingCost &&
               Value == other.Value;
    }

    public static ItemDetailsViewModel Create(
        ItemDefinitionId definitionId,
        int? charges,
        WorldResourceSet resources,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        ItemDefinition definition = definitions.GetItem(definitionId);
        UnitAttackDefinition? attack = GetAttack(definition, definitions);
        IReadOnlyList<StatRowViewModel> stats = [.. ItemStatRowBuilder.Build(definition, definitions, texts)];
        GlobalText name = texts.GetGlobalText(definition.NameTextId);
        GlobalText description = texts.GetGlobalText(definition.DescriptionTextId);
        TextSpans descriptionSpans = GlobalTextFormatter.Format(description);
        ImmutableArray<TextSpans> paragraphs = descriptionSpans.Split("\n\n");
        List<TextSpans> effects = [];

        for (int i = 1; i < paragraphs.Length; i++)
        {
            effects.AddRange(paragraphs[i].Split("\n"));
        }

        WorldResourceSet? castingCost = GetCastingCost(definition);
        OfferPriceViewModel? castingCostViewModel;

        if (castingCost is not null)
        {
            castingCostViewModel = new OfferPriceViewModel(castingCost.Value, resources);
        }
        else
        {
            castingCostViewModel = null;
        }

        ResourceSetViewModel? valueViewModel;

        if (definition.Value != WorldResourceSet.Empty)
        {
            valueViewModel = new ResourceSetViewModel(definition.Value, ResourceSetProjection.All);
        }
        else
        {
            valueViewModel = null;
        }

        return new ItemDetailsViewModel(
            ItemIconResolver.Resolve(definitions, definitionId),
            FormatName(name, charges),
            ItemFormatter.FormatCategory(definition.Category),
            paragraphs[0],
            effects,
            CreateAttack(attack, definitions, texts),
            CreateSummons(definition, attack, definitions, texts),
            stats,
            GetSpellEffect(definition, definitions, texts),
            castingCostViewModel,
            valueViewModel);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(IconKey);
        hash.Add(Name);
        hash.Add(CategoryText);
        hash.Add(Description);
        hash.AddSequence(Effects);
        hash.Add(Attack);
        hash.AddSequence(Summons);
        hash.AddSequence(Stats);
        hash.Add(SpellEffect);
        hash.Add(CastingCost);
        hash.Add(Value);

        return hash.ToHashCode();
    }

    private static TextSpans FormatName(GlobalText name, int? charges)
    {
        TextSpans spans = GlobalTextFormatter.Format(name);

        if (charges is null)
        {
            return spans;
        }
        else
        {
            return new TextSpans([.. spans.Spans, new TextSpan($" ({charges})", TextStyle.None)]);
        }
    }

    private static UnitAttackDefinition? GetAttack(ItemDefinition definition, IGameDefinitionProvider definitions)
    {
        UnitAttackDefinitionId? attackId;

        if (definition.Effect is AttackItemEffect effect)
        {
            attackId = effect.AttackId;
        }
        else
        {
            attackId = definition.EquipmentAttackId;
        }

        if (attackId is null)
        {
            return null;
        }

        return definitions.GetAttack(attackId.Value);
    }

    private static string? GetSpellEffect(ItemDefinition definition, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        if (definition.Effect is SpellItemEffect effect)
        {
            WorldSpellDefinition spell = definitions.GetSpell(effect.SpellId);
            GlobalText text = texts.GetGlobalText(spell.EffectDescriptionTextId);

            return text.Text;
        }
        else
        {
            return null;
        }
    }

    private static WorldResourceSet? GetCastingCost(ItemDefinition definition)
    {
        if (definition.Effect is SpellItemEffect effect && effect.CastingCost != WorldResourceSet.Empty)
        {
            return effect.CastingCost;
        }
        else
        {
            return null;
        }
    }

    private static ItemAttackViewModel? CreateAttack(UnitAttackDefinition? attack, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        if (attack is not null && attack.SummonUnitIds.IsEmpty)
        {
            return ItemAttackViewModel.Create(attack, attacksTwice: false, definitions, texts);
        }
        else
        {
            return null;
        }
    }

    private static IReadOnlyList<SummonViewModel> CreateSummons(
        ItemDefinition definition,
        UnitAttackDefinition? attack,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        List<SummonViewModel> summons = [];

        foreach (UnitDefinitionId unitId in GetSummonUnitIds(definition, attack, definitions))
        {
            UnitDefinition unit = definitions.GetUnit(unitId);

            summons.Add(SummonViewModel.Create(unit, definitions, texts));
        }

        return summons;
    }

    private static IReadOnlyList<UnitDefinitionId> GetSummonUnitIds(
        ItemDefinition definition,
        UnitAttackDefinition? attack,
        IGameDefinitionProvider definitions)
    {
        if (attack is not null)
        {
            return attack.SummonUnitIds;
        }
        else if (definition.Effect is SpellItemEffect effect)
        {
            WorldSpellDefinition spell = definitions.GetSpell(effect.SpellId);

            if (spell.Effect is WorldSummonStackSpellEffect summon)
            {
                return [summon.Unit];
            }
            else
            {
                return [];
            }
        }
        else
        {
            return [];
        }
    }
}
