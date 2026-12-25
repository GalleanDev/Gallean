using Gallean.Common;
using Gallean.Configuration;
using Gallean.Entities.GameData;

namespace Gallean.Client.Tests;

internal sealed class TestGameViewModelBuilder
{
    private IAssetProvider assets = NullAssetProvider.Instance;
    private IAssetPreloader assetPreloader = NullAssetPreloader.Instance;
    private IAudioPlayer audioPlayer = new NullAudioPlayer();
    private IReadOnlyList<GameLoader> gameLoaders = [new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null)];
    private GameSaveStore saveStore = new(Path.Combine(TestContext.CurrentContext.WorkDirectory, "saves"), GameSettings.DefaultAutoSaveLimit);
    private LeaderStore leaderStore = new(Path.Combine(TestContext.CurrentContext.WorkDirectory, "leaders"));
    private CustomScenarioStore customScenarioStore = new(Path.Combine(TestContext.CurrentContext.WorkDirectory, "scenarios"));
    private GameSettingsStore settingsStore = new(Path.Combine(TestContext.CurrentContext.WorkDirectory, "settings"));
    private GameSettingsSource settingsSource = new(GameSettings.Default);
    private ClientVersion clientVersion = new("0.1.0", "2d40300");
    private IRandomProvider random = new RandomProvider(0);

    public TestGameViewModelBuilder WithAssets(IAssetProvider newAssets)
    {
        assets = newAssets;

        return this;
    }

    public TestGameViewModelBuilder WithAssetPreloader(IAssetPreloader newAssetPreloader)
    {
        assetPreloader = newAssetPreloader;

        return this;
    }

    public TestGameViewModelBuilder WithAudioPlayer(IAudioPlayer newAudioPlayer)
    {
        audioPlayer = newAudioPlayer;

        return this;
    }

    public TestGameViewModelBuilder WithGameLoaders(IReadOnlyList<GameLoader> newGameLoaders)
    {
        gameLoaders = newGameLoaders;

        return this;
    }

    public TestGameViewModelBuilder WithGameLoader(GameLoader newGameLoader)
    {
        gameLoaders = [newGameLoader];

        return this;
    }

    public TestGameViewModelBuilder WithSaveStore(GameSaveStore newSaveStore)
    {
        saveStore = newSaveStore;

        return this;
    }

    public TestGameViewModelBuilder WithLeaderStore(LeaderStore newLeaderStore)
    {
        leaderStore = newLeaderStore;

        return this;
    }

    public TestGameViewModelBuilder WithCustomScenarioStore(CustomScenarioStore newCustomScenarioStore)
    {
        customScenarioStore = newCustomScenarioStore;

        return this;
    }

    public TestGameViewModelBuilder WithSettingsStore(GameSettingsStore newSettingsStore)
    {
        settingsStore = newSettingsStore;

        return this;
    }

    public TestGameViewModelBuilder WithSettings(GameSettings newSettings)
    {
        settingsSource = new GameSettingsSource(newSettings);

        return this;
    }

    public TestGameViewModelBuilder WithSettingsSource(GameSettingsSource newSettingsSource)
    {
        settingsSource = newSettingsSource;

        return this;
    }

    public TestGameViewModelBuilder WithClientVersion(ClientVersion newClientVersion)
    {
        clientVersion = newClientVersion;

        return this;
    }

    public TestGameViewModelBuilder WithRandom(IRandomProvider newRandom)
    {
        random = newRandom;

        return this;
    }

    public GameViewModel Build()
    {
        return new GameViewModel(
            lifetime: null,
            assets,
            assetPreloader,
            audioPlayer,
            gameLoaders,
            saveStore,
            leaderStore,
            customScenarioStore,
            settingsStore,
            settingsSource,
            clientVersion,
            NullLog.Instance,
            random,
            SynchronousTaskScheduler.Instance);
    }
}
