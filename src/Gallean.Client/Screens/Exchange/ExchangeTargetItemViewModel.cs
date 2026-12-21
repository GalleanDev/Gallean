using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed class ExchangeTargetItemViewModel
{
    public ExchangeTargetItemViewModel(
        ExchangeTargetScreenViewModel owner,
        WorldStackId stackId,
        AssetSpriteKey.UnitPortrait portraitKey,
        string name,
        string levelText,
        IReadOnlyList<AssetSpriteKey.UnitPortrait> unitPortraitKeys)
    {
        StackId = stackId;
        PortraitKey = portraitKey;
        Name = name;
        LevelText = levelText;
        UnitPortraitKeys = unitPortraitKeys;
        SelectCommand = new AsyncRelayCommand(() => owner.SelectAsync(this));
    }

    public WorldStackId StackId { get; }
    public AssetSpriteKey.UnitPortrait PortraitKey { get; }
    public string Name { get; }
    public string LevelText { get; }
    public IReadOnlyList<AssetSpriteKey.UnitPortrait> UnitPortraitKeys { get; }

    public IAsyncRelayCommand SelectCommand { get; }
}
