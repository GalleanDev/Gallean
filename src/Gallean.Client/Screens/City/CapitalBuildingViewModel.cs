using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record CapitalBuildingViewModel(
    AssetSpriteKey.BuildingIcon IconKey,
    string Name,
    TextSpans Description,
    IReadOnlyList<CapitalBuildingUnitViewModel> Units)
{
    public bool HasUnits => Units.Count > 0;

    public static CapitalBuildingViewModel Create(
        WorldPlayerBuildingDefinitionId buildingId,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        WorldPlayerBuildingDefinition building = definitions.GetPlayerBuilding(buildingId);
        GlobalText description = texts.GetGlobalText(building.DescriptionTextId);
        List<CapitalBuildingUnitViewModel> units = [];

        foreach (UnitDefinitionId unitId in building.UnitIds)
        {
            UnitDefinition? unit = definitions.TryGetUnit(unitId);

            if (unit is not null)
            {
                units.Add(new CapitalBuildingUnitViewModel(
                    new AssetSpriteKey.UnitPortrait(unit.Id) { ModId = definitions.ModId },
                    texts.GetGlobalText(unit.NameTextId).Text));
            }
        }

        return new CapitalBuildingViewModel(
            new AssetSpriteKey.BuildingIcon(buildingId) { ModId = definitions.ModId },
            texts.GetGlobalText(building.NameTextId).Text,
            GlobalTextFormatter.Format(description),
            units);
    }

    public bool Equals(CapitalBuildingViewModel? other)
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
               Description == other.Description &&
               Units.SequenceEqual(other.Units);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(IconKey);
        hash.Add(Name);
        hash.Add(Description);
        hash.AddSequence(Units);

        return hash.ToHashCode();
    }
}
