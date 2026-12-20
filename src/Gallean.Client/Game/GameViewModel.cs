using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class GameViewModel : ObservableObject, IDisposable
{
    private readonly IControlledApplicationLifetime? lifetime;
    private readonly IAssetProvider assets;
    private readonly IAudioPlayer audioPlayer;
    private readonly IReadOnlyList<GameLoader> gameLoaders;
    private readonly GameSaveStore gameSaveStore;
    private readonly LeaderStore leaderStore;
    private readonly CustomScenarioStore customScenarioStore;
    private readonly GameSettingsStore gameSettingsStore;
    private readonly GameSettingsSource gameSettingsSource;
    private readonly ClientVersion clientVersion;
    private readonly ILog log;
    private readonly IRandomProvider random;
    private readonly TaskScheduler scheduler;
    private readonly ScreenStack screens;
    private GameModel? activeGame;
    private WorldState? savedState;

    public GameViewModel(
        IControlledApplicationLifetime? lifetime,
        IAssetProvider assets,
        IAssetPreloader assetPreloader,
        IAudioPlayer audioPlayer,
        IReadOnlyList<GameLoader> gameLoaders,
        GameSaveStore gameSaveStore,
        LeaderStore leaderStore,
        CustomScenarioStore customScenarioStore,
        GameSettingsStore gameSettingsStore,
        GameSettingsSource gameSettingsSource,
        ClientVersion clientVersion,
        ILog log,
        IRandomProvider random,
        TaskScheduler scheduler)
    {
        this.lifetime = lifetime;
        this.assets = assets;
        this.audioPlayer = audioPlayer;
        this.gameLoaders = gameLoaders;
        this.gameSaveStore = gameSaveStore;
        this.leaderStore = leaderStore;
        this.customScenarioStore = customScenarioStore;
        this.gameSettingsStore = gameSettingsStore;
        this.clientVersion = clientVersion;
        this.log = log;
        this.random = random;
        this.scheduler = scheduler;
        this.gameSettingsSource = gameSettingsSource;

        List<ModInfo> mods = [];

        foreach (GameLoader gameLoader in gameLoaders)
        {
            if (gameLoader.Mod is { } mod)
            {
                mods.Add(mod);
            }
        }

        AssetPreloader = assetPreloader;
        Mods = mods;
        Settings = gameSettingsSource.Current;
        Language = Settings.EffectiveInterfaceLanguage;

        screens = new ScreenStack(audioPlayer);
        screens.Changed += OnScreensChanged;

        Alert = new AlertViewModel();
        DevTools = new DevToolsViewModel(this);
    }

    public IAssetPreloader AssetPreloader { get; }
    public IReadOnlyList<ModInfo> Mods { get; }
    public IAssetMetadataProvider AssetMetadata => assets;
    public IReadOnlyList<AbstractScreenViewModel> Screens => screens.Screens;
    public AbstractScreenViewModel? RootScreen => screens.Root;
    public AbstractScreenViewModel? TopScreen => screens.Top;
    public AbstractScreenViewModel? LiveScreen => screens.Live;
    public bool PaintsOwnBackground => screens.PaintsOwnBackground;

    public AlertViewModel Alert { get; }
    public DevToolsViewModel DevTools { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWindowed))]
    public partial GameSettings Settings { get; private set; }

    [ObservableProperty]
    public partial Language Language { get; private set; }

    [ObservableProperty]
    public partial bool ShowHints { get; set; }

    public bool IsWindowed
    {
        get => Settings.Windowed;
        set
        {
            if (value != Settings.Windowed)
            {
                UpdateSettings(GameSettings.Create(
                    Settings.SoundVolume,
                    Settings.MusicVolume,
                    value,
                    Settings.RenderResolution,
                    Settings.AutoSaveInterval,
                    Settings.AutoSaveLimit,
                    Settings.BattleSpeed,
                    Settings.UiSize,
                    Settings.LockCursor,
                    Settings.MovementSpeed,
                    Settings.InterfaceLanguage,
                    Settings.AudioLanguage,
                    Settings.BattlePosition,
                    Settings.ReachHighlight,
                    Settings.AllowPathBattles,
                    Settings.MapGrid,
                    Settings.VoiceOver,

                    Settings.ConfirmEndTurn,
                    Settings.NintendoGamepadLayout,
                    Settings.CursorSpeedPercent,
                    Settings.CycleAllStacks));
            }
        }
    }

    public void PlaySound(AssetSoundKey key)
    {
        audioPlayer.PlaySound(key);
    }

    public void ShowInfo(IconMoniker icon, string caption, string? details)
    {
        Alert.Show(new Alert(AlertType.Info, icon, caption, details));
    }

    public void ShowError(string caption)
    {
        audioPlayer.PlaySound(new AssetSoundKey.Beep { ModId = null });
        Alert.Show(new Alert(AlertType.Error, IconMoniker.Warning, caption, Details: null));
    }

    public void Dispose()
    {
        screens.Changed -= OnScreensChanged;
        screens.Dispose();
        StopGame();
    }

    public void ShowScreen(AbstractScreenViewModel screen)
    {
        screens.Reset(screen);
    }

    public void OpenScreen(AbstractScreenViewModel screen)
    {
        screens.Open(screen);
    }

    public void CloseScreen(AbstractScreenViewModel screen)
    {
        screens.Close(screen);
    }

    public void ReplaceScreen(AbstractScreenViewModel screen, AbstractScreenViewModel replacement)
    {
        screens.Replace(screen, replacement);
    }

    public void ShowDetails(object content)
    {
        HideDetails();
        OpenScreen(new DetailsViewModel(content));
    }

    public void HideDetails()
    {
        if (TopScreen is DetailsViewModel details)
        {
            CloseScreen(details);
        }
    }

    public async Task<BattleScreenViewModel?> ShowBattleAsync(WorldScreenViewModel worldScreen, MusicQueue musicQueue)
    {
        GameModel gameModel = worldScreen.GameModel;
        BattleModel? battle = gameModel.ActiveBattle;

        Debug.Assert(battle is not null);

        BattleScreenViewModel? screen = null;
        try
        {
            screen = new BattleScreenViewModel(gameModel, battle, this, assets, AssetPreloader, musicQueue, random);

            await screen.LoadAsync();

            if (ReferenceEquals(RootScreen, worldScreen))
            {
                OpenScreen(screen);

                await screen.WaitTransitionStartAsync();

                return screen;
            }
            else
            {
                CloseScreen(screen);

                return null;
            }
        }
        catch (Exception ex)
        {
            log.Error("Failed to load battle.", ex);

            if (screen is not null)
            {
                CloseScreen(screen);
            }

            gameModel.DismissBattle(battle);
            StopGame();
            ShowScreen(new ErrorScreenViewModel(Tr("Failed to load battle.\n{0}", ex.Message), Tr("Back"), ShowMainMenuAsync));

            return null;
        }
    }

    public async Task ExecuteAiTurnsAsync(WorldScreenViewModel worldScreen)
    {
        GameModel gameModel = worldScreen.GameModel;

        while (ReferenceEquals(RootScreen, worldScreen))
        {
            GameSnapshot snapshot = gameModel.Snapshot;

            if (snapshot.IsGameEnded || snapshot.IsViewPlayerTurn)
            {
                break;
            }

            await gameModel.ExecuteAiActionAsync();
            await WaitForBattleAsync(gameModel);
        }
    }

    private static async Task WaitForBattleAsync(GameModel gameModel)
    {
        TaskCompletionSource completionSource = new();

        gameModel.PropertyChanged += OnBattleDismissed;
        try
        {
            if (gameModel.Snapshot.BattleState is not null)
            {
                await completionSource.Task;
            }
        }
        finally
        {
            gameModel.PropertyChanged -= OnBattleDismissed;
        }

        return;

        void OnBattleDismissed(object? sender, PropertyChangedEventArgs e)
        {
            if (gameModel.Snapshot.BattleState is null)
            {
                completionSource.TrySetResult();
            }
        }
    }

    [RelayCommand]
    private async Task ShowMainMenuAsync()
    {
        IReadOnlyList<GameSaveEntry> saves;

        try
        {
            saves = await gameSaveStore.EnumerateAsync();
        }
        catch (Exception ex)
        {
            log.Error("Failed to list saved games.", ex);
            saves = [];
        }

        StopGame();
        ShowScreen(new MainMenuScreenViewModel(this, saves));
    }

    [RelayCommand]
    private void OpenSettings()
    {
        OpenScreen(new SettingsScreenViewModel(this));
    }

    [RelayCommand]
    private void OpenExitPrompt()
    {
        if (TopScreen is not ExitPromptViewModel)
        {
            OpenScreen(new ExitPromptViewModel(this));
        }
    }

    [RelayCommand]
    private void ToggleWindowed()
    {
        IsWindowed = !IsWindowed;
    }

    partial void OnSettingsChanged(GameSettings value)
    {
        gameSettingsSource.Current = value;
    }

    public void UpdateSettings(GameSettings settings)
    {
        Language language = settings.EffectiveInterfaceLanguage;

        if (language != Settings.EffectiveInterfaceLanguage)
        {
            _ = SwitchLanguageAsync(language);
        }

        Settings = settings;

        audioPlayer.SoundVolume = settings.SoundVolumeRatio;
        audioPlayer.MusicVolume = settings.MusicVolumeRatio;
        gameSaveStore.AutoSaveLimit = settings.AutoSaveLimit;
        gameSettingsStore.Save(settings);
    }

    [RelayCommand]
    private async Task ShowCampaignSelectAsync()
    {
        await ShowModCampaignSelectAsync(modId: null);
    }

    public async Task ShowModCampaignSelectAsync(ModId? modId)
    {
        if (!CheckModAssets(modId))
        {
            return;
        }

        (IReadOnlyList<GameCampaign> Campaigns, IGameTextProvider Texts, IGameDefinitionProvider Definitions, IUnitStatsProvider Stats)? data = await TryLoadCampaignsAsync(modId);

        if (data is not null)
        {
            (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = data.Value;

            IReadOnlyList<GameCampaign> customCampaigns = await LoadCustomCampaignsAsync(modId);

            ShowScreen(new CampaignSelectScreenViewModel(this, AssetPreloader, texts, definitions, stats, campaigns, customCampaigns));
        }
    }

    [RelayCommand]
    private async Task ShowScenarioSelectAsync()
    {
        IReadOnlyList<ScenarioSelectSource>? sources = await TryLoadScenarioSelectSourcesAsync();

        if (sources is not null)
        {
            ShowScreen(new ScenarioSelectScreenViewModel(this, AssetPreloader, sources));
        }
    }

    [RelayCommand(CanExecute = nameof(CanStartGame))]
    private async Task StartGameAsync(GameConfiguration? configuration)
    {
        if (configuration is null)
        {
            return;
        }

        ModId? modId = GetModId(configuration);

        if (!CheckModAssets(modId))
        {
            return;
        }

        OpenScreen(new LoadingScreenViewModel(Tr("Loading quest…")));

        GameModel gameModel;

        try
        {
            CustomScenarioFile? customScenario = await LoadCustomScenarioFileAsync(configuration.ModId, configuration.CustomScenarioId);
            (GameSession session, IGameTextProvider texts) = await RunAsync(() => StartScenario(configuration, customScenario));

            gameModel = new GameModel(session, texts, log, scheduler)
            {
                CustomScenarioId = configuration.CustomScenarioId,
                ScenarioModId = configuration.ModId
            };
        }
        catch (CustomScenarioNotFoundException ex)
        {
            log.Error("Failed to load scenario.", ex);
            ShowScreen(new ErrorScreenViewModel(Tr("Failed to load quest.\n{0}", Tr("The custom quest is no longer available.")), Tr("Exit"), Exit));

            return;
        }
        catch (Exception ex)
        {
            log.Error("Failed to load scenario.", ex);
            ShowScreen(new ErrorScreenViewModel(Tr("Failed to load quest.\n{0}", ex.Message), Tr("Exit"), Exit));

            return;
        }

        WorldScreenViewModel worldScreen = StartGame(gameModel);
        ScenarioTextId? briefingId = gameModel.Scenario.Definition.InfoTexts.Briefing;

        if (briefingId is not null)
        {
            ShowScreen(CreateBriefingScreen(gameModel, briefingId.Value, _ => BeginGameAsync(gameModel, worldScreen)));
        }
        else
        {
            await BeginGameAsync(gameModel, worldScreen);
        }
    }

    private static CustomScenarioId? GetCustomScenarioId(GameSaveMetadata metadata)
    {
        if (metadata.CustomScenarioId is not null)
        {
            CustomScenarioId? id = CustomScenarioId.TryParse(metadata.CustomScenarioId);

            if (id is null)
            {
                throw new CustomScenarioNotFoundException(metadata.CustomScenarioId);
            }

            return id;
        }
        else
        {
            return null;
        }
    }

    private static ModId? GetModId(GameSaveMetadata metadata)
    {
        if (metadata.ConfigurationModId is not null)
        {
            return new ModId(metadata.ConfigurationModId);
        }
        else
        {
            return GetScenarioModId(metadata);
        }
    }

    private static ModId? GetModId(GameConfiguration configuration)
    {
        if (configuration.Configuration is not null)
        {
            return configuration.Configuration.ModId;
        }
        else
        {
            return configuration.ModId;
        }
    }

    private static ModId? GetScenarioModId(GameSaveMetadata metadata)
    {
        if (metadata.ModId is not null)
        {
            return new ModId(metadata.ModId);
        }
        else
        {
            return null;
        }
    }

    private GameLoader GetGameLoader(ModId? modId)
    {
        GameLoader? gameLoader = TryGetGameLoader(modId);

        if (gameLoader is null)
        {
            throw new InvalidOperationException($"The mod '{modId}' is not installed.");
        }

        return gameLoader;
    }

    private GameLoader? TryGetGameLoader(ModId? modId)
    {
        foreach (GameLoader gameLoader in gameLoaders)
        {
            if (gameLoader.Mod?.Id == modId)
            {
                return gameLoader;
            }
        }

        return null;
    }

    public bool CheckModAssets(ModId? modId)
    {
        GameLoader? gameLoader = TryGetGameLoader(modId);
        ModInfo? mod = gameLoader?.Mod;

        if (mod is not null)
        {
            if (!HasModAssets(mod.Id))
            {
                log.Write($"The assets of the mod '{mod.Id}' are not installed.");
                OpenScreen(new ModAssetsPromptViewModel(mod));

                return false;
            }
        }

        return true;
    }

    private bool HasModAssets(ModId modId)
    {
        return modId.Value switch
        {
            "mns" =>
                assets.GetOptionalAnimationMetadata(new AssetAnimationKey.BattleUnit(
                    new UnitDefinitionId("g000uu2001"), AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = modId }) is not null,
            "dzieje-nevendaar" =>
                assets.GetOptionalAnimationMetadata(new AssetAnimationKey.BattleUnit(
                    new UnitDefinitionId("g000uu9120"), AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = modId }) is not null,
            _ =>
                assets.ModIds.Contains(modId)
        };
    }

    private (GameSession Session, IGameTextProvider Texts) StartScenario(GameConfiguration configuration, CustomScenarioFile? customScenario)
    {
        GameLoader gameLoader = GetGameLoader(GetModId(configuration));

        if (configuration.Configuration is not null)
        {
            return gameLoader.CreateScenario(
                configuration.ModId,
                configuration.ScenarioId,
                customScenario,
                configuration.Configuration,
                Settings.EffectiveInterfaceLanguage);
        }
        else
        {
            return gameLoader.LoadScenario(
                configuration.ModId,
                configuration.ScenarioId,
                customScenario,
                worldState: null,
                Settings.EffectiveInterfaceLanguage);
        }
    }

    public async Task<IReadOnlyList<GameScenario>> ImportCustomScenariosAsync(IReadOnlyList<ScenarioImportFile> files)
    {
        LoadingScreenViewModel loadingScreen = new(Tr("Importing quests…"));
        List<GameScenario> scenarios = [];
        string? error = null;

        OpenScreen(loadingScreen);

        for (int index = 0; index < files.Count && error is null; index++)
        {
            ScenarioImportFile file = files[index];

            try
            {
                (GameScenario? scenario, string? missingId) = await LoadImportedScenarioAsync(file);

                if (scenario is not null)
                {
                    await customScenarioStore.SaveAsync(CustomScenarioFile.Create(scenario.ModId, CustomScenarioType.Scenario, file.Data));
                    scenarios.Add(scenario);
                }
                else
                {
                    log.Write($"Failed to import '{file.Name}'. Object '{missingId}' was not found.");
                    error = Tr("Failed to import {0}.\n{1}", file.Name, Tr("This quest uses objects that are neither in the base game nor in an installed mod ({0}).", missingId));
                }
            }
            catch (Exception ex)
            {
                log.Error($"Failed to import '{file.Name}'.", ex);
                error = Tr("Failed to import {0}.\n{1}", file.Name, ex.Message);
            }
        }

        CloseScreen(loadingScreen);

        if (error is not null)
        {
            OpenScreen(new ErrorScreenViewModel(error, Tr("Close")));
        }

        return scenarios;
    }

    private async Task<(GameScenario? Scenario, string? MissingId)> LoadImportedScenarioAsync(ScenarioImportFile file)
    {
        Language language = Settings.EffectiveInterfaceLanguage;
        GameScenario? result = null;
        string? missingId = null;

        foreach (GameLoader gameLoader in gameLoaders)
        {
            if (result is null)
            {
                CustomScenarioFile customScenario = CustomScenarioFile.Create(gameLoader.Mod?.Id, CustomScenarioType.Scenario, file.Data);

                try
                {
                    GameScenario scenario = await RunAsync(() => gameLoader.LoadCustomScenario(customScenario, language));
                    await RunAsync(() => gameLoader.LoadScenario(scenario.ModId, scenario.Id, customScenario, worldState: null, language));
                    result = scenario;
                }
                catch (GameDefinitionNotFoundException ex)
                {
                    missingId = ex.Id;
                }
            }
        }

        return (result, missingId);
    }

    public async Task<IReadOnlyList<GameCampaign>> ImportCustomCampaignsAsync(ModId? modId, IReadOnlyList<ScenarioImportFile> files)
    {
        GameLoader gameLoader = GetGameLoader(modId);
        LoadingScreenViewModel loadingScreen = new(Tr("Importing sagas…"));
        Language language = Settings.EffectiveInterfaceLanguage;
        List<GameCampaign> campaigns = [];
        string? error = null;

        OpenScreen(loadingScreen);

        for (int index = 0; index < files.Count && error is null; index++)
        {
            ScenarioImportFile file = files[index];

            try
            {
                CustomScenarioFile customScenario = CustomScenarioFile.Create(modId, CustomScenarioType.Campaign, file.Data);
                GameCampaign campaign = await RunAsync(() => gameLoader.LoadCustomCampaign(customScenario, language));

                foreach (GameScenario scenario in campaign.Scenarios)
                {
                    await RunAsync(() => gameLoader.LoadScenario(scenario.ModId, scenario.Id, customScenario, worldState: null, language));
                }

                await customScenarioStore.SaveAsync(customScenario);
                campaigns.Add(campaign);
            }
            catch (GameDefinitionNotFoundException ex)
            {
                log.Error($"Failed to import '{file.Name}'.", ex);
                error = Tr("Failed to import {0}.\n{1}", file.Name, Tr("This saga uses objects that are not in the base game ({0}).", ex.Id));
            }
            catch (Exception ex)
            {
                log.Error($"Failed to import '{file.Name}'.", ex);
                error = Tr("Failed to import {0}.\n{1}", file.Name, ex.Message);
            }
        }

        CloseScreen(loadingScreen);

        if (error is not null)
        {
            OpenScreen(new ErrorScreenViewModel(error, Tr("Close")));
        }

        return campaigns;
    }

    public async Task<bool> TryDeleteCustomScenarioAsync(ModId? modId, CustomScenarioId id)
    {
        try
        {
            await customScenarioStore.DeleteAsync(modId, id);

            return true;
        }
        catch (Exception ex)
        {
            log.Error("Failed to delete the custom quest.", ex);
            OpenScreen(new ErrorScreenViewModel(Tr("Failed to delete the custom quest.\n{0}", ex.Message), Tr("Close")));

            return false;
        }
    }

    private async Task<IReadOnlyList<GameScenario>> LoadCustomScenariosAsync(ModId? modId)
    {
        GameLoader gameLoader = GetGameLoader(modId);
        Language language = Settings.EffectiveInterfaceLanguage;
        List<GameScenario> scenarios = [];

        foreach (CustomScenarioFile file in await EnumerateCustomScenariosAsync(modId, CustomScenarioType.Scenario))
        {
            try
            {
                scenarios.Add(await RunAsync(() => gameLoader.LoadCustomScenario(file, language)));
            }
            catch (Exception ex)
            {
                log.Error($"Failed to load the custom quest '{file.Id}'.", ex);
            }
        }

        return scenarios;
    }

    private async Task<IReadOnlyList<GameCampaign>> LoadCustomCampaignsAsync(ModId? modId)
    {
        GameLoader gameLoader = GetGameLoader(modId);
        Language language = Settings.EffectiveInterfaceLanguage;
        List<GameCampaign> campaigns = [];

        foreach (CustomScenarioFile file in await EnumerateCustomScenariosAsync(modId, CustomScenarioType.Campaign))
        {
            try
            {
                campaigns.Add(await RunAsync(() => gameLoader.LoadCustomCampaign(file, language)));
            }
            catch (Exception ex)
            {
                log.Error($"Failed to load the custom saga '{file.Id}'.", ex);
            }
        }

        return campaigns;
    }

    private async Task<IReadOnlyList<CustomScenarioFile>> EnumerateCustomScenariosAsync(ModId? modId, CustomScenarioType type)
    {
        try
        {
            return await customScenarioStore.EnumerateAsync(modId, type);
        }
        catch (Exception ex)
        {
            log.Error("Failed to list custom quests.", ex);

            return [];
        }
    }

    private async Task<CustomScenarioFile?> LoadCustomScenarioFileAsync(ModId? modId, CustomScenarioId? id)
    {
        if (id is not null)
        {
            CustomScenarioId customScenarioId = id.Value;
            CustomScenarioFile? file = await customScenarioStore.TryLoadAsync(modId, customScenarioId);

            if (file is null)
            {
                throw new CustomScenarioNotFoundException(customScenarioId.Value);
            }

            return file;
        }
        else
        {
            return null;
        }
    }

    [RelayCommand]
    private async Task ContinueCampaignAsync()
    {
        if (activeGame is null)
        {
            return;
        }

        ScenarioId? nextScenarioId = activeGame.Scenario.Definition.NextScenarioId;

        if (nextScenarioId is not null)
        {
            if (LeaderExportScreenViewModel.CanExportLeader(activeGame))
            {
                OpenScreen(new LeaderExportScreenViewModel(activeGame, this));
            }
            else
            {
                await StartNextScenarioAsync(activeGame, nextScenarioId.Value, scenarioLeader: null);
            }
        }
    }

    [RelayCommand]
    private void ExportLeader()
    {
        if (activeGame is null)
        {
            return;
        }

        OpenScreen(new LeaderExportSelectScreenViewModel(activeGame, this, CloseScreen));
    }

    public async Task<IReadOnlyList<LeaderEntry>> EnumerateLeadersAsync(ModId? modId)
    {
        try
        {
            return await leaderStore.EnumerateAsync(modId);
        }
        catch (Exception ex)
        {
            log.Error("Failed to list exported leaders.", ex);

            return [];
        }
    }

    public async Task<bool> TryExportLeaderAsync(ModId? modId, ScenarioLeader leader)
    {
        try
        {
            await leaderStore.SaveAsync(modId, leader, DateTimeOffset.Now, clientVersion.Serialize());

            return true;
        }
        catch (Exception ex)
        {
            log.Error("Failed to export the leader.", ex);
            OpenScreen(new ErrorScreenViewModel(Tr("Failed to export the leader.\n{0}", ex.Message), Tr("Close")));

            return false;
        }
    }

    public async Task<bool> TryDeleteLeaderAsync(LeaderId id)
    {
        try
        {
            await leaderStore.DeleteAsync(id);

            return true;
        }
        catch (Exception ex)
        {
            log.Error("Failed to delete the exported leader.", ex);
            OpenScreen(new ErrorScreenViewModel(Tr("Failed to delete the exported leader.\n{0}", ex.Message), Tr("Close")));

            return false;
        }
    }

    public async Task StartNextScenarioAsync(GameModel gameModel, ScenarioId scenarioId, ScenarioLeader? scenarioLeader)
    {
        GameSnapshot snapshot = gameModel.Snapshot;
        WorldPlayer player = snapshot.WorldState.Players[snapshot.ViewPlayerId];
        LordDefinition lord = gameModel.Definitions.GetLord(player.LordId);
        ScenarioConfiguration configuration = new(
            [new ScenarioPlayerConfiguration(player.Race, lord.Category, player.FaceVariant, null, LeaderName: "")],
            snapshot.WorldState.Difficulty,
            scenarioLeader,
            gameModel.ModId);

        await StartGameCommand.ExecuteAsync(new GameConfiguration(scenarioId.Value, configuration, gameModel.CustomScenarioId, gameModel.ScenarioModId));
    }

    public void OpenBriefingScreen(GameModel gameModel)
    {
        ScenarioTextId? briefingId = gameModel.Scenario.Definition.InfoTexts.Briefing;

        if (briefingId is not null)
        {
            OpenScreen(CreateBriefingScreen(gameModel, briefingId.Value, async briefing => CloseScreen(briefing)));
        }
    }

    private BriefingScreenViewModel CreateBriefingScreen(
        GameModel gameModel,
        ScenarioTextId briefingId,
        Func<BriefingScreenViewModel, Task> continueAction)
    {
        ScenarioInfoTexts infoTexts = gameModel.Scenario.Definition.InfoTexts;
        AssetAnimationKey? video = TryGetBriefingVideo(gameModel);
        AssetSoundKey? voice = TryGetBriefingVoice(gameModel);
        MenuBackgroundViewModel? background;

        if (video is null)
        {
            background = MenuBackgroundViewModel.TryCreateRaceSelection(GetViewPlayerRace(gameModel), gameModel.ModId);
        }
        else
        {
            background = null;
        }

        return new BriefingScreenViewModel(
            gameModel.Texts.GetScenarioText(infoTexts.Name),
            gameModel.Texts.GetScenarioText(briefingId),
            new ScenarioTextFormatter(gameModel.Texts.Names),
            gameModel.Texts.GetScenarioText(infoTexts.Objective),
            background,
            video,
            voice,
            gameModel.ModId,
            audioPlayer,
            continueAction);
    }

    private AssetAnimationKey? TryGetBriefingVideo(GameModel gameModel)
    {
        AssetAnimationKey key = new AssetAnimationKey.BriefingVideo(new ScenarioId(gameModel.ScenarioId)) { ModId = gameModel.ModId };

        if (assets.GetOptionalAnimationMetadata(key) is not null)
        {
            return key;
        }
        else
        {
            return null;
        }
    }

    public void OpenGameEndedScreen(GameModel gameModel)
    {
        GameSnapshot snapshot = gameModel.Snapshot;
        WorldPlayerId? winnerId = snapshot.WorldState.ScenarioState.Winner;

        if (winnerId is not null && winnerId.Value == snapshot.ViewPlayerId)
        {
            OpenVictoryScreen(gameModel);
        }
        else
        {
            OpenScreen(CreateDefeatScreen(gameModel));
        }
    }

    private void OpenVictoryScreen(GameModel gameModel)
    {
        AssetAnimationKey? video = TryGetVictoryVideo(gameModel);
        AssetSoundKey? voice = TryGetVictoryVoice(gameModel);

        if (video is not null)
        {
            GameEndedScreenViewModel victory = CreateVictoryScreen(gameModel, voice: null);

            OpenScreen(new VictoryVideoScreenViewModel(video, voice, audioPlayer, victory));
        }
        else
        {
            OpenScreen(CreateVictoryScreen(gameModel, voice));
        }
    }

    private GameEndedScreenViewModel CreateVictoryScreen(GameModel gameModel, AssetSoundKey? voice)
    {
        ScenarioDefinition scenario = gameModel.Scenario.Definition;
        AssetSoundKey music = new AssetSoundKey.VictoryMusic(new ScenarioId(gameModel.ScenarioId)) { ModId = gameModel.ModId };

        return new GameEndedScreenViewModel(
            isVictory: true,
            gameModel.Texts.GetScenarioText(scenario.InfoTexts.Name),
            gameModel.Texts.GetScenarioText(scenario.InfoTexts.WinDebriefing),
            new ScenarioTextFormatter(gameModel.Texts.Names),
            MenuBackgroundViewModel.TryCreateRaceSelection(GetViewPlayerRace(gameModel), gameModel.ModId),
            ScreenMusic.Tracks(MusicQueue.Create([music], isLooping: false)),
            voice,
            this,
            canContinueCampaign: scenario.NextScenarioId is not null);
    }

    private GameEndedScreenViewModel CreateDefeatScreen(GameModel gameModel)
    {
        ScenarioDefinition scenario = gameModel.Scenario.Definition;
        AssetSoundKey music = new AssetSoundKey.BriefingMusic { ModId = gameModel.ModId };

        return new GameEndedScreenViewModel(
            isVictory: false,
            gameModel.Texts.GetScenarioText(scenario.InfoTexts.Name),
            gameModel.Texts.GetScenarioText(scenario.InfoTexts.LoseDebriefing),
            new ScenarioTextFormatter(gameModel.Texts.Names),
            MenuBackgroundViewModel.TryCreateRaceSelection(GetViewPlayerRace(gameModel), gameModel.ModId),
            ScreenMusic.Tracks(MusicQueue.Create([music], isLooping: false)),
            voice: null,
            this,
            canContinueCampaign: false);
    }

    private AssetAnimationKey? TryGetVictoryVideo(GameModel gameModel)
    {
        AssetAnimationKey key = new AssetAnimationKey.VictoryVideo(new ScenarioId(gameModel.ScenarioId)) { ModId = gameModel.ModId };

        if (assets.GetOptionalAnimationMetadata(key) is not null)
        {
            return key;
        }
        else
        {
            return null;
        }
    }

    private AssetSoundKey? TryGetVictoryVoice(GameModel gameModel)
    {
        AssetSoundKey key = new AssetSoundKey.VictoryVoice(new ScenarioId(gameModel.ScenarioId)) { ModId = gameModel.ModId };

        if (assets.GetOptionalStream(key) is not null)
        {
            return key;
        }
        else
        {
            return null;
        }
    }

    private AssetSoundKey? TryGetBriefingVoice(GameModel gameModel)
    {
        AssetSoundKey key = new AssetSoundKey.BriefingVoice(new ScenarioId(gameModel.ScenarioId)) { ModId = gameModel.ModId };

        if (assets.GetOptionalStream(key) is not null)
        {
            return key;
        }
        else
        {
            return null;
        }
    }

    private static WorldRace GetViewPlayerRace(GameModel gameModel)
    {
        GameSnapshot snapshot = gameModel.Snapshot;
        WorldPlayer player = snapshot.WorldState.Players[snapshot.ViewPlayerId];

        return player.Race;
    }

    private async Task BeginGameAsync(GameModel gameModel, WorldScreenViewModel worldScreen)
    {
        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        await PlayAsync(gameModel, worldScreen);
    }

    private async Task PlayAsync(GameModel gameModel, WorldScreenViewModel worldScreen)
    {
        if (!await TryShowWorldAsync(gameModel, worldScreen))
        {
            return;
        }

        await ExecuteAiTurnsAsync(worldScreen);
    }

    private static bool CanStartGame(GameConfiguration? configuration)
    {
        return configuration is not null;
    }

    [RelayCommand]
    private async Task ShowLoadGameAsync()
    {
        IReadOnlyList<GameSaveEntry>? saves = await TryEnumerateSavesAsync();

        if (saves is not null)
        {
            OpenScreen(new LoadGameScreenViewModel(this, saves));
        }
    }

    [RelayCommand(CanExecute = nameof(CanLoadGame))]
    private async Task LoadGameAsync(GameSaveEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        if (entry.Metadata.IsSuccessful && !CheckModAssets(GetModId(entry.Metadata.Value)))
        {
            return;
        }

        if (activeGame is not null &&
            activeGame.Snapshot.WorldState != savedState &&
            !activeGame.Snapshot.IsGameEnded)
        {
            OpenScreen(new ConfirmPromptViewModel(
                TrSpans("Load game"),
                TrSpans("Do you want to load \"{0}\"? Unsaved progress will be lost.", entry.Metadata.Value.Name),
                Tr("Load"),
                ConfirmPromptType.Primary,
                () => LoadSaveAsync(entry)));
        }
        else
        {
            await LoadSaveAsync(entry);
        }
    }

    private static bool CanLoadGame(GameSaveEntry? entry)
    {
        return entry is not null;
    }

    private async Task LoadSaveAsync(GameSaveEntry entry)
    {
        OpenScreen(new LoadingScreenViewModel(Tr("Loading saved game…")));

        GameModel gameModel;

        try
        {
            GameSave? save = await gameSaveStore.TryLoadAsync(entry.Id);

            if (save is null)
            {
                await ShowMainMenuAsync();
                OpenScreen(new ErrorScreenViewModel(Tr("The saved game is no longer available."), Tr("Close")));

                return;
            }

            ModId? modId = GetModId(save.Metadata);
            GameLoader? gameLoader = TryGetGameLoader(modId);

            if (gameLoader is null)
            {
                await ShowMainMenuAsync();
                OpenScreen(new ErrorScreenViewModel(Tr("The saved game needs the mod {0}.", modId), Tr("Close")));

                return;
            }

            ModId? scenarioModId = GetScenarioModId(save.Metadata);
            CustomScenarioId? customScenarioId = GetCustomScenarioId(save.Metadata);
            CustomScenarioFile? customScenario = await LoadCustomScenarioFileAsync(scenarioModId, customScenarioId);
            (GameSession session, IGameTextProvider texts) = await RunAsync(() => gameLoader.LoadScenario(
                scenarioModId,
                save.Metadata.ScenarioId,
                customScenario,
                save.WorldState,
                Settings.EffectiveInterfaceLanguage));

            gameModel = new GameModel(session, texts, log, scheduler)
            {
                CustomScenarioId = customScenarioId,
                ScenarioModId = scenarioModId
            };
        }
        catch (CustomScenarioNotFoundException ex)
        {
            log.Error("Failed to load saved game.", ex);
            ShowScreen(new ErrorScreenViewModel(Tr("Failed to load saved game.\n{0}", Tr("The custom quest is no longer available.")), Tr("Back"), ShowMainMenuAsync));

            return;
        }
        catch (Exception ex)
        {
            log.Error("Failed to load saved game.", ex);
            ShowScreen(new ErrorScreenViewModel(Tr("Failed to load saved game.\n{0}", ex.Message), Tr("Back"), ShowMainMenuAsync));

            return;
        }

        WorldScreenViewModel worldScreen = StartGame(gameModel);

        await gameModel.World.DispatchCommandAsync(new WorldResumeGameCommand());

        await PlayAsync(gameModel, worldScreen);
    }

    [RelayCommand]
    private void Exit()
    {
        lifetime?.Shutdown();
    }

    [RelayCommand]
    private void Escape()
    {
        TopScreen?.Close();
    }

    [RelayCommand]
    private void ToggleGameMenu()
    {
        if (TopScreen is GameMenuViewModel or SettingsScreenViewModel)
        {
            TopScreen.Close();
        }
        else if (TopScreen is MainMenuScreenViewModel)
        {
            OpenSettings();
        }
        else if (TopScreen is not ExitPromptViewModel)
        {
            GameModel? gameModel = activeGame ??
                                   (TopScreen as AbstractGameScreenViewModel)?.GameModel ??
                                   (RootScreen as AbstractGameScreenViewModel)?.GameModel;

            if (gameModel is not null)
            {
                OpenScreen(new GameMenuViewModel(gameModel, this));
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanContinue))]
    private void Continue()
    {
        TopScreen?.Close();
    }

    private bool CanContinue()
    {
        return TopScreen is { CanContinue: true };
    }

    [RelayCommand]
    private async Task ExitGameAsync()
    {
        if (activeGame is not null && activeGame.Snapshot.IsSaveAllowed)
        {
            if (await TryAutoSaveAsync(activeGame, Tr("Exit save"), GameSaveType.Exit, activeGame.Snapshot.WorldState))
            {
                await ShowMainMenuAsync();
            }
        }
        else
        {
            await ShowMainMenuAsync();
        }
    }

    public async Task ShowSaveGameAsync(GameModel gameModel, Action onSaved)
    {
        IReadOnlyList<GameSaveEntry>? saves = await TryEnumerateSavesAsync();

        if (saves is not null)
        {
            OpenScreen(new SaveGameScreenViewModel(gameModel, this, saves, onSaved));
        }
    }

    public async Task<GameSaveEntry?> SaveGameAsync(GameModel gameModel, GameSaveId? id, string name)
    {
        WorldState state = gameModel.Snapshot.WorldState;
        GameLoader gameLoader = GetGameLoader(gameModel.ModId);
        ModInfo? mod = gameLoader.Mod;

        GameSaveMetadata metadata = new(
            name,
            GameSaveType.Manual,
            gameModel.ScenarioId,
            gameModel.ScenarioName,
            state.TurnInfo.TurnNumber,
            DateTimeOffset.Now,
            clientVersion.Serialize(),
            gameModel.CustomScenarioId?.Value,
            gameModel.ScenarioModId?.Value,
            mod?.Version,
            mod?.Id.Value);

        try
        {
            GameSaveEntry entry = await gameSaveStore.SaveAsync(id, metadata, state);
            UpdateSavedState(gameModel, state);

            return entry;
        }
        catch (Exception ex)
        {
            log.Error("Failed to save game.", ex);
            OpenScreen(new ErrorScreenViewModel(Tr("Failed to save game.\n{0}", ex.Message), Tr("Close")));

            return null;
        }
    }

    public async Task WriteExitSaveAsync()
    {
        if (activeGame is not null && activeGame.Snapshot.IsSaveAllowed)
        {
            await TryAutoSaveAsync(activeGame, Tr("Exit save"), GameSaveType.Exit, activeGame.Snapshot.WorldState);
        }
    }

    [RelayCommand]
    private async Task QuickSaveAsync()
    {
        if (activeGame is not null && activeGame.Snapshot.IsSaveAllowed)
        {
            string name = Tr("Quick save");

            if (await TryAutoSaveAsync(activeGame, name, GameSaveType.Quick, activeGame.Snapshot.WorldState))
            {
                ShowInfo(IconMoniker.SaveGame, Tr("Game saved"), name);
            }
        }
        else
        {
            audioPlayer.PlaySound(new AssetSoundKey.Beep { ModId = null });
        }
    }

    [RelayCommand]
    private async Task QuickLoadAsync()
    {
        if (TopScreen is LoadingScreenViewModel or ConfirmPromptViewModel)
        {
            return;
        }

        IReadOnlyList<GameSaveEntry>? saves = await TryEnumerateSavesAsync();

        if (saves is not null)
        {
            GameSaveEntry? quickSave = saves.FirstOrDefault(entry => entry.Metadata is { IsSuccessful: true, Value.Type: GameSaveType.Quick });

            if (quickSave is not null)
            {
                await LoadGameAsync(quickSave);
            }
            else
            {
                audioPlayer.PlaySound(new AssetSoundKey.Beep { ModId = null });
            }
        }
    }

    public async Task<bool> TryAutoSaveAsync(GameModel gameModel, string name, GameSaveType type, WorldState state)
    {
        GameLoader gameLoader = GetGameLoader(gameModel.ModId);
        ModInfo? mod = gameLoader.Mod;

        GameSaveMetadata metadata = new(
            name,
            type,
            gameModel.ScenarioId,
            gameModel.ScenarioName,
            state.TurnInfo.TurnNumber,
            DateTimeOffset.Now,
            clientVersion.Serialize(),
            gameModel.CustomScenarioId?.Value,
            gameModel.ScenarioModId?.Value,
            mod?.Version,
            mod?.Id.Value);

        try
        {
            await gameSaveStore.SaveAsync(null, metadata, state);
            UpdateSavedState(gameModel, state);

            return true;
        }
        catch (Exception ex)
        {
            log.Error("Failed to autosave the game.", ex);
            OpenScreen(new ErrorScreenViewModel(Tr("Failed to autosave the game.\n{0}", ex.Message), Tr("Close")));

            return false;
        }
    }

    private void UpdateSavedState(GameModel gameModel, WorldState state)
    {
        if (ReferenceEquals(gameModel, activeGame))
        {
            savedState = state;
        }
    }

    public async Task<bool> TryDeleteSaveAsync(GameSaveId id)
    {
        try
        {
            await gameSaveStore.DeleteAsync(id);

            return true;
        }
        catch (Exception ex)
        {
            log.Error("Failed to delete the saved game.", ex);
            OpenScreen(new ErrorScreenViewModel(Tr("Failed to delete the saved game.\n{0}", ex.Message), Tr("Close")));

            return false;
        }
    }

    private async Task<IReadOnlyList<GameSaveEntry>?> TryEnumerateSavesAsync()
    {
        try
        {
            return await gameSaveStore.EnumerateAsync();
        }
        catch (Exception ex)
        {
            log.Error("Failed to list saved games.", ex);
            OpenScreen(new ErrorScreenViewModel(Tr("Failed to list saved games.\n{0}", ex.Message), Tr("Close")));

            return null;
        }
    }

    private async Task<(IReadOnlyList<GameCampaign> Campaigns, IGameTextProvider Texts, IGameDefinitionProvider Definitions, IUnitStatsProvider Stats)?> TryLoadCampaignsAsync(ModId? modId)
    {
        OpenScreen(new LoadingScreenViewModel(Tr("Loading data…")));

        try
        {
            GameLoader gameLoader = GetGameLoader(modId);

            return await RunAsync(() => gameLoader.LoadCampaigns(Settings.EffectiveInterfaceLanguage));
        }
        catch (Exception ex)
        {
            log.Error("Failed to load scenarios.", ex);
            ShowScreen(new ErrorScreenViewModel(Tr("Failed to load quests.\n{0}", ex.Message), Tr("Exit"), Exit));

            return null;
        }
    }

    private async Task<IReadOnlyList<ScenarioSelectSource>?> TryLoadScenarioSelectSourcesAsync()
    {
        OpenScreen(new LoadingScreenViewModel(Tr("Loading data…")));

        try
        {
            List<ScenarioSelectSource> sources = [];

            foreach (GameLoader gameLoader in gameLoaders)
            {
                (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = await RunAsync(() => gameLoader.LoadCampaigns(Settings.EffectiveInterfaceLanguage));
                IReadOnlyList<GameScenario> customScenarios = await LoadCustomScenariosAsync(gameLoader.Mod?.Id);

                sources.Add(new ScenarioSelectSource(gameLoader.Mod, texts, definitions, stats, campaigns, customScenarios));
            }

            return sources;
        }
        catch (Exception ex)
        {
            log.Error("Failed to load scenarios.", ex);
            ShowScreen(new ErrorScreenViewModel(Tr("Failed to load quests.\n{0}", ex.Message), Tr("Exit"), Exit));

            return null;
        }
    }

    private async Task<bool> TryShowWorldAsync(GameModel gameModel, WorldScreenViewModel worldScreen)
    {
        try
        {
            AssetPreloadPlan worldPlan = await RunAsync(() =>
            {
                GameSnapshot snapshot = gameModel.Snapshot;
                WorldRenderRequest renderRequest = worldScreen.RenderRequest;
                WorldRenderComposer renderComposer = new(gameModel.Definitions, gameModel.Scenario, assets);
                WorldRenderState renderState = renderComposer.Compose(renderRequest);
                WorldPlayer viewPlayer = snapshot.WorldState.Players[snapshot.ViewPlayerId];
                CapitalSceneViewModel? capitalScene = CapitalSceneViewModel.Create(
                    assets,
                    viewPlayer.Race,
                    viewPlayer.Buildings.Acquired,
                    constructedBuildingId: null,
                    gameModel.Definitions,
                    gameModel.Texts);

                return WorldAssetPreloadPlan.BuildWorld(renderState, capitalScene);
            });

            using IDisposable leases = await AssetPreloader.PreloadAsync([.. worldPlan.InitialRequired, .. worldPlan.InitialOptional]);
        }
        catch (Exception ex)
        {
            log.Error("Failed to load world.", ex);

            CloseScreen(worldScreen);
            StopGame();
            ShowScreen(new ErrorScreenViewModel(Tr("Failed to load world.\n{0}", ex.Message), Tr("Back"), ShowMainMenuAsync));

            return false;
        }

        ShowScreen(worldScreen);

        return true;
    }

    private WorldScreenViewModel StartGame(GameModel gameModel)
    {
        StopGame();
        activeGame = gameModel;

        return new WorldScreenViewModel(gameModel, this, random);
    }

    private void StopGame()
    {
        GameModel? gameModel = activeGame;

        if (gameModel is null)
        {
            return;
        }

        activeGame = null;
        savedState = null;
        gameModel.Dispose();
    }

    private void OnScreensChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(RootScreen));
        OnPropertyChanged(nameof(TopScreen));
        OnPropertyChanged(nameof(LiveScreen));
        OnPropertyChanged(nameof(PaintsOwnBackground));
    }

    private async Task SwitchLanguageAsync(Language language)
    {
        TextCatalog catalog = TextCatalogLoader.Load(language);
        catalog.MakeCurrent();

        if (activeGame is not null)
        {
            await ReloadGameTextsAsync(activeGame, language);
        }

        Language = language;
    }

    private async Task ReloadGameTextsAsync(GameModel gameModel, Language language)
    {
        try
        {
            GameLoader gameLoader = GetGameLoader(gameModel.ModId);
            CustomScenarioFile? customScenario = await LoadCustomScenarioFileAsync(gameModel.ScenarioModId, gameModel.CustomScenarioId);
            IGameTextProvider texts = await RunAsync(() => gameLoader.LoadTexts(gameModel.ScenarioModId, gameModel.ScenarioId, customScenario, language));

            if (activeGame == gameModel)
            {
                gameModel.Texts = texts;
            }
        }
        catch (Exception ex)
        {
            log.Error("Failed to reload the game texts.", ex);
        }
    }

    private Task<TResult> RunAsync<TResult>(Func<TResult> work)
    {
        return Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.DenyChildAttach, scheduler);
    }
}
