using Gallean.Engine;

namespace Gallean.Client;

internal static class InventoryFilterFormatter
{
    public static string FormatName(InventoryFilterType type, IGameTextProvider texts)
    {
        return type switch
        {
            InventoryFilterType.All => FormatCustomName(texts, "X100TA1008") ?? Tr("All items"),
            InventoryFilterType.Artifact => FormatCustomName(texts, "X100TA1009") ?? Tr("Artifacts"),
            InventoryFilterType.Tome => FormatCustomName(texts, "X100TA1001") ?? Tr("Tomes"),
            InventoryFilterType.Banner => FormatCustomName(texts, "X100TA1010") ?? Tr("Banners"),
            InventoryFilterType.Boots => FormatCustomName(texts, "X100TA1011") ?? Tr("Boots"),
            InventoryFilterType.Potion => FormatCustomName(texts, "X100TA1012") ?? Tr("Potions"),
            InventoryFilterType.BattleItem => FormatCustomName(texts, "X100TA1013") ?? Tr("Orbs & talismans"),
            InventoryFilterType.SpellItem => FormatCustomName(texts, "X100TA1014") ?? Tr("Scrolls & staffs"),
            InventoryFilterType.Valuable => FormatCustomName(texts, "X100TA1015") ?? Tr("Valuables"),
            InventoryFilterType.Special => FormatCustomName(texts, "X100TA1016") ?? Tr("Special items")
        };
    }

    private static string? FormatCustomName(IGameTextProvider texts, string id)
    {
        GlobalText? text = texts.TryGetGlobalText(new GlobalTextId(id));

        return text?.Text;
    }
}
