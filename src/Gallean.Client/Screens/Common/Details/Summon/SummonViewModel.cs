using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record SummonViewModel(
    AssetSpriteKey.UnitPortrait PortraitKey,
    string Name,
    int Level,
    ItemAttackViewModel Attack,
    IReadOnlyList<StatRowViewModel> Stats)
{
    public string LevelText => Tr("Level {0}", Level);

    public bool Equals(SummonViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return PortraitKey == other.PortraitKey &&
               Name == other.Name &&
               Level == other.Level &&
               Attack == other.Attack &&
               Stats.SequenceEqual(other.Stats);
    }

    public static SummonViewModel Create(UnitDefinition definition, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        GlobalText name = texts.GetGlobalText(definition.NameTextId);
        UnitAttackDefinition attack = definition.Attack;
        StatValueViewModel targets = new(UnitAttackFormatter.FormatTargets(attack.Reach, texts), 0);
        string? reachName = UnitAttackFormatter.FormatReachName(attack.Reach, texts);

        return new SummonViewModel(
            new AssetSpriteKey.UnitPortrait(definition.Id) { ModId = definitions.ModId },
            name.Text,
            definition.Level,
            ItemAttackViewModel.Create(attack, definition.AttacksTwice, definitions, texts),
            [
                new StatRowViewModel(IconMoniker.Hitpoint, null, Tr("Hit points"), CreateValue(definition.MaxHitpoints.ToString()), null, null, null),
                new StatRowViewModel(IconMoniker.Armor, null, Tr("Armor"), CreateValue(definition.Armor.ToString()), null, null, null),
                new StatRowViewModel(IconMoniker.Target, null, Tr("Targets"), targets, null, reachName, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, Tr("Accuracy"), CreateValue($"{attack.Accuracy}%"), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, Tr("Initiative"), CreateValue(attack.Initiative.ToString()), null, null, null)
            ]);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(PortraitKey);
        hash.Add(Name);
        hash.Add(Level);
        hash.Add(Attack);
        hash.AddSequence(Stats);

        return hash.ToHashCode();
    }

    private static StatValueViewModel CreateValue(string text)
    {
        return new StatValueViewModel(TextSpans.FromText(text), 0);
    }
}
