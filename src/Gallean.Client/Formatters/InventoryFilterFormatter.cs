namespace Gallean.Client;

internal static class InventoryFilterFormatter
{
    public static string FormatName(InventoryFilterType type)
    {
        return type switch
        {
            InventoryFilterType.All => Tr("All items"),
            InventoryFilterType.Artifact => Tr("Artifacts"),
            InventoryFilterType.Tome => Tr("Tomes"),
            InventoryFilterType.Banner => Tr("Banners"),
            InventoryFilterType.Boots => Tr("Boots"),
            InventoryFilterType.Potion => Tr("Potions"),
            InventoryFilterType.BattleItem => Tr("Orbs & talismans"),
            InventoryFilterType.SpellItem => Tr("Scrolls & staffs"),
            InventoryFilterType.Valuable => Tr("Valuables"),
            InventoryFilterType.Special => Tr("Special items")
        };
    }
}
