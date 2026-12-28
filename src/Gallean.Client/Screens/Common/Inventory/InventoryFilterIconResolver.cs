namespace Gallean.Client;

internal static class InventoryFilterIconResolver
{
    public static IconMoniker Resolve(InventoryFilterType type)
    {
        return type switch
        {
            InventoryFilterType.All => IconMoniker.Tiles,
            InventoryFilterType.Artifact => IconMoniker.Artifact,
            InventoryFilterType.Tome => IconMoniker.Tome,
            InventoryFilterType.Banner => IconMoniker.Banner,
            InventoryFilterType.Boots => IconMoniker.Boot,
            InventoryFilterType.Potion => IconMoniker.Potion,
            InventoryFilterType.BattleItem => IconMoniker.AbilityOrbUse,
            InventoryFilterType.SpellItem => IconMoniker.Magic,
            InventoryFilterType.Valuable => IconMoniker.Coins,
            InventoryFilterType.Special => IconMoniker.Quest
        };
    }
}
