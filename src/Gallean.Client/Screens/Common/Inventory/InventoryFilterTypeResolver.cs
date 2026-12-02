using Gallean.Engine;

namespace Gallean.Client;

internal static class InventoryFilterTypeResolver
{
    public static InventoryFilterType Resolve(ItemCategory category)
    {
        return category switch
        {
            ItemCategory.Armor => InventoryFilterType.Artifact,
            ItemCategory.Weapon => InventoryFilterType.Artifact,
            ItemCategory.Jewel => InventoryFilterType.Tome,
            ItemCategory.Banner => InventoryFilterType.Banner,
            ItemCategory.TravelItem => InventoryFilterType.Boots,
            ItemCategory.PotionTemporaryBoost => InventoryFilterType.Potion,
            ItemCategory.PotionHeal => InventoryFilterType.Potion,
            ItemCategory.PotionRevive => InventoryFilterType.Potion,
            ItemCategory.PotionPermanentBoost => InventoryFilterType.Potion,
            ItemCategory.Orb => InventoryFilterType.BattleItem,
            ItemCategory.Talisman => InventoryFilterType.BattleItem,
            ItemCategory.Scroll => InventoryFilterType.SpellItem,
            ItemCategory.Wand => InventoryFilterType.SpellItem,
            ItemCategory.Valuable => InventoryFilterType.Valuable,
            ItemCategory.Special => InventoryFilterType.Special
        };
    }
}
