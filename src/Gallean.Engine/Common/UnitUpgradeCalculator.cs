using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitUpgradeCalculator
{
    public static UnitUpgrade GetUpgrade(
        UnitDefinitionId unitId,
        bool isTypeLocked,
        WorldPlayerBuildings buildings,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitUpgradeDefinition> upgrades = isTypeLocked ? [] : definitions.GetUnitUpgrades(unitId);
        UnitDefinitionId? blockedUnitId = null;

        foreach (UnitUpgradeDefinition upgrade in upgrades)
        {
            if (upgrade.RequiredBuildingId is null)
            {
                return new UnitUpgrade.TypeUpgrade(upgrade.ToUnitId);
            }

            PlayerBuildingsCalculator.BuildingInfo info = PlayerBuildingsCalculator.GetInfo(buildings, upgrade.RequiredBuildingId.Value, definitions);

            if (info.Status is WorldPlayerBuildingStatus.Acquired)
            {
                return new UnitUpgrade.TypeUpgrade(upgrade.ToUnitId);
            }
            else if (info.Status == WorldPlayerBuildingStatus.Constructible)
            {
                blockedUnitId ??= upgrade.ToUnitId;
            }
            else if (info.Status == WorldPlayerBuildingStatus.MissingPrerequisite)
            {
                blockedUnitId ??= upgrade.ToUnitId;
            }
        }

        if (blockedUnitId is not null)
        {
            return new UnitUpgrade.Blocked(blockedUnitId.Value);
        }
        else
        {
            return new UnitUpgrade.DynamicUpgrade();
        }
    }
}
