using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using Gallean.Common;

namespace Gallean.Client;

internal sealed partial class GameEndedScreenViewModel(
    bool isVictory,
    string scenarioName,
    string debriefing,
    ScenarioTextFormatter formatter,
    MenuBackgroundViewModel? background,
    ScreenMusic music,
    AssetSoundKey? voice,
    GameViewModel game,
    bool canContinueCampaign) : AbstractScreenViewModel
{
    private readonly CleanupList assetLeases = new();

    public GameViewModel Game { get; } = game;
    public bool IsVictory { get; } = isVictory;
    public bool CanContinueCampaign { get; } = canContinueCampaign;
    public string Title => IsVictory ? Tr("Victory") : Tr("Defeat");
    public string ScenarioName { get; } = scenarioName;
    public ImmutableArray<ScenarioTextSpan> Debriefing { get; } = formatter.Format(ScenarioFormatter.FormatBriefing(debriefing));

    [ObservableProperty]
    public partial MenuBackgroundViewModel? Background { get; private set; }

    public override ScreenMusic Music { get; } = music;
    public override AssetSoundKey? Voice { get; } = voice;

    public override void Dispose()
    {
        assetLeases.Dispose();
    }

    protected override void OnOpened()
    {
        RevealBackgroundAsync().FileAndForget();
    }

    private async Task RevealBackgroundAsync()
    {
        if (background is not null)
        {
            assetLeases.Add(await Game.AssetPreloader.PreloadAsync(background.GetPreloadItems()));
            Background = background;
        }
    }
}
