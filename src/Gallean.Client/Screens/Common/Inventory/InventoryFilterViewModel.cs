using CommunityToolkit.Mvvm.ComponentModel;

namespace Gallean.Client;

internal sealed partial class InventoryFilterViewModel(GameModel gameModel, InventoryFilterType type) : ObservableObject
{
    public InventoryFilterType Type => type;

    public IconMoniker Icon => type switch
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

    public string Name => InventoryFilterFormatter.FormatName(type, gameModel.Texts);

    public string Hotkey => type switch
    {
        InventoryFilterType.All => "`",
        InventoryFilterType.Artifact => "1",
        InventoryFilterType.Tome => "2",
        InventoryFilterType.Banner => "3",
        InventoryFilterType.Boots => "4",
        InventoryFilterType.Potion => "5",
        InventoryFilterType.BattleItem => "6",
        InventoryFilterType.SpellItem => "7",
        InventoryFilterType.Valuable => "8",
        InventoryFilterType.Special => "9"
    };

    [ObservableProperty]
    public partial int Count { get; set; }

    [ObservableProperty]
    public partial bool IsHotkeyVisible { get; set; }
}
