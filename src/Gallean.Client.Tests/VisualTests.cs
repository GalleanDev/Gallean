using System.Collections.Immutable;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

[Explicit]
[NonParallelizable]
[Category("Visual")]
public sealed class VisualTests
{
    private const int BaseWidth = 1366;
    private const int BaseHeight = 768;

    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(60);

    private IAssetProvider assets = null!;
    private CleanupList cleanupList = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        assets = TestAssets.LoadOrIgnore();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        (assets as IDisposable)?.Dispose();
    }

    [SetUp]
    public void SetUp()
    {
        cleanupList = new CleanupList();
    }

    [TearDown]
    public void TearDown()
    {
        cleanupList.Dispose();
    }

    private (GameViewModel Game, GameView Window) Initialize(Sandbox sb, int width, int height)
    {
        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView view = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = width,
            Height = height
        };

        AssetScope.SetAssets(view, assets);
        AudioScope.SetAudio(view, audioPlayer);
        RegisterWindow(view);
        cleanupList.Add(gameViewModel);
        view.Show();

        return (gameViewModel, view);
    }

    private void RegisterWindow(Window window)
    {
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
    }

    private GameModel LoadScenario(WorldState? worldState)
    {
        GameLoader loader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (GameSession session, IGameTextProvider texts) = loader.LoadScenario(scenarioModId: null, "S107SC0000", customScenario: null, worldState, Language.English);

        return cleanupList.Add(new GameModel(session, texts, NullLog.Instance, SynchronousTaskScheduler.Instance));
    }

    private static BattleUnit MakeBattleUnit(int id, UnitDefinitionId definitionId, BattleSide side, GameModel gameModel)
    {
        UnitDefinition definition = gameModel.Definitions.GetUnit(definitionId);

        return new BattleUnit(
            new BattleUnitId(id),
            null,
            definitionId,
            side,
            definition.MaxHitpoints,
            Experience: 0,
            ExperienceGained: 0,
            definition.Level,
            Modifiers: [],
            StatusEffects: [],
            SummonerId: null,
            EquipmentAttackIds: [],
            Name: null,
            IsTypeLocked: false);
    }

    private static WorldPlayerBuildingDefinition MakeBuildingDefinition(WorldPlayerBuildingDefinitionId id)
    {
        return new WorldPlayerBuildingDefinition(
            Id: id,
            NameTextId: new GlobalTextId("name"),
            DescriptionTextId: new GlobalTextId("description"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Unit,
            UnitBranch: null,
            IsSideshow: false,
            Level: 1,
            Cost: WorldResourceSet.Empty,
            UnitIds: []);
    }

    private static ScenarioEventPopupMessage MakeScenarioPopupMessage(
        GameModel gameModel,
        string text,
        UnitDefinitionId unitId,
        bool isPortraitLeft)
    {
        UnitDefinition definition = gameModel.Definitions.GetUnit(unitId);
        GlobalText name = gameModel.Texts.GetGlobalText(definition.NameTextId);

        return new ScenarioEventPopupMessage(
            [
                new ScenarioTextSpan(text, ScenarioTextSpanType.Text)
            ],
            Emote: null,
            name.Text,
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(unitId)) { ModId = null },
            isPortraitLeft,
            new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId(text)) { ModId = null });
    }

    private static async Task CaptureAsync(Window window)
    {
        string name = GetScreenshotName();

        await SaveScreenshotAsync(window, name);
    }

    private static async Task CaptureAsync(Window window, string step)
    {
        string name = GetScreenshotName();

        await SaveScreenshotAsync(window, $"{name}-{step}");
    }

    private static string GetScreenshotName()
    {
        string testName = Assert.NotNull(TestContext.CurrentContext.Test.MethodName);

        Assert.That(testName, Does.EndWith("Test"));

        string subject = testName.Remove(testName.Length - "Test".Length);
        StringBuilder sb = new();

        foreach (char letter in subject)
        {
            if (char.IsUpper(letter) && sb.Length > 0)
            {
                sb.Append('-');
            }

            sb.Append(char.ToLowerInvariant(letter));
        }

        return sb.ToString();
    }

    private static async Task SaveScreenshotAsync(Window window, string name)
    {
        await WaitUntilAsync(() => HasStableState(window));

        Assert.That(HasStableState(window), Is.True);

        await SkipFramesAsync(5);

        using WriteableBitmap bitmap = Assert.NotNull(window.CaptureRenderedFrame());

        string directory = Path.Combine(AppContext.BaseDirectory, "Screenshots");
        Directory.CreateDirectory(directory);

        string path = Path.Combine(directory, $"{name}.png");
        bitmap.Save(path, PngBitmapEncoderOptions.Default);

        TestContext.AddTestAttachment(path, name);
        await TestContext.Out.WriteLineAsync($"Wrote screenshot: {path}");
    }

    private static bool HasStableState(Window window)
    {
        foreach (ScreenPanel panel in window.GetVisualDescendants().OfType<ScreenPanel>())
        {
            foreach (Control screen in panel.Children)
            {
                if (screen.IsVisible && screen.Opacity < 1)
                {
                    return false;
                }
            }
        }

        foreach (WorldScreenView view in window.GetVisualDescendants().OfType<WorldScreenView>())
        {
            if (view.IsEffectivelyVisible)
            {
                WorldScreenViewModel world = Assert.IsOfType<WorldScreenViewModel>(view.DataContext);
                WorldScreenSnapshot? snapshot = view.SnapshotWorker?.Current;

                if (!ReferenceEquals(snapshot?.RenderRequest, world.RenderRequest))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static async Task<WorldScreenView> WaitForWorldAsync(GameView window)
    {
        await SkipFramesAsync(5);

        GameViewModel game = Assert.IsOfType<GameViewModel>(window.DataContext);
        WorldScreenView view = window.GetVisualDescendants().OfType<WorldScreenView>().First();
        WorldScreenSnapshotWorker worker = Assert.NotNull(view.SnapshotWorker);

        await WaitUntilAsync(() =>
        {
            if (worker.Exception is not null)
            {
                return true;
            }

            return worker.Current is not null && !game.Screens.OfType<LoadingScreenViewModel>().Any();
        });

        Assert.That(worker.Exception, Is.Null);
        Assert.That(worker.Current, Is.Not.Null);
        Assert.That(game.Screens, Has.None.InstanceOf<LoadingScreenViewModel>());

        return view;
    }

    private static async Task WaitForBattleAsync(GameView window)
    {
        await SkipFramesAsync(5);

        GameViewModel game = Assert.IsOfType<GameViewModel>(window.DataContext);
        BattleScreenViewModel battle = Assert.IsOfType<BattleScreenViewModel>(game.RootScreen);
        BattleScreenView view = window.GetVisualDescendants().OfType<BattleScreenView>().First();
        Panel panel = view.GetVisualDescendants().OfType<Panel>().First(panel => panel.Classes.Contains("hud"));

        await WaitUntilAsync(() => battle.TransitionState is null && panel.Opacity >= 1);

        Assert.That(battle.TransitionState, Is.Null);
        Assert.That(panel.Opacity, Is.EqualTo(1.0));
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        while (!condition() && stopwatch.Elapsed < WaitTimeout)
        {
            await SkipFramesAsync(5);
        }
    }

    private static void ClickMouseButton(GameView window, WorldScreenView view, WorldPosition position, MouseButton button)
    {
        Matrix viewMatrix = view.Camera.GetViewMatrix();
        Point tile = WorldTransform.ToWorldPoint(position);
        Point point = tile.Transform(viewMatrix);

        window.MouseDown(Assert.NotNull(view.World.TranslatePoint(point, window)), button);
    }

    private static async Task SkipFramesAsync(int count)
    {
        Dispatcher.UIThread.RunJobs();

        for (int frame = 0; frame < count; frame++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();

            await Task.Delay(TimeSpan.FromMilliseconds(16));
        }
    }

    [AvaloniaTest]
    public async Task MainMenuTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task MainMenuContinueTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        GameSaveEntry latestSave = new(
            new GameSaveId(1),
            Result<GameSaveMetadata>.FromValue(new GameSaveMetadata("Before the siege", GameSaveType.Manual, gameModel.ScenarioId, gameModel.ScenarioName, 12, new DateTimeOffset(2026, 3, 4, 18, 30, 0, TimeSpan.Zero), "0.1.0+2d40300")));

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, [latestSave]));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task MainMenuHoverTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await SkipFramesAsync(5);

        MainMenuScreenView view = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
        Button button = view.NewCampaign;

        Point center = new(button.Bounds.Width / 2.0, button.Bounds.Height / 2.0);

        window.MouseMove(Assert.NotNull(button.TranslatePoint(center, window)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task MainMenuContinueHoverTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        GameSaveEntry latestSave = new(
            new GameSaveId(1),
            Result<GameSaveMetadata>.FromValue(new GameSaveMetadata("Before the siege", GameSaveType.Manual, gameModel.ScenarioId, gameModel.ScenarioName, 12, new DateTimeOffset(2026, 3, 4, 18, 30, 0, TimeSpan.Zero), "0.1.0+2d40300")));

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, [latestSave]));

        await SkipFramesAsync(5);

        MainMenuScreenView view = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
        Button button = view.Continue;

        Point center = new(button.Bounds.Width / 2.0, button.Bounds.Height / 2.0);

        window.MouseMove(Assert.NotNull(button.TranslatePoint(center, window)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task MainMenuFocusTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await SkipFramesAsync(5);

        MainMenuScreenView view = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
        view.NewCampaign.Focus(NavigationMethod.Tab);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task MainMenuWideTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1600, 900);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task MainMenuUltraWideTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1720, 720);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task MainMenuFullHdTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1920, 1080);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task SettingsTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        SettingsScreenViewModel settings = new(gameViewModel);
        settings.SoundVolume = 35;
        settings.MusicVolume = 70;
        settings.RenderResolution = 75;
        settings.AutoSaveInterval = 10;

        gameViewModel.OpenScreen(settings);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task SettingsRussianTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        SettingsScreenViewModel settings = new(gameViewModel);
        settings.InterfaceLanguage = Language.Russian;

        gameViewModel.OpenScreen(settings);

        await CaptureAsync(window);

        settings.InterfaceLanguage = Language.English;
    }

    [AvaloniaTest]
    public async Task SettingsFocusTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));
        gameViewModel.OpenScreen(new SettingsScreenViewModel(gameViewModel));

        await SkipFramesAsync(5);

        CheckBox checkBox = window.GetVisualDescendants().OfType<CheckBox>().First();
        checkBox.Focus(NavigationMethod.Tab);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task SettingsDropDownTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));
        gameViewModel.OpenScreen(new SettingsScreenViewModel(gameViewModel));

        await SkipFramesAsync(5);

        ComboBox comboBox = window.GetVisualDescendants().OfType<ComboBox>().First();
        comboBox.IsDropDownOpen = true;

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task SettingsLanguageDropDownTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        SettingsScreenViewModel settings = new(gameViewModel);
        gameViewModel.OpenScreen(settings);

        await SkipFramesAsync(5);

        ComboBox comboBox = window.GetVisualDescendants().OfType<ComboBox>().First(candidate => candidate.ItemsSource == settings.Languages);
        comboBox.IsDropDownOpen = true;

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task SettingsUiSizeTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1920, 1080);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        SettingsScreenViewModel settings = new(gameViewModel);
        settings.UiSize = UiSize.Large;

        gameViewModel.OpenScreen(settings);

        await SkipFramesAsync(5);

        ComboBox comboBox = window.GetVisualDescendants().OfType<ComboBox>().First();
        comboBox.IsDropDownOpen = true;

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task LoadGameTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        GameSaveStore store = new(sb.GetPath("saves"), 10);

        await store.SaveAsync(
            new GameSaveId(1),
            new GameSaveMetadata("Before the siege", GameSaveType.Manual, gameModel.ScenarioId, gameModel.ScenarioName, 12, new DateTimeOffset(2026, 3, 4, 18, 30, 0, TimeSpan.Zero), "0.1.0+2d40300"),
            gameModel.Snapshot.WorldState);

        await store.SaveAsync(
            new GameSaveId(2),
            new GameSaveMetadata("First contact", GameSaveType.Manual, gameModel.ScenarioId, gameModel.ScenarioName, 3, new DateTimeOffset(2026, 3, 1, 9, 15, 0, TimeSpan.Zero), "0.1.0+2d40300"),
            gameModel.Snapshot.WorldState);
        sb.WriteTextFile(Path.Combine("saves", "save-3.json.gz"), "damaged");

        await using (FileStream stream = File.Create(sb.GetPath(Path.Combine("saves", "save-4.json.gz"))))
        await using (GZipStream compressStream = new(stream, CompressionLevel.Optimal))
        {
            compressStream.Write("""
                {
                  "formatVersion": 34,
                  "metadata": {
                    "name": "Old campaign",
                    "type": "Manual",
                    "scenarioId": "S137SC0000",
                    "scenarioName": "Conquest of Thelena",
                    "turnNumber": 21,
                    "savedAt": "2026-02-20T21:45:00+00:00",
                    "savedBy": "0.0.9+1c2b3a4d5e6f"
                  },
                  "worldState": {}
                }
                """u8);
        }

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await gameViewModel.ShowLoadGameCommand.ExecuteAsync(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task LoadGameScrollTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        GameSaveStore store = new(sb.GetPath("saves"), 10);

        for (int index = 1; index <= 8; index++)
        {
            await store.SaveAsync(
                new GameSaveId(index),
                new GameSaveMetadata($"Autosave {index}", GameSaveType.Turn, gameModel.ScenarioId, gameModel.ScenarioName, index, new DateTimeOffset(2026, 3, index, 18, 30, 0, TimeSpan.Zero), "0.1.0+2d40300"),
                gameModel.Snapshot.WorldState);
        }

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await gameViewModel.ShowLoadGameCommand.ExecuteAsync(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task LoadGameEmptyTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await gameViewModel.ShowLoadGameCommand.ExecuteAsync(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task SaveGameTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        GameSaveStore store = new(sb.GetPath("saves"), 10);

        await store.SaveAsync(
            new GameSaveId(1),
            new GameSaveMetadata("Before the siege", GameSaveType.Manual, gameModel.ScenarioId, gameModel.ScenarioName, 12, new DateTimeOffset(2026, 3, 4, 18, 30, 0, TimeSpan.Zero), "0.1.0+2d40300"),
            gameModel.Snapshot.WorldState);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        GameMenuViewModel menu = new(gameModel, gameViewModel);
        gameViewModel.OpenScreen(menu);

        await menu.SaveGameCommand.ExecuteAsync(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task GameMenuTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenGameMenuCommand.Execute(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task LeaderExportSelectTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenGameMenuCommand.Execute(null);

        GameMenuViewModel menu = Assert.IsOfType<GameMenuViewModel>(gameViewModel.TopScreen);
        menu.ExportLeaderCommand.Execute(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task SaveGameEmptyTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        GameMenuViewModel menu = new(gameModel, gameViewModel);
        gameViewModel.OpenScreen(menu);

        await menu.SaveGameCommand.ExecuteAsync(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CampaignSelectTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new CampaignSelectScreenViewModel(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, campaigns, customCampaigns: []));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CampaignSelectWideTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1600, 900);

        gameViewModel.ShowScreen(new CampaignSelectScreenViewModel(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, campaigns, customCampaigns: []));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CampaignSelectUltraWideTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1720, 720);

        gameViewModel.ShowScreen(new CampaignSelectScreenViewModel(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, campaigns, customCampaigns: []));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CampaignSelectFullHdTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1920, 1080);

        gameViewModel.ShowScreen(new CampaignSelectScreenViewModel(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, campaigns, customCampaigns: []));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CampaignSelectUndeadTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        CampaignSelectScreenViewModel screen = new(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, campaigns, customCampaigns: []);
        screen.SelectedCampaign = screen.MainCampaigns.First(item => item.Campaign.PlayRace.Race == WorldRace.Undead);
        gameViewModel.ShowScreen(screen);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CampaignSelectElfTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        CampaignSelectScreenViewModel screen = new(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, campaigns, customCampaigns: []);
        screen.SelectedCampaign = screen.MainCampaigns.First(item => item.Campaign.PlayRace.Race == WorldRace.Elf);
        gameViewModel.ShowScreen(screen);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CampaignSelectModTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/alliance");
        sb.CreateDirectory("Data/Mods/renegades");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader allianceGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("alliance"), "Alliance", "0.9", "Emanuel Wall", ImmutableSortedDictionary<Language, string>.Empty, [Language.English, Language.Polish]));
        GameLoader renegadesGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithAudioPlayer(audioPlayer)
            .WithGameLoaders([gameLoader, allianceGameLoader, renegadesGameLoader])
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();
        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight
        };

        AssetScope.SetAssets(window, assets);
        AudioScope.SetAudio(window, audioPlayer);
        RegisterWindow(window);
        cleanupList.Add(gameViewModel);
        window.Show();

        await gameViewModel.ShowCampaignSelectCommand.ExecuteAsync(null);

        await CaptureAsync(window);

        CampaignSelectScreenViewModel screen = Assert.IsOfType<CampaignSelectScreenViewModel>(gameViewModel.RootScreen);

        screen.SelectModCommand.Execute(null);

        await CaptureAsync(window, "prompt");

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = renegadesGameLoader.LoadCampaigns(Language.English);

        gameViewModel.ShowScreen(new CampaignSelectScreenViewModel(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, campaigns, customCampaigns: []));

        await CaptureAsync(window, "selected");
    }

    [AvaloniaTest]
    public async Task ScenarioSelectModTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/alliance/Scens");
        sb.WriteTextFile("Data/Mods/alliance/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S200SC0000","INFO_ID":"S200IF0000","CUR_TURN":0,"MAP_SEED":20955203,"MAP_SIZE":48,"QTY_CITIES":4,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":10,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":1,"PLAYER_3":5,"PLAYER_4":99,"PLAYER_5":99,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"5th Column","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":5,"O":false},{"NO_SCEN":"S203SC0000","INFO_ID":"S203IF0000","CUR_TURN":0,"MAP_SEED":23901052,"MAP_SIZE":48,"QTY_CITIES":7,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":10,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":3,"PLAYER_3":5,"PLAYER_4":99,"PLAYER_5":99,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"Alliance-Mountain War ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":1,"O":false},{"NO_SCEN":"S207SC0000","INFO_ID":"S207IF0000","CUR_TURN":0,"MAP_SEED":5625766,"MAP_SIZE":72,"QTY_CITIES":7,"CREATOR":"Emanuel Protopapas","SOURCE_M":true,"DIFFGAME":0,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":99,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":3,"PLAYER_3":2,"PLAYER_4":1,"PLAYER_5":99,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"City Of The Lost Tribe","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":1,"O":false}]}""");
        sb.CreateDirectory("Data/Mods/renegades/Scens");
        sb.WriteTextFile("Data/Mods/renegades/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S201SC0000","INFO_ID":"S201IF0000","CUR_TURN":0,"MAP_SEED":20655586,"MAP_SIZE":120,"QTY_CITIES":21,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":40,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":3,"PLAYER_4":2,"PLAYER_5":5,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"A Pact With The Devil ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":10,"O":false},{"NO_SCEN":"S204SC0000","INFO_ID":"S204IF0000","CUR_TURN":0,"MAP_SEED":21821908,"MAP_SIZE":72,"QTY_CITIES":8,"CREATOR":"Strategy First","SOURCE_M":true,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":99,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":2,"PLAYER_4":5,"PLAYER_5":99,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"Arrival of the Pilgrims","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":1,"O":false},{"NO_SCEN":"S205SC0000","INFO_ID":"S205IF0000","CUR_TURN":0,"MAP_SEED":5625766,"MAP_SIZE":72,"QTY_CITIES":10,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":0,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":99,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":3,"PLAYER_3":2,"PLAYER_4":1,"PLAYER_5":5,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"Barbarians Rage ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":1,"O":false},{"NO_SCEN":"S209SC0000","INFO_ID":"S209IF0000","CUR_TURN":0,"MAP_SEED":10777431,"MAP_SIZE":72,"QTY_CITIES":9,"CREATOR":"Ethan Petty","SOURCE_M":true,"DIFFGAME":0,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":15,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":2,"PLAYER_3":3,"PLAYER_4":99,"PLAYER_5":99,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"Cornered Beast","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":1,"O":false}]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        ModInfo alliance = new(new ModId("alliance"), "Alliance", "0.9", "Emanuel Wall", ImmutableSortedDictionary<Language, string>.Empty, [Language.English, Language.Polish]);
        ModInfo renegades = new(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]);
        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        (IReadOnlyList<GameCampaign> allianceCampaigns, IGameTextProvider allianceTexts, IGameDefinitionProvider allianceDefinitions, IUnitStatsProvider allianceStats) = new GameLoader(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], alliance).LoadCampaigns(Language.English);
        (IReadOnlyList<GameCampaign> renegadesCampaigns, IGameTextProvider renegadesTexts, IGameDefinitionProvider renegadesDefinitions, IUnitStatsProvider renegadesStats) = new GameLoader(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], renegades).LoadCampaigns(Language.English);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new ScenarioSelectScreenViewModel(
            gameViewModel,
            NullAssetPreloader.Instance,
            [
                new ScenarioSelectSource(Mod: null, texts, definitions, stats, campaigns, CustomScenarios: []),
                new ScenarioSelectSource(alliance, allianceTexts, allianceDefinitions, allianceStats, allianceCampaigns, CustomScenarios: []),
                new ScenarioSelectSource(renegades, renegadesTexts, renegadesDefinitions, renegadesStats, renegadesCampaigns, CustomScenarios: [])
            ]));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task ScenarioSelectRussianTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.Russian);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.UpdateSettings(GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.Russian, null, BattlePosition.Left, true, true, false, true));
        gameViewModel.ShowScreen(new ScenarioSelectScreenViewModel(gameViewModel, NullAssetPreloader.Instance, [new ScenarioSelectSource(Mod: null, texts, definitions, stats, campaigns, CustomScenarios: [])]));

        await CaptureAsync(window);

        gameViewModel.UpdateSettings(GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true));
    }

    [AvaloniaTest]
    public async Task ScenarioSelectTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new ScenarioSelectScreenViewModel(gameViewModel, NullAssetPreloader.Instance, [new ScenarioSelectSource(Mod: null, texts, definitions, stats, campaigns, CustomScenarios: [])]));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task RaceSelectTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        GameScenario scenario = campaigns[0].Scenarios[1];

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ScenarioModViewModel mod = new(Mod: null, texts, definitions, stats);
        gameViewModel.ShowScreen(new RaceSelectScreenViewModel(gameViewModel, NullAssetPreloader.Instance, mod, [mod], scenario));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task ScenarioConfigurationTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        GameCampaign campaign = campaigns[2];

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ScenarioModViewModel mod = new(Mod: null, texts, definitions, stats);
        gameViewModel.ShowScreen(new ScenarioConfigurationScreenViewModel(gameViewModel, mod, [mod], campaign.Scenarios[0], [campaign.PlayRace]));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task ScenarioConfigurationModTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        GameCampaign campaign = campaigns[2];

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ScenarioModViewModel mod = new(Mod: null, texts, definitions, stats);
        ScenarioModViewModel renegades = new(new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]), texts, definitions, stats);
        ScenarioConfigurationScreenViewModel screen = new(gameViewModel, mod, [mod, renegades], campaign.Scenarios[0], [campaign.PlayRace]);

        gameViewModel.ShowScreen(screen);

        await CaptureAsync(window, "original");

        screen.SelectedMod = renegades;

        await CaptureAsync(window, "mod");
    }

    [AvaloniaTest]
    public async Task ScenarioConfigurationLeaderNameTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        GameCampaign campaign = campaigns[2];

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ScenarioModViewModel mod = new(Mod: null, texts, definitions, stats);
        ScenarioConfigurationScreenViewModel screen = new(gameViewModel, mod, [mod], campaign.Scenarios[0], [campaign.PlayRace]);

        gameViewModel.ShowScreen(screen);
        screen.EditLeaderNameCommand.Execute(null);

        TextPromptViewModel prompt = Assert.IsOfType<TextPromptViewModel>(gameViewModel.TopScreen);

        prompt.Text = "Aldric";

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task ScenarioConfigurationImportTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        GameScenario scenario = campaigns[0].Scenarios[2];
        ScenarioRace race = scenario.PlayableRaces[0];
        UnitDefinitionId leaderId = definitions.GetRace(race.Race).Leaders[0];
        ItemDefinitionId itemId = new("G000IG1001");
        ScenarioLeader leader = new(
            new WorldUnit(new WorldUnitId("S107UN0001"), leaderId, Hitpoints: 180, Experience: 120, Level: 12, [], Name: new LiteralUnitName("Uther"), IsTypeLocked: false),
            LeaderEquipment.Empty.With(LeaderEquipmentSlot.Banner, new WorldItem(new WorldItemId("Exported1"), itemId, Charges: null)),
            WorldInventory.Empty,
            PendingLeaderUpgrades: 0,
            BattlesWon: 34);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ScenarioModViewModel mod = new(Mod: null, texts, definitions, stats);
        ScenarioConfigurationScreenViewModel screen = new(gameViewModel, mod, [mod], scenario, [race]);
        screen.ImportLeader(new LeaderEntry(new LeaderId(1), leader));
        gameViewModel.ShowScreen(screen);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task LeaderImportTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        GameScenario scenario = campaigns[0].Scenarios[2];
        ScenarioRace race = scenario.PlayableRaces[0];
        UnitDefinitionId leaderId = definitions.GetRace(race.Race).Leaders[0];
        UnitDefinitionId dwarfLeaderId = definitions.GetRace(WorldRace.Dwarf).Leaders[0];
        ItemDefinitionId itemId = new("G000IG1001");
        ScenarioLeader leader = new(
            new WorldUnit(new WorldUnitId("S107UN0001"), leaderId, Hitpoints: 180, Experience: 120, Level: 12, [], Name: new LiteralUnitName("Uther"), IsTypeLocked: false),
            LeaderEquipment.Empty.With(LeaderEquipmentSlot.Banner, new WorldItem(new WorldItemId("Exported1"), itemId, Charges: null)),
            WorldInventory.Empty,
            PendingLeaderUpgrades: 0,
            BattlesWon: 34);
        ScenarioLeader dwarfLeader = new(
            new WorldUnit(new WorldUnitId("S109UN0001"), dwarfLeaderId, Hitpoints: 120, Experience: 0, Level: 20, [], Name: new LiteralUnitName("Thorin"), IsTypeLocked: false),
            LeaderEquipment.Empty,
            WorldInventory.Empty,
            PendingLeaderUpgrades: 0,
            BattlesWon: 90);
        LeaderStore store = new(sb.GetPath("leaders"));

        await store.SaveAsync(modId: null, leader, new DateTimeOffset(2001, 2, 3, 4, 5, 6, TimeSpan.Zero), null);
        await store.SaveAsync(modId: null, dwarfLeader, new DateTimeOffset(2001, 2, 3, 4, 5, 6, TimeSpan.Zero), null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ScenarioModViewModel mod = new(Mod: null, texts, definitions, stats);
        ScenarioConfigurationScreenViewModel screen = new(gameViewModel, mod, [mod], scenario, [race]);
        gameViewModel.ShowScreen(screen);

        await screen.ImportLeaderCommand.ExecuteAsync(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task LeaderImportEmptyTest()
    {
        using Sandbox sb = Sandbox.Create();

        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        GameScenario scenario = campaigns[0].Scenarios[2];
        ScenarioRace race = scenario.PlayableRaces[0];

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ScenarioModViewModel mod = new(Mod: null, texts, definitions, stats);
        ScenarioConfigurationScreenViewModel screen = new(gameViewModel, mod, [mod], scenario, [race]);
        gameViewModel.ShowScreen(screen);

        await screen.ImportLeaderCommand.ExecuteAsync(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BriefingTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BriefingScreenViewModel(
            "Antagonists",
            "Before long, Hubert de Lalye had assembled a considerable force. Moving north, his army met little resistance, and those cities which refused his ruling were quickly crushed. The heads of all dissenters were displayed on pikes throughout the Empire... warning all of the fate of those who dared oppose Hubert de Lalye's rule.\n\nBy that time, news of Uther's return had spread. Uther was reported to be leading an army of Clansmen down the peaks of Griffin Heights to cleanse the Empire of his father's enemies.\n\nThe emperor Demosthene decided to move his court north, to the fortified city of Fhindar. Inquisitor Phillip d'Agincourt resided there; he would surely ensure the emperor's safety in these grievous times. Demosthene hastily prepared his troops, knowing that the divided forces would shortly meet.",
            new ScenarioTextFormatter(
            [
                new ScenarioName("Hubert de Lalye", ScenarioNameType.Character),
                new ScenarioName("Uther", ScenarioNameType.Character),
                new ScenarioName("Demosthene", ScenarioNameType.Character),
                new ScenarioName("Fhindar", ScenarioNameType.Place),
                new ScenarioName("Empire", ScenarioNameType.Faction)
            ]),
            "Destroy Hubert de Lalye",
            MenuBackgroundViewModel.TryCreateRaceSelection(WorldRace.Human, modId: null),
            video: null,
            new AssetSoundKey.BriefingVoice(new ScenarioId("S095SC0000")) { ModId = null },
            modId: null,
            new NullAudioPlayer(),
            async _ => { }));

        await SkipFramesAsync(5);
        window.MouseDown(new Point(8, 8), MouseButton.Left);
        window.MouseUp(new Point(8, 8), MouseButton.Left);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task LoadingTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        MainMenuScreenViewModel menu = new(gameViewModel, saves: []);
        LoadingScreenViewModel loading = new("Loading data…");

        gameViewModel.ShowScreen(menu);
        await SkipFramesAsync(5);
        gameViewModel.OpenScreen(loading);
        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { menu, loading }));

        Control container = Assert.NotNull(window.ScreenHost.ContainerFromItem(loading));

        Assert.That(container.Opacity, Is.Zero);
        Assert.That(loading.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));

        await WaitUntilAsync(() => container.Opacity >= 1);

        Assert.That(container.Opacity, Is.EqualTo(1.0));
        Assert.That(loading.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Wait));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task GameEndedVictoryTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));
        gameViewModel.OpenScreen(new GameEndedScreenViewModel(
            isVictory: true,
            "Antagonists",
            "The defeat of Hubert de Lalye raised morale in the beleaguered realm. No one thought Uther capable of overcoming such a treacherous enemy.\n\nThe Emperor Demosthene's illness miraculously healed, his bitter heart comforted by the return of his long lost son, Uther. He knew he finally had the means to restore peace to his land...",
            new ScenarioTextFormatter(
            [
                new ScenarioName("Hubert de Lalye", ScenarioNameType.Character),
                new ScenarioName("Uther", ScenarioNameType.Character),
                new ScenarioName("Demosthene", ScenarioNameType.Character),
                new ScenarioName("Fhindar", ScenarioNameType.Place),
                new ScenarioName("Empire", ScenarioNameType.Faction)
            ]),
            MenuBackgroundViewModel.TryCreateRaceSelection(WorldRace.Human, modId: null),
            ScreenMusic.None,
            voice: null,
            gameViewModel,
            canContinueCampaign: false));

        await SkipFramesAsync(5);
        window.MouseDown(new Point(8, 8), MouseButton.Left);
        window.MouseUp(new Point(8, 8), MouseButton.Left);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task GameEndedDefeatTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));
        gameViewModel.OpenScreen(new GameEndedScreenViewModel(
            isVictory: false,
            "Antagonists",
            "You have been defeated, the objective was completed by the enemy.",
            new ScenarioTextFormatter([]),
            MenuBackgroundViewModel.TryCreateRaceSelection(WorldRace.Human, modId: null),
            ScreenMusic.None,
            voice: null,
            gameViewModel,
            canContinueCampaign: false));

        await SkipFramesAsync(5);
        window.MouseDown(new Point(8, 8), MouseButton.Left);
        window.MouseUp(new Point(8, 8), MouseButton.Left);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task GameEndedContinueCampaignTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration("S107SC0000", Configuration: null, CustomScenarioId: null, ModId: null));

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        await briefing.ContinueCommand.ExecuteAsync(null);
        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(new GameEndedScreenViewModel(
            isVictory: true,
            "Antagonists",
            "The defeat of Hubert de Lalye raised morale in the beleaguered realm. No one thought Uther capable of overcoming such a treacherous enemy.",
            new ScenarioTextFormatter(
            [
                new ScenarioName("Hubert de Lalye", ScenarioNameType.Character),
                new ScenarioName("Uther", ScenarioNameType.Character)
            ]),
            MenuBackgroundViewModel.TryCreateRaceSelection(WorldRace.Human, modId: null),
            ScreenMusic.None,
            voice: null,
            gameViewModel,
            canContinueCampaign: true));

        await SkipFramesAsync(5);
        window.MouseDown(new Point(8, 8), MouseButton.Left);
        window.MouseUp(new Point(8, 8), MouseButton.Left);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task FatalErrorWindowTest()
    {
        FatalErrorWindow window = new("Failed to start the game", "Access to the path '/home/player/.local/share/Gallean/Saves' is denied.", "/home/player/.local/share/Gallean/Logs/client-20260101-120000-000Z.log");
        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task FatalErrorModalTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));
        gameViewModel.OpenScreen(new ErrorScreenViewModel(
            "An unexpected error occurred.\nAttempted to divide by zero.",
            "Exit",
            () => { },
            "/home/player/.local/share/Gallean/Logs/client-20260101-120000-000Z.log"));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task AssetPackNotFoundWindowTest()
    {
        AssetPackErrorWindow window = new();
        window.DataContext = new AssetPackErrorViewModel(new InstalledAssetPackNotFoundException(), "/home/player/Gallean", new ClassicDesktopStyleApplicationLifetime());
        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task AssetPackIncompatibleWindowTest()
    {
        AssetPackUnsupportedFormatException innerException = new("Unsupported asset pack format '22'.");
        AssetPackErrorWindow window = new();
        window.DataContext = new AssetPackErrorViewModel(new InstalledAssetPackIncompatibleException("/home/player/Gallean/assets.galleanpack", innerException), "/home/player/Gallean", new ClassicDesktopStyleApplicationLifetime());
        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task AssetPackNotEnhancedWindowTest()
    {
        AssetPackErrorWindow window = new()
        {
            DataContext = new AssetPackErrorViewModel(
                new InstalledAssetPackNotEnhancedException(),
                "/home/player/Gallean",
                new ClassicDesktopStyleApplicationLifetime())
        };
        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldMapGridTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.UpdateSettings(gameViewModel.Settings with { MapGrid = true });

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldHotkeyHintsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.SelectNextStackCommand.Execute(null);
        window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);

        await WaitForWorldAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldMoveReachTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        await WaitForWorldAsync(window);

        await world.HandleMapClickAsync(new WorldPosition(10, 14), null, 1);
        world.UpdateHover(new WorldPosition(8, 4), null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldEnemyTurnTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        WorldScreenView view = await WaitForWorldAsync(window);
        Border portrait = view.GetVisualDescendants().OfType<Border>().First(border => border.Classes.Contains("current-player-portrait"));
        await WaitUntilAsync(() => portrait.Opacity >= 1);

        Assert.That(world.IsViewPlayerTurn, Is.False);
        Assert.That(portrait.Opacity, Is.EqualTo(1.0));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldHudHoverTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        WorldScreenView view = await WaitForWorldAsync(window);

        Button nextStack = view.GetVisualDescendants().OfType<Button>().First(button => button.Command == world.SelectNextStackCommand);
        window.MouseMove(Assert.NotNull(nextStack.TranslatePoint(new Point(25, 12), window)));

        Assert.That(nextStack.IsPointerOver, Is.True);

        await CaptureAsync(window, "plate");

        Button spellbook = view.GetVisualDescendants().OfType<Button>().First(button => button.Command == world.OpenSpellbookCommand);
        window.MouseMove(Assert.NotNull(spellbook.TranslatePoint(new Point(30, 30), window)));

        Assert.That(spellbook.IsPointerOver, Is.True);
        Assert.That(ToolTip.GetIsOpen(spellbook), Is.True);

        await CaptureAsync(window, "socket");

        Button endTurn = view.GetVisualDescendants().OfType<Button>().First(button => button.Name == "EndTurnButton");
        window.MouseMove(Assert.NotNull(endTurn.TranslatePoint(new Point(60, 60), window)));

        Assert.That(endTurn.IsPointerOver, Is.True);

        await CaptureAsync(window, "end-turn");
    }

    [AvaloniaTest]
    public async Task WorldGameMenuTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<GameMenuViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldTutorialTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameSession session, IGameTextProvider texts) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadScenario(scenarioModId: null, GameLoader.TutorialScenarioId, customScenario: null, null, Language.English);
        GameModel gameModel = new(session, texts, NullLog.Instance, SynchronousTaskScheduler.Instance);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldScenarioDialogTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        UnitDefinitionId human = gameModel.Definitions.GetRace(WorldRace.Human).Units[0];
        UnitDefinitionId undead = gameModel.Definitions.GetRace(WorldRace.Undead).Units[0];

        ScenarioEventPopupViewModel popup = new(
        [
            MakeScenarioPopupMessage(gameModel, "The dead stir in the barrows to the north, my lord. Our scouts do not return.", human, isPortraitLeft: true),
            MakeScenarioPopupMessage(gameModel, "Your scouts serve a new master now. The living will kneel before the risen.", undead, isPortraitLeft: false),
            MakeScenarioPopupMessage(gameModel, "Then we will give them a proper burial. Rally the garrison!", human, isPortraitLeft: true)
        ],
        modId: null,
        voiceOver: true);

        gameViewModel.OpenScreen(popup);
        popup.CloseCommand.Execute(null);
        popup.CloseCommand.Execute(null);

        await SkipFramesAsync(5);
        window.KeyPress(Key.Pause, RawInputModifiers.None, PhysicalKey.Pause, null);
        window.KeyRelease(Key.Pause, RawInputModifiers.None, PhysicalKey.Pause, null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldScenarioLordDialogTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        UnitDefinitionId undead = gameModel.Definitions.GetRace(WorldRace.Undead).Units[0];
        AssetSpriteKey.LordFace lordFace = new(WorldRace.Elf, 0, IsLarge: true) { ModId = null };

        ScenarioEventPopupViewModel popup = new(
        [
            new ScenarioEventPopupMessage(
                [
                    new ScenarioTextSpan("Hearth's Grove", ScenarioTextSpanType.Place),
                    new ScenarioTextSpan(" is silent tonight. Too silent for the season.", ScenarioTextSpanType.Text)
                ],
                Emote: null,
                "Lord",
                lordFace,
                IsPortraitLeft: true,
                Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("Hearth's Grove")) { ModId = null }),
            MakeScenarioPopupMessage(gameModel, "The trees have already chosen their new master, elf.", undead, isPortraitLeft: false),
            new ScenarioEventPopupMessage(
                [
                    new ScenarioTextSpan("Then the trees will burn with you, as ", ScenarioTextSpanType.Text),
                    new ScenarioTextSpan("Lachla'an", ScenarioTextSpanType.Character),
                    new ScenarioTextSpan(" foretold.", ScenarioTextSpanType.Text)
                ],
                Emote: null,
                "Lord",
                lordFace,
                IsPortraitLeft: true,
                Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("Then the trees will burn with you, as ")) { ModId = null })
        ],
        modId: null,
        voiceOver: true);

        gameViewModel.OpenScreen(popup);
        popup.CloseCommand.Execute(null);
        popup.CloseCommand.Execute(null);

        await SkipFramesAsync(5);
        window.KeyPress(Key.Pause, RawInputModifiers.None, PhysicalKey.Pause, null);
        window.KeyRelease(Key.Pause, RawInputModifiers.None, PhysicalKey.Pause, null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldScenarioNarrationTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        ScenarioEventPopupViewModel popup = new(
        [
            new ScenarioEventPopupMessage([new ScenarioTextSpan("THE SIEGE OF TEMPERANCE", ScenarioTextSpanType.Text)], Emote: null, "", null, true, new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("THE SIEGE OF TEMPERANCE")) { ModId = null })
        ],
        modId: null,
        voiceOver: true);

        gameViewModel.OpenScreen(popup);

        await SkipFramesAsync(5);
        window.KeyPress(Key.Pause, RawInputModifiers.None, PhysicalKey.Pause, null);
        window.KeyRelease(Key.Pause, RawInputModifiers.None, PhysicalKey.Pause, null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldObjectiveChangeTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        ObjectiveChangeScreenViewModel objectiveChange = new(
            "Take control of all Trading ports and defend them from the Empire.\n\nDefeat the Empire's fleet tender.\n\nDo not let the Empire gain control of all ports.",
            modId: null);

        gameViewModel.OpenScreen(objectiveChange);

        await SkipFramesAsync(5);
        window.KeyPress(Key.Pause, RawInputModifiers.None, PhysicalKey.Pause, null);
        window.KeyRelease(Key.Pause, RawInputModifiers.None, PhysicalKey.Pause, null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldRuinLootTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(LootScreenViewModel.CreateForRuin(
            gameModel,
            new WorldResourceSet(250, 0, 0, 0, 0, 0),
            new WorldItem(new WorldItemId("Item0001"), new ItemDefinitionId("G000IG0001"), Charges: null)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldBagLootTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(LootScreenViewModel.CreateForItems(
            gameModel,
            new WorldInventory(
            [
                new WorldItem(new WorldItemId("HealingPotion"), new ItemDefinitionId("G000IG0001"), Charges: null),
                new WorldItem(new WorldItemId("ManaPotion"), new ItemDefinitionId("G000IG0002"), Charges: null),
                new WorldItem(new WorldItemId("SecondHealingPotion"), new ItemDefinitionId("G000IG0001"), Charges: null)
            ])));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldItemsLootTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(LootScreenViewModel.CreateForItems(
            gameModel,
            new WorldInventory(
            [
                new WorldItem(new WorldItemId("Item0001"), new ItemDefinitionId("G000IG0001"), Charges: null),
                new WorldItem(new WorldItemId("Item0002"), new ItemDefinitionId("G000IG0002"), Charges: null),
                new WorldItem(new WorldItemId("Item0003"), new ItemDefinitionId("G000IG0005"), Charges: null),
                new WorldItem(new WorldItemId("Item0004"), new ItemDefinitionId("G000IG0006"), Charges: null),
                new WorldItem(new WorldItemId("Item0005"), new ItemDefinitionId("G000IG0015"), Charges: null),
                new WorldItem(new WorldItemId("Item0006"), new ItemDefinitionId("G000IG0016"), Charges: null),
                new WorldItem(new WorldItemId("Item0007"), new ItemDefinitionId("G000IG0018"), Charges: null),
                new WorldItem(new WorldItemId("Item0008"), new ItemDefinitionId("G000IG0024"), Charges: null),
                new WorldItem(new WorldItemId("Item0009"), new ItemDefinitionId("G000IG1001"), Charges: null),
                new WorldItem(new WorldItemId("Item0010"), new ItemDefinitionId("G000IG1002"), Charges: null),
                new WorldItem(new WorldItemId("Item0011"), new ItemDefinitionId("G000IG2001"), Charges: null),
                new WorldItem(new WorldItemId("Item0012"), new ItemDefinitionId("G000IG3001"), Charges: null)
            ])));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldSpellLootTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(LootScreenViewModel.CreateForSpells(
            gameModel,
            [new WorldSpellDefinitionId("G000SS0008"), new WorldSpellDefinitionId("G000SS0036")]));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldCapturedResourcesLootTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(LootScreenViewModel.CreateForCapturedResources(new WorldResourceSet(1250, 0, 0, 0, 180, 0)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldThiefActionResultTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        WorldThiefActionDefinition definition = gameModel.Definitions.GetThiefAction(WorldThiefActionType.StealGold);
        GlobalText actionName = gameModel.Texts.GetGlobalText(definition.NameTextId);

        gameViewModel.OpenScreen(ThiefActionResultScreenViewModel.CreateMineResult(WorldThiefActionType.StealGold, actionName.Text, isSuccess: true, modId: null));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldThiefActionCapturedTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        WorldThiefActionDefinition definition = gameModel.Definitions.GetThiefAction(WorldThiefActionType.StealGold);
        GlobalText actionName = gameModel.Texts.GetGlobalText(definition.NameTextId);

        gameViewModel.OpenScreen(ThiefActionResultScreenViewModel.CreateMineResult(WorldThiefActionType.StealGold, actionName.Text, isSuccess: false, modId: null));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldThiefActionTheirResultTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        GameSnapshot snapshot = gameModel.Snapshot;
        WorldPlayer thiefOwner = snapshot.WorldState.Players.Values.First(player => player.Id != snapshot.ViewPlayerId && player.Race != WorldRace.Neutral);
        WorldStack target = snapshot.WorldState.Stacks.Values.First(stack => stack.OwnerId == snapshot.ViewPlayerId);
        WorldThiefActionDefinition definition = gameModel.Definitions.GetThiefAction(WorldThiefActionType.StealItem);
        GlobalText actionName = gameModel.Texts.GetGlobalText(definition.NameTextId);

        gameViewModel.OpenScreen(ThiefActionResultScreenViewModel.CreateTheirResult(
            WorldThiefActionType.StealItem,
            actionName.Text,
            new WorldUnitGroup.Stack(target.Id),
            isSuccess: true,
            WorldPlayerFormatter.FormatLordName(gameModel.Texts, thiefOwner),
            modId: null));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldThiefActionTheirCapturedTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        GameSnapshot snapshot = gameModel.Snapshot;
        WorldPlayer thiefOwner = snapshot.WorldState.Players.Values.First(player => player.Id != snapshot.ViewPlayerId && player.Race != WorldRace.Neutral);
        WorldStack target = snapshot.WorldState.Stacks.Values.First(stack => stack.OwnerId == snapshot.ViewPlayerId);
        WorldThiefActionDefinition definition = gameModel.Definitions.GetThiefAction(WorldThiefActionType.StealItem);
        GlobalText actionName = gameModel.Texts.GetGlobalText(definition.NameTextId);

        gameViewModel.OpenScreen(ThiefActionResultScreenViewModel.CreateTheirResult(
            WorldThiefActionType.StealItem,
            actionName.Text,
            new WorldUnitGroup.Stack(target.Id),
            isSuccess: false,
            WorldPlayerFormatter.FormatLordName(gameModel.Texts, thiefOwner),
            modId: null));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldHotseatTurnTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        ImmutableSortedDictionary<WorldPlayerId, WorldPlayer> players = state.Players;

        foreach (WorldPlayer player in state.Players.Values)
        {
            if (player.Race != WorldRace.Neutral)
            {
                players = players.SetItem(player.Id, player with { IsAi = false });
            }
        }

        GameModel gameModel = LoadScenario(state with { Players = players });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldZoomedOutTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        WorldScreenView view = await WaitForWorldAsync(window);
        view.Camera.SetZoom(0.75);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldFogDisabledTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.DevTools.IsFogEnabled = false;
        gameViewModel.ShowScreen(viewModel);

        await WaitForWorldAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldDevToolsWarningTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForWorldAsync(window);

        gameViewModel.DevTools.ToggleCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ConfirmPromptViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldAttackPromptTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition undead = scenarioModel.Definitions.GetRace(WorldRace.Undead);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition enemyDefinition = scenarioModel.Definitions.GetUnit(undead.Leaders[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit enemyLeader = new(new WorldUnitId("enemyLeader"), enemyDefinition.Id, enemyDefinition.MaxHitpoints, 0, enemyDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(1, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldStack enemyStack = TestHelpers.SimpleStack(
            new WorldStackId("enemy"),
            enemy.Id,
            new WorldPosition(4, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(enemyLeader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithRace(humans)
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithRace(undead)
            .WithPlayer(enemy)
            .WithDefinition(leaderDefinition)
            .WithDefinition(enemyDefinition)
            .WithStack(stack)
            .WithStack(enemyStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        await WaitForWorldAsync(window);

        await world.HandleMapClickAsync(stack.Position, null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 3), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 3), null, 1);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<AttackPromptViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldUnknownAttackPromptTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition undead = scenarioModel.Definitions.GetRace(WorldRace.Undead);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition enemyDefinition = scenarioModel.Definitions.GetUnit(undead.Leaders[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit enemyLeader = new(new WorldUnitId("enemyLeader"), enemyDefinition.Id, enemyDefinition.MaxHitpoints, 0, enemyDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(1, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldStack enemyStack = TestHelpers.SimpleStack(
                new WorldStackId("enemy"),
                enemy.Id,
                new WorldPosition(4, 3),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(enemyLeader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Concealed = true
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithRace(humans)
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithRace(undead)
            .WithPlayer(enemy)
            .WithDefinition(leaderDefinition)
            .WithDefinition(enemyDefinition)
            .WithStack(stack)
            .WithStack(enemyStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        await WaitForWorldAsync(window);

        await world.HandleMapClickAsync(stack.Position, null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 3), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 3), null, 1);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<AttackPromptViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldDevToolsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForWorldAsync(window);

        gameViewModel.DevTools.ToggleCommand.Execute(null);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await prompt.ConfirmCommand.ExecuteAsync(null);

        gameViewModel.DevTools.IsHitboxOverlayEnabled = true;
        gameViewModel.DevTools.IsFogEnabled = false;

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldObjectiveMarkerTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.DevTools.IsFogEnabled = false;
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(45, 26));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldBlendBordersTest()
    {
        using Sandbox sb = Sandbox.Create();

        WorldMap map = TestHelpers.BuildMap([
            "................",
            "................",
            "..HHHH....~~~...",
            "..HHHH....~~~...",
            "..HHHH....~~~...",
            "..HHHH..........",
            "................",
            "......H.........",
            "................",
            "..UUU......H....",
            "..UUU.....H.....",
            "..UUU...........",
            "................",
            "................"
        ]);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        cleanupList.Add(gameModel);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.DevTools.IsFogEnabled = false;
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(8, 7));
        view.Camera.SetZoom(1.25);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldMixedCoastBordersTest()
    {
        using Sandbox sb = Sandbox.Create();

        WorldMap map = TestHelpers.BuildMap([
            "................",
            "................",
            ".......~~~~.....",
            "......~~RRR~~...",
            ".....~~RRRRR~~..",
            "......~~RRR~~...",
            ".......~~~~.....",
            "................",
            "................",
            "......~~~~~~....",
            "................",
            "................",
            "................",
            "................"
        ]);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        cleanupList.Add(gameModel);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.DevTools.IsFogEnabled = false;
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(8, 5));
        view.Camera.SetZoom(1.25);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldCityShieldsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.DevTools.IsFogEnabled = false;
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);
        view.Camera.SetZoom(1.25);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(new WorldPosition(10, 14)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldRoadsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.DevTools.IsFogEnabled = false;
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(new WorldPosition(12, 11)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldCoastTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.DevTools.IsFogEnabled = false;
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(new WorldPosition(6, 0)));
        view.Camera.SetZoom(1.25);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldSelectedPathTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForWorldAsync(window);

        await viewModel.HandleMapClickAsync(new WorldPosition(10, 14), null, 1);
        viewModel.UpdateHover(new WorldPosition(13, 18), null);
        await viewModel.HandleMapClickAsync(new WorldPosition(13, 18), null, 1);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldStackActionsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlan plan = WorldPlan.For(state);
        WorldStack hero = Assert.NotNull(plan.GetStackAt(new WorldPosition(10, 14)));
        (WorldUnit heroLeader, _, _) = hero.GetLeader(scenario.Definitions);
        WorldUnit rodLeader = heroLeader with { DefinitionId = new UnitDefinitionId("G000UU0022") };
        WorldStack planter = hero with
        {
            Units = hero.Units.Replace(heroLeader, rodLeader),
            PendingLeaderUpgrades = 1
        };
        WorldStack escort = hero with { Id = new WorldStackId("Escort"), Position = new WorldPosition(11, 14) };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(hero.Id, planter).Add(escort.Id, escort) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForWorldAsync(window);

        await viewModel.HandleMapClickAsync(new WorldPosition(10, 14), null, 1);

        await CaptureAsync(window);

        ItemsControl actions = window.GetVisualDescendants().OfType<ItemsControl>().First(control => control.Classes.Contains("world-stack-card-stack-actions") && control.IsEffectivelyVisible);
        Button socket = actions.GetVisualDescendants().OfType<Button>().Skip(2).First();
        window.MouseMove(Assert.NotNull(socket.TranslatePoint(new Point(21, 21), window)));

        await CaptureAsync(window, "hover");
    }

    [AvaloniaTest]
    public async Task WorldPlantRodTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlan plan = WorldPlan.For(state);
        WorldStack hero = Assert.NotNull(plan.GetStackAt(new WorldPosition(10, 14)));
        (WorldUnit heroLeader, _, _) = hero.GetLeader(scenario.Definitions);
        WorldUnit rodLeader = heroLeader with { DefinitionId = new UnitDefinitionId("G000UU0022") };
        WorldStack planter = hero with { Position = new WorldPosition(13, 18), Units = hero.Units.Replace(heroLeader, rodLeader) };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(hero.Id, planter) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        await viewModel.HandleMapClickAsync(new WorldPosition(13, 18), null, 1);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(new WorldPosition(13, 18)));

        await viewModel.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.CreateRod(planter.Id));

        Assert.That(viewModel.ActionPromptText, Is.EqualTo("Select a tile to plant a rod on."));
        Assert.That(viewModel.ActionPromptCost, Is.EqualTo(new ResourceSetViewModel(new WorldResourceSet(150, 0, 0, 0, 0, 0), ResourceSetProjection.All)));

        await CaptureAsync(window, "prompt");
    }

    [AvaloniaTest]
    public async Task WorldStackCardClickTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(new WorldPosition(4, 6)));

        Button card = window.GetVisualDescendants().OfType<Button>().First(button => button.Classes.Contains("world-stack-card"));
        WorldStackItemViewModel item = Assert.IsOfType<WorldStackItemViewModel>(card.DataContext);
        Point center = Assert.NotNull(card.TranslatePoint(new Point(65, 40), window));

        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(viewModel));
        Assert.That(item.IsSelected, Is.True);
        Assert.That(view.Camera.Target, Is.EqualTo(WorldTransform.ToWorldPoint(item.Position)));

        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(viewModel));
        Assert.That(item.IsSelected, Is.True);
    }

    [AvaloniaTest]
    public async Task WorldStackCardButtonsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        await viewModel.HandleMapClickAsync(new WorldPosition(10, 14), null, 1);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(new WorldPosition(4, 6)));

        await SkipFramesAsync(1);

        Button card = window.GetVisualDescendants().OfType<Button>().First(button => button.Classes.Contains("selected"));
        Panel item = Assert.IsOfType<Panel>(card.Parent);
        Button inspect = item.GetVisualDescendants().OfType<Button>().First(button => button.Name == "InspectButton");
        window.MouseMove(Assert.NotNull(inspect.TranslatePoint(new Point(19, 19), window)));

        HotkeyHint inspectHint = Assert.IsOfType<HotkeyHint>(inspect.Parent);
        Panel inspectSlot = Assert.IsOfType<Panel>(inspectHint.Parent);
        Control inspectCaption = Assert.NotNull(AdornerLayer.GetAdorner(inspectSlot));
        OutlinedTextBlock caption = inspectCaption.GetVisualDescendants().OfType<OutlinedTextBlock>().First();

        Assert.That(inspect.IsPointerOver, Is.True);
        Assert.That(caption.IsEffectivelyVisible, Is.True);
        Assert.That(caption.Text, Is.EqualTo("Inspect"));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldStackBarMultipleTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlan plan = WorldPlan.For(state);
        WorldStack hero = Assert.NotNull(plan.GetStackAt(new WorldPosition(10, 14)));
        ImmutableSortedDictionary<WorldStackId, WorldStack> stacks = state.Stacks;

        for (int index = 0; index < 5; index++)
        {
            WorldStack escort = hero with { Id = new WorldStackId($"Escort{index}"), Position = new WorldPosition(11 + index, 14) };
            stacks = stacks.Add(escort.Id, escort);
        }

        GameModel gameModel = LoadScenario(state with { Stacks = stacks });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        await viewModel.HandleMapClickAsync(new WorldPosition(10, 14), null, 1);
        view.Camera.LookAt(WorldTransform.ToWorldPoint(new WorldPosition(4, 6)));

        await SkipFramesAsync(1);

        Button card = window.GetVisualDescendants().OfType<Button>().First(button => button.Classes.Contains("selected"));
        Panel item = Assert.IsOfType<Panel>(card.Parent);
        Button done = item.GetVisualDescendants().OfType<Button>().First(button => button.Name == "FinishButton");
        window.MouseMove(Assert.NotNull(done.TranslatePoint(new Point(19, 19), window)));

        HotkeyHint doneHint = Assert.IsOfType<HotkeyHint>(done.Parent);
        Panel doneSlot = Assert.IsOfType<Panel>(doneHint.Parent);
        Control doneCaption = Assert.NotNull(AdornerLayer.GetAdorner(doneSlot));
        OutlinedTextBlock caption = doneCaption.GetVisualDescendants().OfType<OutlinedTextBlock>().First();

        Assert.That(done.IsPointerOver, Is.True);
        Assert.That(caption.IsEffectivelyVisible, Is.True);
        Assert.That(caption.Text, Is.EqualTo("Done"));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldStackInfoTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldPlan plan = WorldPlan.For(gameModel.World.State);
        WorldStack stack = Assert.NotNull(plan.GetStackAt(new WorldPosition(10, 14)));
        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(stack.Id, new WorldPosition(11, 14), AvoidBattles: false));

        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        ClickMouseButton(window, view, new WorldPosition(11, 14), MouseButton.Right);
        Assert.IsOfType<WorldStackInfoViewModel>(viewModel.PositionInfo);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldStackInfoUnitHoverTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldPlan plan = WorldPlan.For(gameModel.World.State);
        WorldStack stack = Assert.NotNull(plan.GetStackAt(new WorldPosition(10, 14)));
        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(stack.Id, new WorldPosition(11, 14), AvoidBattles: false));

        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        ClickMouseButton(window, view, new WorldPosition(11, 14), MouseButton.Right);
        Assert.IsOfType<WorldStackInfoViewModel>(viewModel.PositionInfo);

        await SkipFramesAsync(2);

        UnitPortrait portrait = view.PositionInfoContent.GetVisualDescendants().OfType<UnitPortrait>().First(unit => unit.DataContext is WorldUnitGroupInfoUnitViewModel);
        Rect portraitRect = new(portrait.Bounds.Size);
        window.MouseMove(Assert.NotNull(portrait.TranslatePoint(portraitRect.Center, window)));

        Assert.IsOfType<UnitDetailsViewModel>(viewModel.PositionInfoDetails);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldTileInfoTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        ClickMouseButton(window, view, new WorldPosition(2, 9), MouseButton.Right);
        Assert.IsOfType<WorldTileInfoViewModel>(viewModel.PositionInfo);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldSiteInfoTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldMerchantSite merchant = state.Sites.Values.OfType<WorldMerchantSite>().First();
        WorldMerchantSite movedMerchant = merchant with { Footprint = merchant.Footprint with { TopLeft = new WorldPosition(13, 11) } };

        GameModel gameModel = LoadScenario(state with { Sites = state.Sites.SetItem(merchant.Id, movedMerchant) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        ClickMouseButton(window, view, new WorldPosition(14, 12), MouseButton.Right);
        Assert.IsOfType<WorldTileInfoViewModel>(viewModel.PositionInfo);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldSpiedRuinInfoTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlan plan = WorldPlan.For(state);
        WorldStack hero = Assert.NotNull(plan.GetStackAt(new WorldPosition(10, 14)));
        WorldPlayer player = state.Players[hero.OwnerId];
        WorldRuin ruin = state.Fortifications.Values.OfType<WorldRuin>().First(candidate => candidate.Item is not null && !candidate.Garrison.IsEmpty);
        WorldRuin movedRuin = ruin with { Footprint = ruin.Footprint with { TopLeft = new WorldPosition(13, 11) } };

        GameModel gameModel = LoadScenario(state with
        {
            Fortifications = state.Fortifications.SetItem(ruin.Id, movedRuin),
            Players = state.Players.SetItem(player.Id, player with { SpiedRuins = player.SpiedRuins.Add(ruin.Id) })
        });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        ClickMouseButton(window, view, new WorldPosition(14, 12), MouseButton.Right);
        Assert.IsOfType<WorldTileInfoViewModel>(viewModel.PositionInfo);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldTombInfoTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlan plan = WorldPlan.For(state);
        WorldStack hero = Assert.NotNull(plan.GetStackAt(new WorldPosition(10, 14)));
        (WorldUnit heroLeader, _, _) = hero.GetLeader(scenario.Definitions);
        WorldStack neutralStack = state.Stacks.Values.First(stack => state.Players[stack.OwnerId].Race == WorldRace.Neutral);
        (WorldUnit neutralLeader, _, _) = neutralStack.GetLeader(scenario.Definitions);

        WorldTomb heroTomb = new(new WorldTombId("Tomb0001"), new WorldPosition(12, 14), hero.OwnerId, heroLeader.DefinitionId, new LiteralUnitName("Aldric"), neutralStack.OwnerId, neutralLeader.DefinitionId, neutralLeader.Name, Turn: 1);
        WorldTomb neutralTomb = new(new WorldTombId("Tomb0002"), new WorldPosition(12, 14), neutralStack.OwnerId, neutralLeader.DefinitionId, LeaderName: null, hero.OwnerId, heroLeader.DefinitionId, heroLeader.Name, Turn: 1);

        GameModel gameModel = LoadScenario(state with { Tombs = state.Tombs.Add(heroTomb.Id, heroTomb).Add(neutralTomb.Id, neutralTomb) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        ClickMouseButton(window, view, new WorldPosition(12, 14), MouseButton.Right);
        WorldTileInfoViewModel info = Assert.IsOfType<WorldTileInfoViewModel>(viewModel.PositionInfo);
        Assert.That(info.Title, Is.EqualTo("Here lies:"));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldCityInfoTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        WorldScreenViewModel viewModel = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        WorldScreenView view = await WaitForWorldAsync(window);

        ClickMouseButton(window, view, new WorldPosition(8, 12), MouseButton.Right);
        Assert.IsOfType<WorldFortificationInfoViewModel>(viewModel.PositionInfo);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CityTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenCapitalCommand.Execute(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CityDismissTargetTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, new WorldFortificationId("S107FT0000"));
        gameViewModel.OpenScreen(management);

        CityTabViewModel tab = Assert.IsOfType<CityTabViewModel>(management.Tab);
        tab.DismissCommand.Execute(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CityHiddenUiTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenCapitalCommand.Execute(null);

        ManagementScreenViewModel management = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        CityTabViewModel tab = Assert.IsOfType<CityTabViewModel>(management.Tab);
        tab.ToggleUiCommand.Execute(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CityFullHdTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1920, 1080);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, new WorldFortificationId("S107FT0000")));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CityDeadUnitTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);
        UnitDefinition archerDefinition = scenarioModel.Definitions.GetUnit(humans.Units[1]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit deadSoldier = new(new WorldUnitId("deadSoldier"), soldierDefinition.Id, 0, 0, soldierDefinition.Level, [], null, false);
        WorldUnit deadArcher = new(new WorldUnitId("deadArcher"), archerDefinition.Id, 0, 0, archerDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
                new WorldCityDefinitionId(WorldRace.Human, 3),
                WorldResourceSet.Empty) with
            {
                VisionRadius = 5
            };

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDefinition,
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(deadArcher, GridPosition.FrontBottom, false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("visitors"),
            player.Id,
            city.Entrance,
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (deadSoldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(archerDefinition)
            .WithDefinition(cityDefinition)
            .WithCity(city)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, city.Id);
        gameViewModel.OpenScreen(management);

        await CaptureAsync(window);

        CityTabViewModel tab = Assert.IsOfType<CityTabViewModel>(management.Tab);
        UnitGridSlotViewModel source = tab.StackGrid.Slots.First(slot => slot.Position == GridPosition.FrontCenter);
        tab.DragDrop.BeginDrag(source.Reference);

        await CaptureAsync(window, "drag");
    }

    [AvaloniaTest]
    public async Task CityDragItemTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        ItemDefinition potionDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0005"));

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
                new WorldCityDefinitionId(WorldRace.Human, 3),
                WorldResourceSet.Empty) with
            {
                VisionRadius = 5
            };

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDefinition,
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder().Build());

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("visitors"),
                player.Id,
                city.Entrance,
                TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([new WorldItem(new WorldItemId("Potion"), potionDefinition.Id, Charges: null)])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potionDefinition)
            .WithDefinition(cityDefinition)
            .WithCity(city)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, city.Id);
        gameViewModel.OpenScreen(management);

        CityTabViewModel tab = Assert.IsOfType<CityTabViewModel>(management.Tab);
        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CityEquipmentTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldFortification capital = state.Fortifications[new WorldFortificationId("S107FT0000")];
        WorldStack hero = state.Stacks[new WorldStackId("S107KC0000")] with
        {
            Position = capital.Entrance,
            Inventory = new WorldInventory([new WorldItem(new WorldItemId("CarriedPotion"), new ItemDefinitionId("G000IG0005"), Charges: null)]),
            Equipment = LeaderEquipment.Empty
                .With(LeaderEquipmentSlot.Banner, new WorldItem(new WorldItemId("Banner"), new ItemDefinitionId("G000IG1001"), Charges: null))
                .With(LeaderEquipmentSlot.Battle1, new WorldItem(new WorldItemId("Potion"), new ItemDefinitionId("G000IG0001"), Charges: null))
                .With(LeaderEquipmentSlot.Artifact1, new WorldItem(new WorldItemId("Artifact"), new ItemDefinitionId("G000IG2001"), Charges: null))
        };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(hero.Id, hero) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        ManagementScreenViewModel screen = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.OpenScreen(screen);

        await CaptureAsync(window, "party");

        CityTabViewModel tab = Assert.IsOfType<CityTabViewModel>(screen.Tab);
        window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        Assert.That(tab.IsEquipmentVisible, Is.True);

        await CaptureAsync(window);

        tab.DragDrop.BeginDrag(tab.Equipment.Slots.First(slot => slot.Slot == LeaderEquipmentSlot.Battle1).Reference);

        await CaptureAsync(window, "drag");
    }

    [AvaloniaTest]
    public async Task CityUpgradeTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0)
        };

        WorldCityDefinition level1 = scenarioModel.Definitions.GetCity(new WorldCityDefinitionId(WorldRace.Human, 1));
        WorldCityDefinition level2 = scenarioModel.Definitions.GetCity(new WorldCityDefinitionId(WorldRace.Human, 2));
        UnitModifierDefinitionId protectionId = Assert.NotNull(level1.ProtectionModifierId);
        UnitModifierDefinition protection = scenarioModel.Definitions.GetUnitModifier(protectionId);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [UnitModifier.FromFortification(protection.Id)], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 0, soldierDefinition.Level, [UnitModifier.FromFortification(protection.Id)], null, false);
        WorldUnit garrisonSoldier = new(new WorldUnitId("garrisonSoldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 0, soldierDefinition.Level, [UnitModifier.FromFortification(protection.Id)], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .AddUnitModifier(protection)
            .Build();

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            level1,
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(garrisonSoldier, GridPosition.FrontBottom, false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("visitors"),
            player.Id,
            city.Entrance,
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(level1)
            .WithDefinition(level2)
            .WithDefinition(protection)
            .WithCity(city)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, city.Id);
        gameViewModel.OpenScreen(management);

        await CaptureAsync(window);

        CityTabViewModel tab = Assert.IsOfType<CityTabViewModel>(management.Tab);
        tab.UpgradeCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ConfirmPromptViewModel>());

        await CaptureAsync(window, "prompt");
    }

    [AvaloniaTest]
    public async Task CityWithoutStackTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldCityDefinition cityDefinition = scenarioModel.Definitions.GetCity(new WorldCityDefinitionId(WorldRace.Human, 1));
        UnitModifierDefinitionId protectionId = Assert.NotNull(cityDefinition.ProtectionModifierId);
        UnitModifierDefinition protection = scenarioModel.Definitions.GetUnitModifier(protectionId);

        WorldUnit garrisonSoldier = new(new WorldUnitId("garrisonSoldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 0, soldierDefinition.Level, [UnitModifier.FromFortification(protection.Id)], null, false);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDefinition,
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(garrisonSoldier, GridPosition.FrontBottom, false)
                .Build());

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(soldierDefinition)
            .WithDefinition(cityDefinition)
            .WithDefinition(protection)
            .WithCity(city)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, city.Id));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CityInventoryOverflowTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        ItemDefinitionId[] itemIds =
        [
            new("G000IG0001"),
            new("G000IG0002"),
            new("G000IG0004"),
            new("G000IG0005"),
            new("G000IG1001"),
            new("G000IG2001"),
            new("G000IG3001"),
            new("G000IG4001"),
            new("G000IG7101"),
            new("G000IG6001"),
            new("G000IG7001"),
            new("G000IG9001")
        ];

        List<WorldItem> partyItems = [];
        List<WorldItem> cityItems = [];

        for (int index = 0; index < 40; index++)
        {
            partyItems.Add(new WorldItem(new WorldItemId($"PartyItem{index:D2}"), itemIds[index % itemIds.Length], Charges: null));
            cityItems.Add(new WorldItem(new WorldItemId($"CityItem{index:D2}"), itemIds[(index + 6) % itemIds.Length], Charges: null));
        }

        WorldState state = scenario.World.State;
        WorldStack hero = state.Stacks[new WorldStackId("S107KC0000")];
        WorldFortification capital = state.Fortifications[new WorldFortificationId("S107FT0000")];
        WorldStack loadedHero = hero with { Inventory = new WorldInventory([.. partyItems]) };
        WorldFortification loadedCapital = capital with { Inventory = new WorldInventory([.. cityItems]) };

        GameModel gameModel = LoadScenario(state with
        {
            Stacks = state.Stacks.SetItem(hero.Id, loadedHero),
            Fortifications = state.Fortifications.SetItem(capital.Id, loadedCapital)
        });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id));

        await CaptureAsync(window);

        gameViewModel.UpdateSettings(gameViewModel.Settings with { UiSize = UiSize.Small });

        await CaptureAsync(window, "small");
    }

    [AvaloniaTest]
    public async Task CityLeaderDetailsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
                new WorldCityDefinitionId(WorldRace.Human, 3),
                WorldResourceSet.Empty) with
            {
                VisionRadius = 5
            };

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDefinition,
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder().Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("visitors"),
            player.Id,
            city.Entrance,
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(cityDefinition)
            .WithCity(city)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, city.Id));

        await SkipFramesAsync(5);

        PointerTiltDecorator portrait = window.GetVisualDescendants().OfType<PointerTiltDecorator>().First(candidate => candidate.DataContext is StackLeaderViewModel);
        Point center = new(portrait.Bounds.Width / 2.0, portrait.Bounds.Height / 2.0);

        window.MouseDown(Assert.NotNull(portrait.TranslatePoint(center, window)), MouseButton.Right);

        await SkipFramesAsync(5);

        DetailsViewModel details = Assert.IsOfType<DetailsViewModel>(gameViewModel.TopScreen);

        Assert.IsOfType<UnitDetailsViewModel>(details.Content);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task DiplomacyTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenDiplomacyCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task DiplomacyEmptyTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        ImmutableSortedDictionary<WorldPlayerId, WorldPlayer> players = state.Players;

        foreach (WorldPlayer player in state.Players.Values)
        {
            if (player.Race != WorldRace.Neutral && player.Id != state.TurnInfo.CurrentPlayerId)
            {
                players = players.Remove(player.Id);
            }
        }

        GameModel gameModel = LoadScenario(state with { Players = players });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenDiplomacyCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task DiplomacyTradeItemTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenDiplomacyCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        DiplomacyTabViewModel diplomacy = Assert.IsOfType<DiplomacyTabViewModel>(screen.Tab);
        diplomacy.SelectAction(diplomacy.Actions[0]);

        await CaptureAsync(window);

        diplomacy.SelectOffer(diplomacy.Offers[0]);

        await CaptureAsync(window, "price");
    }

    [AvaloniaTest]
    public async Task DiplomacyGiveGoldTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenDiplomacyCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        DiplomacyTabViewModel diplomacy = Assert.IsOfType<DiplomacyTabViewModel>(screen.Tab);
        diplomacy.SelectAction(diplomacy.Actions[1]);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackDeadUnitTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit deadSoldier = new(new WorldUnitId("deadSoldier"), soldierDefinition.Id, 0, 0, soldierDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (deadSoldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackPendingUpgradeTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, soldierDefinition.ExperienceNextLevel - 1, soldierDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackBlockedUpgradeTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);
        UnitDefinition knightDefinition = scenarioModel.Definitions.GetUnit(humans.Units[1]);
        WorldPlayerBuildingDefinition barracks = TestHelpers.SimpleBuildingDefinition(new WorldPlayerBuildingDefinitionId("barracks"), WorldPlayerBuildingCategory.Unit);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Buildings = new WorldPlayerBuildings([barracks.Id], [])
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, soldierDefinition.ExperienceNextLevel - 1, soldierDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(barracks)
            .WithUnitUpgrade(new UnitUpgradeDefinition(soldierDefinition.Id, knightDefinition.Id, barracks.Id))
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackUnitModifiersTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);
        UnitModifierDefinition potionDefinition = scenarioModel.Definitions.GetUnitModifier(new UnitModifierDefinitionId("g000um2015"));
        UnitModifierDefinition boostDefinition = scenarioModel.Definitions.GetUnitModifier(new UnitModifierDefinitionId("g000um0001"));
        UnitModifierDefinition weakenDefinition = scenarioModel.Definitions.GetUnitModifier(new UnitModifierDefinitionId("g000um0045"));

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [UnitModifier.FromPotion(potionDefinition.Id, 3), new UnitModifier(boostDefinition.Id, RemainingTurns: 2)], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 0, soldierDefinition.Level, [new UnitModifier(weakenDefinition.Id, RemainingTurns: 2)], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .AddUnitModifier(potionDefinition)
            .AddUnitModifier(boostDefinition)
            .AddUnitModifier(weakenDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(potionDefinition)
            .WithDefinition(boostDefinition)
            .WithDefinition(weakenDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackDisbandPromptTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 0, soldierDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id);
        gameViewModel.OpenScreen(management);

        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);
        UnitGridSlotViewModel slot = tab.UnitGrid.Slots.First(slot => slot.Position == GridPosition.FrontCenter);

        tab.DragDrop.BeginDrag(slot.Reference);
        await tab.DragDrop.DropAsync(tab.DismissDropZone.DropReference);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackDragTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);
        ItemDefinition potionDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0005"));
        ItemDefinition scrollDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG5001"));
        SpellItemEffect scrollEffect = Assert.IsOfType<SpellItemEffect>(scrollDefinition.Effect);
        WorldSpellDefinition scrollSpell = scenarioModel.Definitions.GetSpell(scrollEffect.SpellId);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints / 2, 0, soldierDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("stack"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [
                        (leader, GridPosition.FrontBottom),
                        (soldier, GridPosition.FrontCenter)
                    ]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory(
                [
                    new WorldItem(new WorldItemId("Potion"), potionDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Scroll"), scrollDefinition.Id, Charges: null)
                ])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(potionDefinition)
            .WithDefinition(scrollDefinition)
            .WithDefinition(scrollSpell)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id);
        gameViewModel.OpenScreen(management);

        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);

        await CaptureAsync(window, "potion");

        tab.DragDrop.EndDrag();
        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[1].Reference);

        await CaptureAsync(window, "scroll");

        tab.DragDrop.EndDrag();

        UnitGridSlotViewModel unitSlot = tab.UnitGrid.Slots.First(slot => slot.Position == GridPosition.FrontCenter);
        Button unitButton = window.GetVisualDescendants().OfType<Button>().First(button => Equals(button.DataContext, unitSlot));
        Point unitCenter = Assert.NotNull(unitButton.TranslatePoint(new Point(unitButton.Bounds.Width / 2.0, unitButton.Bounds.Height / 2.0), window));

        window.MouseDown(unitCenter, MouseButton.Left);
        window.MouseMove(unitCenter + new Point(160, 30));

        await CaptureAsync(window, "unit");
    }

    [AvaloniaTest]
    public async Task StackDropItemTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);
        ItemDefinition potionDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0005"));
        ItemDefinition elixirDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0006"));
        ItemDefinition artifactDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG1002"));
        ItemDefinition bannerDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG2001"));
        ItemDefinition tomeDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG3001"));
        ItemDefinition scrollDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG5001"));
        ItemDefinition staffDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG6001"));
        UnitModifierDefinition artifactModifier = scenarioModel.Definitions.GetUnitModifier(Assert.NotNull(artifactDefinition.EquipmentModifierId));
        UnitModifierDefinition bannerModifier = scenarioModel.Definitions.GetUnitModifier(Assert.NotNull(bannerDefinition.EquipmentModifierId));
        UnitModifierDefinition tomeModifier = scenarioModel.Definitions.GetUnitModifier(Assert.NotNull(tomeDefinition.EquipmentModifierId));
        SpellItemEffect scrollEffect = Assert.IsOfType<SpellItemEffect>(scrollDefinition.Effect);
        WorldSpellDefinition scrollSpell = scenarioModel.Definitions.GetSpell(scrollEffect.SpellId);
        SpellItemEffect staffEffect = Assert.IsOfType<SpellItemEffect>(staffDefinition.Effect);
        WorldSpellDefinition staffSpell = scenarioModel.Definitions.GetSpell(staffEffect.SpellId);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 0, soldierDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("stack"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [
                        (leader, GridPosition.FrontBottom),
                        (soldier, GridPosition.FrontCenter)
                    ]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory(
                [
                    new WorldItem(new WorldItemId("Potion1"), potionDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Potion2"), potionDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Potion3"), potionDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Elixir"), elixirDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Artifact"), artifactDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Banner"), bannerDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Tome"), tomeDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Scroll1"), scrollDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Scroll2"), scrollDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("Staff"), staffDefinition.Id, Charges: null)
                ])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithRace(humans)
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(potionDefinition)
            .WithDefinition(elixirDefinition)
            .WithDefinition(artifactDefinition)
            .WithDefinition(artifactModifier)
            .WithDefinition(bannerDefinition)
            .WithDefinition(bannerModifier)
            .WithDefinition(tomeDefinition)
            .WithDefinition(tomeModifier)
            .WithDefinition(scrollDefinition)
            .WithDefinition(scrollSpell)
            .WithDefinition(staffDefinition)
            .WithDefinition(staffSpell)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id);
        gameViewModel.OpenScreen(management);

        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].GroupReference);

        await CaptureAsync(window, "drag");

        await tab.DragDrop.DropAsync(tab.GroundDropZone.DropReference);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[1].Reference);
        await tab.DragDrop.DropAsync(tab.InventoryTransfer.OtherInventory.DropReference);

        await CaptureAsync(window, "filled");

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);

        await CaptureAsync(window, "filled-drag");
    }

    [AvaloniaTest]
    public async Task StackTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.SelectNextStackCommand.Execute(null);
        world.OpenStackCommand.Execute(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackItemDetailsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        ItemDefinition bannerDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG1002"));
        UnitModifierDefinition bannerModifier = scenarioModel.Definitions.GetUnitModifier(Assert.NotNull(bannerDefinition.EquipmentModifierId));

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("stack"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Banner, new WorldItem(new WorldItemId("Banner"), bannerDefinition.Id, Charges: null))
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(bannerDefinition)
            .WithDefinition(bannerModifier)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id);
        gameViewModel.OpenScreen(management);

        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        gameViewModel.ShowDetails(Assert.NotNull(tab.Equipment.Slots[0].Details));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackItemDetailsMarkupTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        ItemDefinition bannerDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG1002")) with
        {
            NameTextId = new GlobalTextId(@"Banner of Might \c000;128;000;[Fine]\c000;000;000;"),
            DescriptionTextId = new GlobalTextId(@"\fMedBold;Raised over the host.\fNormal;\nIts colours: \c250;000;000;red\c000;000;000;, \c150;022;000;orange\c000;000;000;, \c255;255;000;yellow\c000;000;000;, \c000;128;000;green\c000;000;000;, \c000;128;128;teal\c000;000;000;, \c000;000;255;blue\c000;000;000;, \c128;000;128;purple\c000;000;000; and \c200;200;200;grey\c000;000;000;.")
        };
        UnitModifierDefinition bannerModifier = scenarioModel.Definitions.GetUnitModifier(Assert.NotNull(bannerDefinition.EquipmentModifierId));

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("stack"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Banner, new WorldItem(new WorldItemId("Banner"), bannerDefinition.Id, Charges: null))
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(bannerDefinition)
            .WithDefinition(bannerModifier)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id);
        gameViewModel.OpenScreen(management);

        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        gameViewModel.ShowDetails(Assert.NotNull(tab.Equipment.Slots[0].Details));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackUnequipDragTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        ItemDefinition bannerDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG1002"));
        UnitModifierDefinition bannerModifier = scenarioModel.Definitions.GetUnitModifier(Assert.NotNull(bannerDefinition.EquipmentModifierId));

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("stack"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Banner, new WorldItem(new WorldItemId("Banner"), bannerDefinition.Id, Charges: null))
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(bannerDefinition)
            .WithDefinition(bannerModifier)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id);
        gameViewModel.OpenScreen(management);

        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);
        tab.DragDrop.BeginDrag(tab.Equipment.Slots[0].Reference);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackWideTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1600, 900);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, new WorldStackId("S107KC0000")));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackInventoryOverflowTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        ItemDefinitionId[] itemIds =
        [
            new("G000IG0001"),
            new("G000IG0002"),
            new("G000IG0004"),
            new("G000IG0005"),
            new("G000IG1001"),
            new("G000IG2001"),
            new("G000IG3001"),
            new("G000IG4001"),
            new("G000IG7101"),
            new("G000IG6001"),
            new("G000IG7001"),
            new("G000IG9001"),
            new("G000IG0003"),
            new("G000IG0006"),
            new("G000IG0007"),
            new("G000IG0008"),
            new("G000IG1002"),
            new("G000IG1003"),
            new("G000IG1004"),
            new("G000IG2002"),
            new("G000IG2003"),
            new("G000IG3002"),
            new("G000IG3003"),
            new("G000IG4002")
        ];

        List<WorldItem> items = [];

        for (int index = 0; index < 40; index++)
        {
            items.Add(new WorldItem(new WorldItemId($"Item{index:D3}"), itemIds[index % itemIds.Length], Charges: null));
        }

        for (int index = 40; index < 137; index++)
        {
            items.Add(new WorldItem(new WorldItemId($"Item{index:D3}"), itemIds[0], Charges: null));
        }

        WorldState state = scenario.World.State;
        WorldStack hero = state.Stacks[new WorldStackId("S107KC0000")];
        WorldStack loadedHero = hero with { Inventory = new WorldInventory([.. items]) };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(hero.Id, loadedHero) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, hero.Id));

        await CaptureAsync(window);

        PagedItemsControl inventory = window.GetVisualDescendants().OfType<PagedItemsControl>().First();
        Button nextButton = inventory.GetVisualDescendants().OfType<Button>().First(button => button.Name == "PART_NextButton");

        Point center = new(nextButton.Bounds.Width / 2.0, nextButton.Bounds.Height / 2.0);
        Point point = Assert.NotNull(nextButton.TranslatePoint(center, window));

        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);

        await CaptureAsync(window, "end");
    }

    [AvaloniaTest]
    public async Task StackInventoryFilterTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        ItemDefinitionId[] itemIds =
        [
            new("G000IG0001"),
            new("G000IG0002"),
            new("G000IG0004"),
            new("G000IG0005"),
            new("G000IG1001"),
            new("G000IG2001"),
            new("G000IG3001"),
            new("G000IG4001"),
            new("G000IG7101"),
            new("G000IG6001"),
            new("G000IG7001"),
            new("G000IG9001"),
            new("G000IG0003"),
            new("G000IG0006"),
            new("G000IG1002"),
            new("G000IG2002"),
            new("G000IG3002"),
            new("G000IG4002")
        ];

        List<WorldItem> items = [];

        for (int index = 0; index < itemIds.Length; index++)
        {
            items.Add(new WorldItem(new WorldItemId($"Item{index:D3}"), itemIds[index], Charges: null));
        }

        WorldState state = scenario.World.State;
        WorldStack hero = state.Stacks[new WorldStackId("S107KC0000")];
        WorldStack loadedHero = hero with { Inventory = new WorldInventory([.. items]) };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(hero.Id, loadedHero) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, hero.Id));

        await SkipFramesAsync(5);

        window.KeyPress(Key.D5, RawInputModifiers.None, PhysicalKey.Digit5, "5");

        await CaptureAsync(window, "first-hotkey");

        ComboBox comboBox = window.GetVisualDescendants().OfType<ComboBox>().First(candidate => candidate.Classes.Contains("inventory-filter"));
        comboBox.IsDropDownOpen = true;

        await CaptureAsync(window, "open");

        window.KeyPress(Key.D2, RawInputModifiers.None, PhysicalKey.Digit2, "2");

        await CaptureAsync(window, "selected");

        window.KeyPress(Key.D5, RawInputModifiers.None, PhysicalKey.Digit5, "5");

        await CaptureAsync(window, "hotkey");

        window.KeyPress(Key.OemTilde, RawInputModifiers.None, PhysicalKey.Backquote, "`");

        await CaptureAsync(window, "all-hotkey");
    }

    [AvaloniaTest]
    public async Task StackInventoryFilterGermanTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        ItemDefinitionId[] itemIds =
        [
            new("G000IG0001"),
            new("G000IG0002"),
            new("G000IG0004"),
            new("G000IG0005"),
            new("G000IG1001"),
            new("G000IG2001"),
            new("G000IG3001"),
            new("G000IG4001"),
            new("G000IG7101"),
            new("G000IG6001"),
            new("G000IG7001"),
            new("G000IG9001"),
            new("G000IG0003"),
            new("G000IG0006"),
            new("G000IG1002"),
            new("G000IG2002"),
            new("G000IG3002"),
            new("G000IG4002")
        ];

        List<WorldItem> items = [];

        for (int index = 0; index < itemIds.Length; index++)
        {
            items.Add(new WorldItem(new WorldItemId($"Item{index:D3}"), itemIds[index], Charges: null));
        }

        WorldState state = scenario.World.State;
        WorldStack hero = state.Stacks[new WorldStackId("S107KC0000")];
        WorldStack loadedHero = hero with { Inventory = new WorldInventory([.. items]) };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(hero.Id, loadedHero) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        gameViewModel.UpdateSettings(GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.German, null, BattlePosition.Left, true, true, false, true));
        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, hero.Id));

        await SkipFramesAsync(5);

        ComboBox comboBox = window.GetVisualDescendants().OfType<ComboBox>().First(candidate => candidate.Classes.Contains("inventory-filter"));
        comboBox.IsDropDownOpen = true;

        await CaptureAsync(window);

        gameViewModel.UpdateSettings(GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true));
    }

    [AvaloniaTest]
    public async Task StackLeaderDetailsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, new WorldStackId("S107KC0000")));

        await SkipFramesAsync(5);

        PointerTiltDecorator portrait = window.GetVisualDescendants().OfType<PointerTiltDecorator>().First(candidate => candidate.DataContext is StackLeaderViewModel);
        Point center = new(portrait.Bounds.Width / 2.0, portrait.Bounds.Height / 2.0);

        window.MouseDown(Assert.NotNull(portrait.TranslatePoint(center, window)), MouseButton.Right);

        await SkipFramesAsync(5);

        DetailsViewModel details = Assert.IsOfType<DetailsViewModel>(gameViewModel.TopScreen);

        Assert.IsOfType<UnitDetailsViewModel>(details.Content);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task StackPermanentModifierDetailsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(new UnitDefinitionId("g000uu8009"));
        UnitModifierDefinition leadership = scenarioModel.Definitions.GetUnitModifier(new UnitModifierDefinitionId("g000um4006"));
        UnitModifierDefinition ward = scenarioModel.Definitions.GetUnitModifier(new UnitModifierDefinitionId("g000um0001"));
        UnitModifierDefinition armor = scenarioModel.Definitions.GetUnitModifier(new UnitModifierDefinitionId("g000um0012"));

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(
            new WorldUnitId("leader"),
            leaderDefinition.Id,
            leaderDefinition.MaxHitpoints,
            0,
            leaderDefinition.Level,
            [UnitModifier.Permanent(leadership.Id), UnitModifier.Permanent(leadership.Id), UnitModifier.FromEquipment(ward.Id), UnitModifier.Permanent(armor.Id)],
            null,
            false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(leadership)
            .AddUnitModifier(ward)
            .AddUnitModifier(armor)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("leader"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(leadership)
            .WithDefinition(ward)
            .WithDefinition(armor)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id));

        await CaptureAsync(window, "stack");

        PointerTiltDecorator portrait = window.GetVisualDescendants().OfType<PointerTiltDecorator>().First(candidate => candidate.DataContext is StackLeaderViewModel);
        Point center = new(portrait.Bounds.Width / 2.0, portrait.Bounds.Height / 2.0);

        window.MouseDown(Assert.NotNull(portrait.TranslatePoint(center, window)), MouseButton.Right);

        await SkipFramesAsync(5);

        DetailsViewModel details = Assert.IsOfType<DetailsViewModel>(gameViewModel.TopScreen);

        Assert.IsOfType<UnitDetailsViewModel>(details.Content);

        await CaptureAsync(window, "details");
    }

    [AvaloniaTest]
    public async Task ExchangeTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);
        UnitDefinition archerDefinition = scenarioModel.Definitions.GetUnit(humans.Units[1]);
        ItemDefinition healingPotionDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0001"));
        ItemDefinition strengthPotionDefinition = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0005"));

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 0, soldierDefinition.Level, [], null, false);
        WorldUnit archer = new(new WorldUnitId("archer"), archerDefinition.Id, archerDefinition.MaxHitpoints, 0, archerDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .AddUnit(archerDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("stack"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [
                        (leader, GridPosition.FrontBottom),
                        (soldier, GridPosition.FrontCenter),
                        (archer, GridPosition.BackCenter)
                    ]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory(
                [
                    new WorldItem(new WorldItemId("HealingPotion"), healingPotionDefinition.Id, Charges: null),
                    new WorldItem(new WorldItemId("StrengthPotion"), strengthPotionDefinition.Id, Charges: null)
                ])
            };

        WorldStack otherStack = stack with
        {
            Id = new WorldStackId("other-stack"),
            Position = new WorldPosition(5, 4),
            Units = TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
            Inventory = new WorldInventory([new WorldItem(new WorldItemId("SecondHealingPotion"), healingPotionDefinition.Id, Charges: null)])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(archerDefinition)
            .WithDefinition(healingPotionDefinition)
            .WithDefinition(strengthPotionDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ManagementScreenViewModel screen = ManagementScreenViewModel.CreateForExchange(gameModel, gameViewModel, stack.Id, otherStack.Id);
        gameViewModel.OpenScreen(screen);

        await CaptureAsync(window);

        ExchangeTabViewModel tab = Assert.IsOfType<ExchangeTabViewModel>(screen.Tab);
        UnitGridSlotViewModel source = tab.StackGrid.Slots.First(slot => slot.Position == GridPosition.FrontCenter);
        tab.DragDrop.BeginDrag(source.Reference);

        await CaptureAsync(window, "drag-unit");
    }

    [AvaloniaTest]
    public async Task ExchangeEquipmentTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldStack hero = state.Stacks[new WorldStackId("S107KC0000")] with
        {
            Position = new WorldPosition(13, 18),
            Inventory = new WorldInventory([new WorldItem(new WorldItemId("CarriedPotion"), new ItemDefinitionId("G000IG0005"), Charges: null)]),
            Equipment = LeaderEquipment.Empty
                .With(LeaderEquipmentSlot.Banner, new WorldItem(new WorldItemId("Banner"), new ItemDefinitionId("G000IG1001"), Charges: null))
                .With(LeaderEquipmentSlot.Battle1, new WorldItem(new WorldItemId("Potion"), new ItemDefinitionId("G000IG0001"), Charges: null))
                .With(LeaderEquipmentSlot.Artifact1, new WorldItem(new WorldItemId("Artifact"), new ItemDefinitionId("G000IG2001"), Charges: null))
        };
        WorldStack escort = hero with
        {
            Id = new WorldStackId("Escort"),
            Position = new WorldPosition(14, 18),
            Inventory = WorldInventory.Empty,
            Equipment = LeaderEquipment.Empty
                .With(LeaderEquipmentSlot.Battle2, new WorldItem(new WorldItemId("OtherPotion"), new ItemDefinitionId("G000IG0002"), Charges: null))
        };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(hero.Id, hero).Add(escort.Id, escort) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        ManagementScreenViewModel screen = ManagementScreenViewModel.CreateForExchange(gameModel, gameViewModel, hero.Id, escort.Id);
        gameViewModel.OpenScreen(screen);

        ExchangeTabViewModel tab = Assert.IsOfType<ExchangeTabViewModel>(screen.Tab);
        window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        Assert.That(tab.IsEquipmentVisible, Is.True);

        await CaptureAsync(window);

        tab.DragDrop.BeginDrag(tab.Equipment.Slots.First(slot => slot.Slot == LeaderEquipmentSlot.Battle1).Reference);

        await CaptureAsync(window, "drag");
    }

    [AvaloniaTest]
    public async Task ExchangeInventoryOverflowTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        ItemDefinitionId[] itemIds =
        [
            new("G000IG0001"),
            new("G000IG0002"),
            new("G000IG0004"),
            new("G000IG0005"),
            new("G000IG1001"),
            new("G000IG2001"),
            new("G000IG3001"),
            new("G000IG4001"),
            new("G000IG7101"),
            new("G000IG6001"),
            new("G000IG7001"),
            new("G000IG9001")
        ];

        List<WorldItem> items = [];
        List<WorldItem> otherItems = [];

        for (int index = 0; index < 40; index++)
        {
            items.Add(new WorldItem(new WorldItemId($"Item{index:D2}"), itemIds[index % itemIds.Length], Charges: null));
            otherItems.Add(new WorldItem(new WorldItemId($"OtherItem{index:D2}"), itemIds[(index + 6) % itemIds.Length], Charges: null));
        }

        WorldState state = scenario.World.State;
        WorldStack hero = state.Stacks[new WorldStackId("S107KC0000")];
        WorldStack loadedHero = hero with { Position = new WorldPosition(13, 18), Inventory = new WorldInventory([.. items]) };
        WorldStack escort = hero with { Id = new WorldStackId("Escort"), Position = new WorldPosition(14, 18), Inventory = new WorldInventory([.. otherItems]) };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(hero.Id, loadedHero).Add(escort.Id, escort) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        ManagementScreenViewModel screen = ManagementScreenViewModel.CreateForExchange(gameModel, gameViewModel, hero.Id, escort.Id);
        gameViewModel.OpenScreen(screen);

        await CaptureAsync(window);

        ExchangeTabViewModel tab = Assert.IsOfType<ExchangeTabViewModel>(screen.Tab);
        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);

        await CaptureAsync(window, "drag");
    }

    [AvaloniaTest]
    public async Task LeaderAbilitiesTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]) with
        {
            LeaderAbilities = Enum.GetValues<LeaderAbility>().Aggregate(LeaderAbility.None, (all, ability) => all | ability)
        };
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);
        UnitDefinition archerDefinition = scenarioModel.Definitions.GetUnit(humans.Units[1]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 0, soldierDefinition.Level, [], null, false);
        WorldUnit archer = new(new WorldUnitId("archer"), archerDefinition.Id, archerDefinition.MaxHitpoints, 0, archerDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .AddUnit(archerDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter),
                    (archer, GridPosition.BackCenter)
                ]),
            movementPoints: 20);

        WorldStack otherStack = stack with
        {
            Id = new WorldStackId("other-stack"),
            Position = new WorldPosition(5, 4),
            Units = TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(archerDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ManagementScreenViewModel exchange = ManagementScreenViewModel.CreateForExchange(gameModel, gameViewModel, stack.Id, otherStack.Id);
        gameViewModel.OpenScreen(exchange);

        await CaptureAsync(window, "exchange");

        gameViewModel.CloseScreen(exchange);
        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id));

        await CaptureAsync(window, "stack");
    }

    [AvaloniaTest]
    public async Task MercenaryCampTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldMerchantSite textSource = scenarioModel.Snapshot.WorldState.Sites.Values.OfType<WorldMerchantSite>().First();
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);
        UnitDefinition archerDefinition = scenarioModel.Definitions.GetUnit(humans.Units[1]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);

        WorldMercenarySite site = new(
            new WorldSiteId("camp"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: textSource.TitleTextId,
            GreetingTextId: textSource.GreetingTextId,
            [
                new WorldMercenaryUnit(soldierDefinition.Id, 1, false),
                new WorldMercenaryUnit(archerDefinition.Id, 3, true)
            ],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            site.Entrance,
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(archerDefinition)
            .WithUnitDynamicUpgrade(scenarioModel.Definitions.GetUnitDynamicUpgrade(archerDefinition.Id))
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForSite(gameModel, gameViewModel, site.Id, stack.Id);
        gameViewModel.OpenScreen(management);

        await CaptureAsync(window);

        MercenaryTabViewModel mercenaryTab = Assert.IsOfType<MercenaryTabViewModel>(management.Tab);
        mercenaryTab.Mercenaries[0].SelectCommand.Execute(null);

        await CaptureAsync(window, "selected");

        await Assert.NotNull(mercenaryTab.Offer).ActCommand.ExecuteAsync(null);
        await Assert.NotNull(mercenaryTab.Offer).ActCommand.ExecuteAsync(null);
        await Assert.NotNull(mercenaryTab.Offer).ActCommand.ExecuteAsync(null);

        await CaptureAsync(window, "unaffordable");
    }

    [AvaloniaTest]
    public async Task MerchantShopTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldMerchantSite textSource = scenarioModel.Snapshot.WorldState.Sites.Values.OfType<WorldMerchantSite>().First();
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        ItemDefinition healingPotion = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0001"));
        ItemDefinition manaPotion = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0002"));
        UnitModifierDefinition manaPotionBoost = scenarioModel.Definitions.GetUnitModifier(new UnitModifierDefinitionId("g000um2002"));

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0)
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);

        WorldMerchantSite site = new(
            new WorldSiteId("shop"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: textSource.TitleTextId,
            GreetingTextId: textSource.GreetingTextId,
            [
                new WorldMerchantItem(healingPotion.Id, 5),
                new WorldMerchantItem(manaPotion.Id, 2)
            ],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("stack"),
                player.Id,
                site.Entrance,
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory(
                [
                    new WorldItem(new WorldItemId("HealingPotion"), healingPotion.Id, Charges: null),
                    new WorldItem(new WorldItemId("ManaPotion"), manaPotion.Id, Charges: null),
                    new WorldItem(new WorldItemId("SecondHealingPotion"), healingPotion.Id, Charges: null)
                ])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(healingPotion)
            .WithDefinition(manaPotion)
            .WithDefinition(manaPotionBoost)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForSite(gameModel, gameViewModel, site.Id, stack.Id);
        gameViewModel.OpenScreen(management);

        await CaptureAsync(window);

        MerchantTabViewModel merchant = Assert.IsOfType<MerchantTabViewModel>(management.Tab);
        merchant.PurchaseItems[0].SelectCommand.Execute(null);

        await CaptureAsync(window, "selected");

        merchant.SellItems[0].SelectCommand.Execute(null);

        await CaptureAsync(window, "sell-selected");

        merchant.DragDrop.BeginDrag(merchant.SellItems[0].Reference);
        await CaptureAsync(window, "drag-sell");
        merchant.DragDrop.EndDrag();

        merchant.DragDrop.BeginDrag(merchant.PurchaseItems[1].Reference);
        await CaptureAsync(window, "drag-purchase");
        merchant.DragDrop.EndDrag();
    }

    [AvaloniaTest]
    public async Task MageTowerTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldMageSite textSource = scenarioModel.Snapshot.WorldState.Sites.Values.OfType<WorldMageSite>().First();
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);

        List<KeyValuePair<WorldSpellDefinitionId, WorldResourceSet>> siteSpells =
        [
            .. scenarioModel.Definitions.GetSpellResearchCosts(new LordDefinitionId("g000LR0001"))
                .OrderBy(pair => pair.Key.Value)
                .Take(3)
        ];

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(2000, 2000, 2000, 2000, 2000, 2000)
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);

        WorldMageSite site = new(
            new WorldSiteId("tower"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: textSource.TitleTextId,
            GreetingTextId: textSource.GreetingTextId,
            [.. siteSpells.Select(pair => pair.Key)],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            site.Entrance,
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        TestWorldEngineBuilder builder = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace);

        foreach ((WorldSpellDefinitionId spellId, WorldResourceSet cost) in siteSpells)
        {
            builder.WithDefinition(scenarioModel.Definitions.GetSpell(spellId));
            builder.WithResearchableSpell(new WorldSpellResearchCost(player.LordId, spellId, cost));
        }

        (GameSession session, _) = builder.BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForSite(gameModel, gameViewModel, site.Id, stack.Id);
        gameViewModel.OpenScreen(management);

        await CaptureAsync(window);

        MageTabViewModel mage = Assert.IsOfType<MageTabViewModel>(management.Tab);
        mage.Spells[0].SelectCommand.Execute(null);

        await CaptureAsync(window, "selected");
    }

    [AvaloniaTest]
    public async Task TrainerTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldMerchantSite textSource = scenarioModel.Snapshot.WorldState.Sites.Values.OfType<WorldMerchantSite>().First();
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitDefinition soldierDefinition = scenarioModel.Definitions.GetUnit(humans.Units[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0)
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 20, soldierDefinition.Level, [], null, false);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldTrainerSite site = new(
            new WorldSiteId("trainer"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: textSource.TitleTextId,
            GreetingTextId: textSource.GreetingTextId,
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            site.Entrance,
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForSite(gameModel, gameViewModel, site.Id, stack.Id);
        gameViewModel.OpenScreen(management);

        TrainerTabViewModel trainer = Assert.IsOfType<TrainerTabViewModel>(management.Tab);

        UnitGridSlotViewModel slot = trainer.Stack.UnitGrid.Slots.First(slot => slot.Position == GridPosition.FrontCenter);

        await slot.SelectCommand.ExecuteAsync(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task MarketTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldMerchantSite textSource = scenarioModel.Snapshot.WorldState.Sites.Values.OfType<WorldMerchantSite>().First();
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = scenarioModel.Definitions.GetUnit(humans.Leaders[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(400, 0, 60, 120, 0, 0)
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, leaderDefinition.Level, [], null, false);

        WorldMarketSite site = new(
            new WorldSiteId("market"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: textSource.TitleTextId,
            GreetingTextId: textSource.GreetingTextId,
            Resources: new WorldResourceSet(1500, 300, 0, 400, 250, 0),
            InfiniteResources: [WorldResourceType.Gold],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            site.Entrance,
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.DeathMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.RuneMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.InfernalMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.LifeMana, 25, WorldResourceType.Gold, 50),
                    new WorldResourceExchangeRate(WorldResourceType.InfernalMana, 25, WorldResourceType.Gold, 50)
                ]
            })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForSite(gameModel, gameViewModel, site.Id, stack.Id);
        gameViewModel.OpenScreen(management);

        await CaptureAsync(window);

        MarketTabViewModel market = Assert.IsOfType<MarketTabViewModel>(management.Tab);
        market.Exchanges[0].SelectCommand.Execute(null);
        market.Count = 3;

        await CaptureAsync(window, "selected");

        market.Count = 8;

        await CaptureAsync(window, "unavailable");
    }

    [AvaloniaTest]
    public async Task ThiefActionTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition undead = scenarioModel.Definitions.GetRace(WorldRace.Undead);
        UnitDefinition thiefDefinition = humans.Leaders
            .Select(scenarioModel.Definitions.GetUnit)
            .First(definition => definition.LeaderCategory == UnitLeaderCategory.Thief);
        UnitDefinition enemyDefinition = scenarioModel.Definitions.GetUnit(undead.Leaders[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);

        WorldUnit thief = new(new WorldUnitId("thief"), thiefDefinition.Id, thiefDefinition.MaxHitpoints, 0, thiefDefinition.Level, [], null, false);
        WorldUnit enemyLeader = new(new WorldUnitId("enemyLeader"), enemyDefinition.Id, enemyDefinition.MaxHitpoints, 0, enemyDefinition.Level, [], null, false);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(thief, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldStack enemyStack = TestHelpers.SimpleStack(
            new WorldStackId("enemy"),
            enemy.Id,
            new WorldPosition(4, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(enemyLeader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        TestWorldEngineBuilder builder = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithDefinition(thiefDefinition)
            .WithDefinition(enemyDefinition)
            .WithStack(thiefStack)
            .WithStack(enemyStack)
            .WithSubrace(TestHelpers.NeutralSubrace);

        foreach (WorldThiefActionType type in Enum.GetValues<WorldThiefActionType>())
        {
            WorldThiefActionDefinition? definition = scenarioModel.Definitions.TryGetThiefAction(type);

            if (definition is not null)
            {
                builder.WithDefinition(definition);
            }
        }

        (GameSession session, _) = builder.BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        gameViewModel.OpenScreen(new ThiefActionScreenViewModel(gameModel, gameViewModel, thiefStack.Id, enemyStack.Position));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task ThiefActionCancelTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition undead = scenarioModel.Definitions.GetRace(WorldRace.Undead);
        UnitDefinition thiefDefinition = humans.Leaders
            .Select(scenarioModel.Definitions.GetUnit)
            .First(definition => definition.LeaderCategory == UnitLeaderCategory.Thief);
        UnitDefinition enemyDefinition = scenarioModel.Definitions.GetUnit(undead.Leaders[0]);

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);

        WorldUnit thief = new(new WorldUnitId("thief"), thiefDefinition.Id, thiefDefinition.MaxHitpoints, 0, thiefDefinition.Level, [], null, false);
        WorldUnit enemyLeader = new(new WorldUnitId("enemyLeader"), enemyDefinition.Id, enemyDefinition.MaxHitpoints, 0, enemyDefinition.Level, [], null, false);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(thief, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldStack enemyStack = TestHelpers.SimpleStack(
            new WorldStackId("enemy"),
            enemy.Id,
            new WorldPosition(4, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(enemyLeader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        TestWorldEngineBuilder builder = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithDefinition(thiefDefinition)
            .WithDefinition(enemyDefinition)
            .WithStack(thiefStack)
            .WithStack(enemyStack)
            .WithSubrace(TestHelpers.NeutralSubrace);

        foreach (WorldThiefActionType type in Enum.GetValues<WorldThiefActionType>())
        {
            WorldThiefActionDefinition? definition = scenarioModel.Definitions.TryGetThiefAction(type);

            if (definition is not null)
            {
                builder.WithDefinition(definition);
            }
        }

        (GameSession session, _) = builder.BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        ThiefActionScreenViewModel actions = new(gameModel, gameViewModel, thiefStack.Id, enemyStack.Position);
        gameViewModel.OpenScreen(actions);

        actions.CloseCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ConfirmPromptViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task ThiefStealTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition thiefDefinition = humans.Leaders
            .Select(scenarioModel.Definitions.GetUnit)
            .First(definition => definition.LeaderCategory == UnitLeaderCategory.Thief);
        ItemDefinition healingPotion = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0001"));
        ItemDefinition manaPotion = scenarioModel.Definitions.GetItem(new ItemDefinitionId("G000IG0002"));

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit thief = new(new WorldUnitId("thief"), thiefDefinition.Id, thiefDefinition.MaxHitpoints, 0, thiefDefinition.Level, [], null, false);

        WorldMerchantSite site = new(
            new WorldSiteId("shop"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            [
                new WorldMerchantItem(healingPotion.Id, 5),
                new WorldMerchantItem(manaPotion.Id, 2)
            ],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player.Id,
            new WorldPosition(5, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(thief, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        TestWorldEngineBuilder builder = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(thiefDefinition)
            .WithDefinition(healingPotion)
            .WithDefinition(manaPotion)
            .WithStack(thiefStack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace);

        foreach (WorldThiefActionType type in Enum.GetValues<WorldThiefActionType>())
        {
            WorldThiefActionDefinition? definition = scenarioModel.Definitions.TryGetThiefAction(type);

            if (definition is not null)
            {
                builder.WithDefinition(definition);
            }
        }

        (GameSession session, _) = builder.BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ThiefActionScreenViewModel actions = new(gameModel, gameViewModel, thiefStack.Id, site.Entrance);
        gameViewModel.OpenScreen(actions);

        await actions.SelectActionAsync(actions.Actions[0]);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ThiefStealScreenViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task ThiefStealSpellTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenarioModel = LoadScenario(null);
        WorldMageSite textSource = scenarioModel.Snapshot.WorldState.Sites.Values.OfType<WorldMageSite>().First();
        WorldRaceDefinition humans = scenarioModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition thiefDefinition = humans.Leaders
            .Select(scenarioModel.Definitions.GetUnit)
            .First(definition => definition.LeaderCategory == UnitLeaderCategory.Thief);

        List<KeyValuePair<WorldSpellDefinitionId, WorldResourceSet>> siteSpells =
        [
            .. scenarioModel.Definitions.GetSpellResearchCosts(new LordDefinitionId("g000LR0001"))
                .OrderBy(pair => pair.Key.Value)
                .Take(3)
        ];

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit thief = new(new WorldUnitId("thief"), thiefDefinition.Id, thiefDefinition.MaxHitpoints, 0, thiefDefinition.Level, [], null, false);

        WorldMageSite site = new(
            new WorldSiteId("tower"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: textSource.TitleTextId,
            GreetingTextId: textSource.GreetingTextId,
            [.. siteSpells.Select(pair => pair.Key)],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player.Id,
            new WorldPosition(5, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(thief, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        TestWorldEngineBuilder builder = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(thiefDefinition)
            .WithStack(thiefStack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace);

        foreach ((WorldSpellDefinitionId spellId, WorldResourceSet cost) in siteSpells)
        {
            builder.WithDefinition(scenarioModel.Definitions.GetSpell(spellId));
            builder.WithResearchableSpell(new WorldSpellResearchCost(player.LordId, spellId, cost));
        }

        foreach (WorldThiefActionType type in Enum.GetValues<WorldThiefActionType>())
        {
            WorldThiefActionDefinition? definition = scenarioModel.Definitions.TryGetThiefAction(type);

            if (definition is not null)
            {
                builder.WithDefinition(definition);
            }
        }

        (GameSession session, _) = builder.BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, scenarioModel.Texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        ThiefActionScreenViewModel actions = new(gameModel, gameViewModel, thiefStack.Id, site.Entrance);
        gameViewModel.OpenScreen(actions);

        await actions.SelectActionAsync(actions.Actions[0]);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ThiefStealScreenViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task UnitPurchaseTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        ManagementScreenViewModel management = new(
            gameModel,
            gameViewModel,
            ManagementScreenType.City,
            null,
            ScreenMusic.Keep,
            null,
            screen => new CityTabViewModel(gameModel, gameViewModel, screen, new WorldFortificationId("S107FT0000")));

        CityTabViewModel city = Assert.IsOfType<CityTabViewModel>(management.Tab);

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(city);

        UnitGridSlotViewModel emptySlot = city.GarrisonGrid.Slots.First(slot => !slot.HasUnit && slot.IsVisible);
        await emptySlot.SelectCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<UnitPurchaseViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task LeaderPurchaseTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldCapital capital = gameModel.Snapshot.WorldState.Fortifications.Values.OfType<WorldCapital>().First();
        WorldPlan plan = WorldPlan.For(gameModel.World.State);
        WorldStack stack = Assert.NotNull(plan.GetStackAt(capital.Entrance));
        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(stack.Id, new WorldPosition(11, 14), AvoidBattles: false));

        ManagementScreenViewModel management = new(
            gameModel,
            gameViewModel,
            ManagementScreenType.Capital,
            null,
            ScreenMusic.Keep,
            null,
            screen => new CityTabViewModel(gameModel, gameViewModel, screen, capital.Id));

        CityTabViewModel city = Assert.IsOfType<CityTabViewModel>(management.Tab);

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(city);

        Assert.That(city.HasStack, Is.False);

        city.LeaderBlankslate.HireCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<LeaderPurchaseViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task LeaderUpgradeTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldStackId stackId = new("S107KC0000");
        WorldStack stack = state.Stacks[stackId];
        (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(scenario.Definitions);

        WorldStack upgradable = stack with
        {
            Units = stack.Units.Replace(leader, leader with { Level = 3 }),
            PendingLeaderUpgrades = 1
        };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(stackId, upgradable) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        LeaderUpgradeViewModel upgrades = new(gameModel, gameViewModel, stackId);
        gameViewModel.OpenScreen(upgrades);

        await CaptureAsync(window);

        upgrades.Options[0].SelectCommand.Execute(null);

        await CaptureAsync(window, "selected");
    }

    [AvaloniaTest]
    public async Task LeaderExportTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldStack stack = state.Stacks[new WorldStackId("S107KC0000")];

        (WorldUnit leader, _, _) = stack.GetLeader(scenario.Definitions);

        WorldStack equipped = stack with
        {
            Equipment = LeaderEquipment.Empty.With(
                LeaderEquipmentSlot.Banner,
                new WorldItem(new WorldItemId("S107IM9001"), new ItemDefinitionId("G000IG1001"), Charges: null)),
            BattlesWon = 1
        };
        WorldStack other = stack with
        {
            Id = new WorldStackId("S107KC9999"),
            Position = new WorldPosition(stack.Position.X + 1, stack.Position.Y),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Id = new WorldUnitId("S107UN9999"), DefinitionId = new UnitDefinitionId("G000UU0020") }, GridPosition.FrontCenter, false)
                .Build(),
            Equipment = LeaderEquipment.Empty.With(
                LeaderEquipmentSlot.Banner,
                new WorldItem(new WorldItemId("S107IM9002"), new ItemDefinitionId("G000IG1001"), Charges: null)),
            Inventory = new WorldInventory([])
        };

        GameModel gameModel = LoadScenario(state with { Stacks = state.Stacks.SetItem(equipped.Id, equipped).SetItem(other.Id, other) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        LeaderExportScreenViewModel screen = new(gameModel, gameViewModel);
        screen.Items[3].AddCommand.Execute(null);
        screen.Items[3].AddCommand.Execute(null);
        gameViewModel.OpenScreen(screen);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CapitalSceneBuildingsTest()
    {
        using Sandbox sb = Sandbox.Create();

        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Buildings = new WorldPlayerBuildings(
                [],
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0002"),
                    new WorldPlayerBuildingDefinitionId("G000BB0003"),
                    new WorldPlayerBuildingDefinitionId("G000BB0004"),
                    new WorldPlayerBuildingDefinitionId("G000BB0005"),
                    new WorldPlayerBuildingDefinitionId("G000BB0006"),
                    new WorldPlayerBuildingDefinitionId("G000BB0007"),
                    new WorldPlayerBuildingDefinitionId("G000BB0008"),
                    new WorldPlayerBuildingDefinitionId("G000BB0009"),
                    new WorldPlayerBuildingDefinitionId("G000BB0010"),
                    new WorldPlayerBuildingDefinitionId("G000BB0011"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0013"),
                    new WorldPlayerBuildingDefinitionId("G000BB0014"),
                    new WorldPlayerBuildingDefinitionId("G000BB0015"),
                    new WorldPlayerBuildingDefinitionId("G000BB0016"),
                    new WorldPlayerBuildingDefinitionId("G000BB0017"),
                    new WorldPlayerBuildingDefinitionId("G000BB0018"),
                    new WorldPlayerBuildingDefinitionId("G000BB0019"),
                    new WorldPlayerBuildingDefinitionId("G000BB0020"),
                    new WorldPlayerBuildingDefinitionId("G000BB0021"),
                    new WorldPlayerBuildingDefinitionId("G000BB0022"),
                    new WorldPlayerBuildingDefinitionId("G000BB0023"),
                    new WorldPlayerBuildingDefinitionId("G000BB0024"),
                    new WorldPlayerBuildingDefinitionId("G000BB0025")
                ])
        };

        WorldRaceDefinition raceDefinition = new(
            Race: WorldRace.Human,
            NameTextId: new GlobalTextId("Human"),
            Income: WorldResourceSet.Empty,
            NativeTerrain: WorldMapTerrain.Human,
            IsPlayable: true,
            CapitalRegeneration: 35,
            CapitalProtectionModifierId: null,
            Cities: [],
            Leaders: [],
            Units: [],
            MaleLeaderNameCount: 0,
            FemaleLeaderNameCount: 0);

        WorldCapitalSceneDefinition capitalScene = new(
            WorldRace.Human,
            [
                new WorldCapitalSceneLayer.Background(0),
                new WorldCapitalSceneLayer.Background(1),
                new WorldCapitalSceneLayer.Animation(0),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0012")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0015")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0022")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0014")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0016")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0017")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0018")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0019")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0020")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0021")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0024")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0025")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0005")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0004")),
                new WorldCapitalSceneLayer.Background(2),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0009")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0008")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0003")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0006")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0007")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0001")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0011")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0010")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0002")),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0013")),
                new WorldCapitalSceneLayer.Animation(1),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0023"))
            ]);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        TestWorldEngineBuilder builder = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(capitalScene)
            .WithRace(raceDefinition)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace);

        foreach (WorldPlayerBuildingDefinitionId buildingId in player.Buildings.Acquired)
        {
            builder.WithDefinition(MakeBuildingDefinition(buildingId));
        }

        (GameSession session, _) = builder.BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);
        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CapitalBuildingsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenBuildingsCommand.Execute(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CapitalBuildingsTreeTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlayerId playerId = state.TurnInfo.CurrentPlayerId;
        WorldPlayer player = state.Players[playerId];

        WorldPlayer expanded = player with
        {
            Resources = player.Resources with { Gold = 5000 },
            Buildings = new WorldPlayerBuildings(
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0002"),
                    new WorldPlayerBuildingDefinitionId("G000BB0003"),
                    new WorldPlayerBuildingDefinitionId("G000BB0004"),
                    new WorldPlayerBuildingDefinitionId("G000BB0005"),
                    new WorldPlayerBuildingDefinitionId("G000BB0006"),
                    new WorldPlayerBuildingDefinitionId("G000BB0007"),
                    new WorldPlayerBuildingDefinitionId("G000BB0008"),
                    new WorldPlayerBuildingDefinitionId("G000BB0009"),
                    new WorldPlayerBuildingDefinitionId("G000BB0010"),
                    new WorldPlayerBuildingDefinitionId("G000BB0011"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0013"),
                    new WorldPlayerBuildingDefinitionId("G000BB0014"),
                    new WorldPlayerBuildingDefinitionId("G000BB0015"),
                    new WorldPlayerBuildingDefinitionId("G000BB0016"),
                    new WorldPlayerBuildingDefinitionId("G000BB0017"),
                    new WorldPlayerBuildingDefinitionId("G000BB0018"),
                    new WorldPlayerBuildingDefinitionId("G000BB0019"),
                    new WorldPlayerBuildingDefinitionId("G000BB0020"),
                    new WorldPlayerBuildingDefinitionId("G000BB0021"),
                    new WorldPlayerBuildingDefinitionId("G000BB0022"),
                    new WorldPlayerBuildingDefinitionId("G000BB0023"),
                    new WorldPlayerBuildingDefinitionId("G000BB0024"),
                    new WorldPlayerBuildingDefinitionId("G000BB0025")
                ],
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0002"),
                    new WorldPlayerBuildingDefinitionId("G000BB0010"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0013"),
                    new WorldPlayerBuildingDefinitionId("G000BB0023")
                ])
        };

        GameModel gameModel = LoadScenario(state with { Players = state.Players.SetItem(playerId, expanded) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(new ManagementScreenViewModel(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, screen => new BuildingTabViewModel(gameModel, gameViewModel, screen)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CapitalBuildingsTreeStatesTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlayerId playerId = state.TurnInfo.CurrentPlayerId;
        WorldPlayer player = state.Players[playerId];

        WorldPlayer expanded = player with
        {
            Resources = player.Resources with { Gold = 150 },
            Buildings = new WorldPlayerBuildings(
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0002"),
                    new WorldPlayerBuildingDefinitionId("G000BB0003"),
                    new WorldPlayerBuildingDefinitionId("G000BB0004"),
                    new WorldPlayerBuildingDefinitionId("G000BB0005"),
                    new WorldPlayerBuildingDefinitionId("G000BB0006"),
                    new WorldPlayerBuildingDefinitionId("G000BB0007"),
                    new WorldPlayerBuildingDefinitionId("G000BB0008"),
                    new WorldPlayerBuildingDefinitionId("G000BB0009"),
                    new WorldPlayerBuildingDefinitionId("G000BB0010"),
                    new WorldPlayerBuildingDefinitionId("G000BB0011"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0013"),
                    new WorldPlayerBuildingDefinitionId("G000BB0014"),
                    new WorldPlayerBuildingDefinitionId("G000BB0015"),
                    new WorldPlayerBuildingDefinitionId("G000BB0016"),
                    new WorldPlayerBuildingDefinitionId("G000BB0017"),
                    new WorldPlayerBuildingDefinitionId("G000BB0018"),
                    new WorldPlayerBuildingDefinitionId("G000BB0019"),
                    new WorldPlayerBuildingDefinitionId("G000BB0020"),
                    new WorldPlayerBuildingDefinitionId("G000BB0021"),
                    new WorldPlayerBuildingDefinitionId("G000BB0022"),
                    new WorldPlayerBuildingDefinitionId("G000BB0023"),
                    new WorldPlayerBuildingDefinitionId("G000BB0024"),
                    new WorldPlayerBuildingDefinitionId("G000BB0025")
                ],
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0024")
                ])
        };

        GameModel gameModel = LoadScenario(state with { Players = state.Players.SetItem(playerId, expanded) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        gameViewModel.OpenScreen(new ManagementScreenViewModel(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, screen => new BuildingTabViewModel(gameModel, gameViewModel, screen)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task CapitalBuildingsTreeSelectedTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlayerId playerId = state.TurnInfo.CurrentPlayerId;
        WorldPlayer player = state.Players[playerId];

        WorldPlayer expanded = player with
        {
            Resources = player.Resources with { Gold = 5000 },
            Buildings = new WorldPlayerBuildings(
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0002"),
                    new WorldPlayerBuildingDefinitionId("G000BB0003"),
                    new WorldPlayerBuildingDefinitionId("G000BB0004"),
                    new WorldPlayerBuildingDefinitionId("G000BB0005"),
                    new WorldPlayerBuildingDefinitionId("G000BB0006"),
                    new WorldPlayerBuildingDefinitionId("G000BB0007"),
                    new WorldPlayerBuildingDefinitionId("G000BB0008"),
                    new WorldPlayerBuildingDefinitionId("G000BB0009"),
                    new WorldPlayerBuildingDefinitionId("G000BB0010"),
                    new WorldPlayerBuildingDefinitionId("G000BB0011"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0013"),
                    new WorldPlayerBuildingDefinitionId("G000BB0014"),
                    new WorldPlayerBuildingDefinitionId("G000BB0015"),
                    new WorldPlayerBuildingDefinitionId("G000BB0016"),
                    new WorldPlayerBuildingDefinitionId("G000BB0017"),
                    new WorldPlayerBuildingDefinitionId("G000BB0018"),
                    new WorldPlayerBuildingDefinitionId("G000BB0019"),
                    new WorldPlayerBuildingDefinitionId("G000BB0020"),
                    new WorldPlayerBuildingDefinitionId("G000BB0021"),
                    new WorldPlayerBuildingDefinitionId("G000BB0022"),
                    new WorldPlayerBuildingDefinitionId("G000BB0023"),
                    new WorldPlayerBuildingDefinitionId("G000BB0024"),
                    new WorldPlayerBuildingDefinitionId("G000BB0025")
                ],
                [
                    new WorldPlayerBuildingDefinitionId("G000BB0001"),
                    new WorldPlayerBuildingDefinitionId("G000BB0002"),
                    new WorldPlayerBuildingDefinitionId("G000BB0010"),
                    new WorldPlayerBuildingDefinitionId("G000BB0012"),
                    new WorldPlayerBuildingDefinitionId("G000BB0013"),
                    new WorldPlayerBuildingDefinitionId("G000BB0023")
                ])
        };

        GameModel gameModel = LoadScenario(state with { Players = state.Players.SetItem(playerId, expanded) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, screen => new BuildingTabViewModel(gameModel, gameViewModel, screen));
        gameViewModel.OpenScreen(management);

        await SkipFramesAsync(5);

        BuildingTabViewModel tab = Assert.IsOfType<BuildingTabViewModel>(management.Tab);
        BuildingNodeViewModel shrine = tab.Graph.Nodes.First(node => node.BuildingId == new WorldPlayerBuildingDefinitionId("G000BB0003"));

        tab.SelectBuildingCommand.Execute(shrine);

        await CaptureAsync(window);

        BuildingTabView view = window.GetVisualDescendants().OfType<BuildingTabView>().First();
        Button button = view.GetVisualDescendants().OfType<Button>().First(candidate => ReferenceEquals(candidate.DataContext, shrine));
        Point center = new(button.Bounds.Width / 2.0, button.Bounds.Height / 2.0);

        window.MouseDown(Assert.NotNull(button.TranslatePoint(center, window)), MouseButton.Right);

        await SkipFramesAsync(5);

        Assert.IsOfType<DetailsViewModel>(gameViewModel.TopScreen);

        await CaptureAsync(window, "unit-details");

        window.MouseUp(Assert.NotNull(button.TranslatePoint(center, window)), MouseButton.Right);

        await SkipFramesAsync(5);

        Assert.That(gameViewModel.TopScreen, Is.Not.InstanceOf<DetailsViewModel>());

        tab.ClearSelectionCommand.Execute(null);

        await SkipFramesAsync(5);

        BuildingNodeViewModel temple = tab.Graph.Nodes.First(node => node.BuildingId == new WorldPlayerBuildingDefinitionId("G000BB0023"));
        Button templeButton = view.GetVisualDescendants().OfType<Button>().First(candidate => ReferenceEquals(candidate.DataContext, temple));
        Point templeCenter = new(templeButton.Bounds.Width / 2.0, templeButton.Bounds.Height / 2.0);

        window.MouseDown(Assert.NotNull(templeButton.TranslatePoint(templeCenter, window)), MouseButton.Right);

        await SkipFramesAsync(5);

        DetailsViewModel buildingDetails = Assert.IsOfType<DetailsViewModel>(gameViewModel.TopScreen);

        Assert.IsOfType<BuildingDetailsViewModel>(buildingDetails.Content);

        await CaptureAsync(window, "building-details");

        window.MouseUp(Assert.NotNull(templeButton.TranslatePoint(templeCenter, window)), MouseButton.Right);

        await SkipFramesAsync(5);

        tab.SelectBuildingCommand.Execute(shrine);

        await SkipFramesAsync(5);

        StackPanel unit = window.GetVisualDescendants().OfType<StackPanel>().First(candidate => candidate.DataContext is BuildingUnitViewModel);
        Point unitCenter = new(unit.Bounds.Width / 2.0, unit.Bounds.Height / 2.0);

        window.MouseDown(Assert.NotNull(unit.TranslatePoint(unitCenter, window)), MouseButton.Right);

        await SkipFramesAsync(5);

        DetailsViewModel unitDetails = Assert.IsOfType<DetailsViewModel>(gameViewModel.TopScreen);

        Assert.IsOfType<UnitDetailsViewModel>(unitDetails.Content);

        await CaptureAsync(window, "unlocked-unit-details");
    }

    [AvaloniaTest]
    public async Task SpellbookTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlayerId playerId = state.TurnInfo.CurrentPlayerId;
        WorldPlayer player = state.Players[playerId];

        WorldPlayer learned = player with
        {
            Resources = player.Resources with { LifeMana = 300 },
            Spellbook = player.Spellbook with
            {
                Acquired =
                [
                    player.Spellbook.Available[0],
                    player.Spellbook.Available[1],
                    new WorldSpellDefinitionId("g000ss0015"),
                    new WorldSpellDefinitionId("g000ss0018")
                ]
            }
        };

        GameModel gameModel = LoadScenario(state with { Players = state.Players.SetItem(playerId, learned) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldPlayerId currentPlayer = gameModel.Snapshot.WorldState.TurnInfo.CurrentPlayerId;

        await gameModel.World.DispatchCommandAsync(new WorldConstructBuildingCommand(currentPlayer, new WorldPlayerBuildingDefinitionId("g000bb0024")));

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenSpellbookCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        await CaptureAsync(window);

        SpellbookTabView view = window.GetVisualDescendants().OfType<SpellbookTabView>().First();
        ScrollViewer scrollViewer = view.GetVisualDescendants().OfType<ScrollViewer>().First();
        scrollViewer.ScrollToEnd();

        await CaptureAsync(window, "scrolled");

        scrollViewer.ScrollToHome();

        SpellbookTabViewModel spellbook = Assert.IsOfType<SpellbookTabViewModel>(screen.Tab);
        spellbook.SelectSpellCommand.Execute(spellbook.Levels[0].Spells[0]);

        await CaptureAsync(window, "known-details");

        spellbook.SelectSpellCommand.Execute(spellbook.Levels[1].Spells[4]);

        await CaptureAsync(window, "research-details");

        spellbook.SelectSpellCommand.Execute(spellbook.Levels[4].Spells[0]);

        await CaptureAsync(window, "long-price-details");
    }

    [AvaloniaTest]
    public async Task SpellbookWithoutBuildingTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenSpellbookCommand.Execute(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task QuestTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlayerId playerId = state.TurnInfo.CurrentPlayerId;
        GameModel gameModel = LoadScenario(state with
        {
            TurnInfo = state.TurnInfo with { TurnNumber = 18 },
            ScenarioState = state.ScenarioState with
            {
                Messages =
                [
                    new WorldScenarioMessage(1, new ScenarioEventId("S107EV0000"), new ScenarioTextId("S107EV0000:POPUP_TXT:0"), new ScenarioEventPortraitId("G000UU5001"), PortraitName: null, IsPortraitLeft: true, playerId, [playerId]),
                    new WorldScenarioMessage(4, new ScenarioEventId("S107EV0006"), new ScenarioTextId("S107EV0006:POPUP_TXT:0"), new ScenarioEventPortraitId("G000UU0020"), PortraitName: null, IsPortraitLeft: true, playerId, [playerId]),
                    new WorldScenarioMessage(9, new ScenarioEventId("S107EV001a"), new ScenarioTextId("S107EV001a:POPUP_TXT:0"), new ScenarioEventPortraitId("G000UU0070"), PortraitName: null, IsPortraitLeft: true, playerId, [playerId]),
                    new WorldScenarioMessage(9, new ScenarioEventId("S107EV001a"), new ScenarioTextId("S107EV001a:POPUP_TXT:1"), new ScenarioEventPortraitId("G000UU0021"), PortraitName: null, IsPortraitLeft: false, playerId, [playerId]),
                    new WorldScenarioMessage(9, new ScenarioEventId("S107EV001a"), new ScenarioTextId("S107EV001a:POPUP_TXT:2"), new ScenarioEventPortraitId("G000UU0070"), PortraitName: null, IsPortraitLeft: true, playerId, [playerId]),
                    new WorldScenarioMessage(12, new ScenarioEventId("S107EV0014"), new ScenarioTextId("S107EV0014:POPUP_TXT:0"), PortraitId: null, PortraitName: null, IsPortraitLeft: true, playerId, [playerId]),
                    new WorldScenarioMessage(17, new ScenarioEventId("S107EV0019"), new ScenarioTextId("S107EV0019:POPUP_TXT:0"), new ScenarioEventPortraitId("G000UU0020"), PortraitName: null, IsPortraitLeft: true, playerId, [playerId])
                ]
            }
        });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitForWorldAsync(window);

        world.OpenQuestCommand.Execute(null);

        await CaptureAsync(window);

        QuestTabView view = window.GetVisualDescendants().OfType<QuestTabView>().First();
        ScrollViewer scrollViewer = view.GetVisualDescendants().OfType<ScrollViewer>().First();
        scrollViewer.ScrollToHome();

        await CaptureAsync(window, "top");
    }

    [AvaloniaTest]
    public async Task DetailsCardsTest()
    {
        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition humans = gameModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = gameModel.Definitions.GetUnit(humans.Leaders[0]);
        UnitModifierDefinition boostDefinition = gameModel.Definitions.GetUnitModifier(new UnitModifierDefinitionId("g000um2015"));

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints - 40, 35, leaderDefinition.Level, [new UnitModifier(boostDefinition.Id, RemainingTurns: 3)], null, false);

        UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromWorld(leader, null, gameModel.Definitions, gameModel.Texts, gameModel.Stats);
        ItemDetailsViewModel bannerDetails = ItemDetailsViewModel.Create(
            new ItemDefinitionId("G000IG1002"),
            charges: null,
            WorldResourceSet.Empty,
            gameModel.Definitions,
            gameModel.Texts);
        ItemDetailsViewModel staffDetails = ItemDetailsViewModel.Create(
            new ItemDefinitionId("G000IG6001"),
            charges: null,
            WorldResourceSet.Empty,
            gameModel.Definitions,
            gameModel.Texts);

        StackPanel items = new()
        {
            Spacing = 40,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new ContentControl { Content = bannerDetails, ClipToBounds = false },
                new ContentControl { Content = staffDetails, ClipToBounds = false },
                new ToolTip { Content = "Ability lvl 3 required to unlock this glyph", Opacity = 1.0, HorizontalAlignment = HorizontalAlignment.Left }
            }
        };

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor),
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 48,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new ContentControl { Content = unitDetails, ClipToBounds = false, VerticalAlignment = VerticalAlignment.Center },
                    items
                }
            }
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task DetailsDamageOverTimeTest()
    {
        GameModel gameModel = LoadScenario(null);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor)
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        foreach ((string step, UnitDefinitionId definitionId) in new[]
            {
                ("poison", new UnitDefinitionId("G000UU0154")),
                ("frostbite", new UnitDefinitionId("G000UU0159")),
                ("blister", new UnitDefinitionId("G000UU0169")),
                ("paralyze", new UnitDefinitionId("G000UU5033")),
                ("none", new UnitDefinitionId("G000UU0019"))
            })
        {
            UnitDefinition definition = gameModel.Definitions.GetUnit(definitionId);
            WorldUnit unit = new(new WorldUnitId(step), definition.Id, definition.MaxHitpoints, 0, definition.Level, [], null, false);
            UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromWorld(unit, null, gameModel.Definitions, gameModel.Texts, gameModel.Stats);

            window.Content = new ContentControl
            {
                Content = unitDetails,
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            await CaptureAsync(window, step);
        }
    }

    [AvaloniaTest]
    public async Task DetailsStatReductionTest()
    {
        GameModel gameModel = LoadScenario(null);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor)
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        foreach ((string step, UnitDefinitionId definitionId) in new[]
            {
                ("reduce-damage", new UnitDefinitionId("G000UU0168")),
                ("reduce-initiative", new UnitDefinitionId("G000UU0163"))
            })
        {
            UnitDefinition definition = gameModel.Definitions.GetUnit(definitionId);
            WorldUnit unit = new(new WorldUnitId(step), definition.Id, definition.MaxHitpoints, 0, definition.Level, [], null, false);
            UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromWorld(unit, null, gameModel.Definitions, gameModel.Texts, gameModel.Stats);

            window.Content = new ContentControl
            {
                Content = unitDetails,
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            await CaptureAsync(window, step);
        }
    }

    [AvaloniaTest]
    public async Task DetailsStatReductionRussianTest()
    {
        GameLoader loader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (GameSession session, IGameTextProvider texts) = loader.LoadScenario(scenarioModId: null, "S107SC0000", customScenario: null, worldState: null, Language.Russian);
        GameModel gameModel = cleanupList.Add(new GameModel(session, texts, NullLog.Instance, SynchronousTaskScheduler.Instance));

        TextCatalogLoader.Load(Language.Russian).MakeCurrent();
        cleanupList.Add(new ActionDisposable(() => TextCatalogLoader.Load(Language.English).MakeCurrent()));

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor)
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        foreach ((string step, UnitDefinitionId definitionId) in new[]
            {
                ("reduce-damage", new UnitDefinitionId("G000UU0168")),
                ("reduce-initiative", new UnitDefinitionId("G000UU0163"))
            })
        {
            UnitDefinition definition = gameModel.Definitions.GetUnit(definitionId);
            WorldUnit unit = new(new WorldUnitId(step), definition.Id, definition.MaxHitpoints, 0, definition.Level, [], null, false);
            UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromWorld(unit, null, gameModel.Definitions, gameModel.Texts, gameModel.Stats);

            window.Content = new ContentControl
            {
                Content = unitDetails,
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            await CaptureAsync(window, step);
        }
    }

    [AvaloniaTest]
    public async Task DetailsGrantedWardsTest()
    {
        GameModel gameModel = LoadScenario(null);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor)
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        foreach ((string step, UnitDefinitionId definitionId) in new[]
            {
                ("sylph", new UnitDefinitionId("G000UU8035")),
                ("sun-dancer", new UnitDefinitionId("G000UU8034")),
                ("grovemaiden", new UnitDefinitionId("G000UU8033"))
            })
        {
            UnitDefinition definition = gameModel.Definitions.GetUnit(definitionId);
            WorldUnit unit = new(new WorldUnitId(step), definition.Id, definition.MaxHitpoints, 0, definition.Level, [], null, false);
            UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromWorld(unit, null, gameModel.Definitions, gameModel.Texts, gameModel.Stats);

            window.Content = new ContentControl
            {
                Content = unitDetails,
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            await CaptureAsync(window, step);
        }
    }

    [AvaloniaTest]
    public async Task DetailsAlternativeAttackTest()
    {
        GameModel gameModel = LoadScenario(null);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor)
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        foreach ((string step, UnitDefinitionId definitionId) in new[]
            {
                ("wolf-lord", new UnitDefinitionId("G000UU0164")),
                ("doppelganger", new UnitDefinitionId("G000UU0171"))
            })
        {
            UnitDefinition definition = gameModel.Definitions.GetUnit(definitionId);
            WorldUnit unit = new(new WorldUnitId(step), definition.Id, definition.MaxHitpoints, 0, definition.Level, [], null, false);
            UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromWorld(unit, null, gameModel.Definitions, gameModel.Texts, gameModel.Stats);

            window.Content = new ContentControl
            {
                Content = unitDetails,
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            await CaptureAsync(window, step);
        }
    }

    [AvaloniaTest]
    public async Task DetailsCriticalHitTest()
    {
        GameModel gameModel = LoadScenario(null);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor)
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        UnitDefinition definition = gameModel.Definitions.GetUnit(new UnitDefinitionId("G000UU8017"));
        WorldUnit unit = new(new WorldUnitId("savage-centaur"), definition.Id, definition.MaxHitpoints, 0, definition.Level, [], null, false);
        UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromWorld(unit, null, gameModel.Definitions, gameModel.Texts, gameModel.Stats);

        window.Content = new ContentControl
        {
            Content = unitDetails,
            ClipToBounds = false,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task DetailsUnitUpgradeBlockedTest()
    {
        GameModel gameModel = LoadScenario(null);
        UnitDefinition squireDefinition = gameModel.Definitions.GetUnit(new UnitDefinitionId("G000UU0001"));
        WorldUnit squire = new(new WorldUnitId("squire"), squireDefinition.Id, squireDefinition.MaxHitpoints, 70, squireDefinition.Level, [], null, false);
        GameSnapshot snapshot = gameModel.Snapshot;
        WorldPlayer player = snapshot.WorldState.Players[snapshot.ViewPlayerId];
        WorldPlayer owner = player with { Buildings = player.Buildings with { Acquired = [] } };
        UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromWorld(squire, owner, gameModel.Definitions, gameModel.Texts, gameModel.Stats);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor),
            Content = new ContentControl
            {
                Content = unitDetails,
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task DetailsUpgradedLeaderTest()
    {
        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition humans = gameModel.Definitions.GetRace(WorldRace.Human);
        UnitDefinition leaderDefinition = gameModel.Definitions.GetUnit(humans.Leaders[0]);

        WorldUnit leader = new(
            new WorldUnitId("leader"),
            leaderDefinition.Id,
            leaderDefinition.MaxHitpoints,
            0,
            15,
            [
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4001")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4004")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4006")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4007")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4009")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4011")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4013")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4014")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4101")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4017")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4018")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4102")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4020")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um4021")),
                UnitModifier.FromEquipment(new UnitModifierDefinitionId("g000um2101")),
                new UnitModifier(new UnitModifierDefinitionId("g000um2015"), RemainingTurns: 3)
            ],
            null,
            false);

        GameSnapshot snapshot = gameModel.Snapshot;
        WorldPlayer owner = snapshot.WorldState.Players[snapshot.ViewPlayerId];
        UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromWorld(leader, owner, gameModel.Definitions, gameModel.Texts, gameModel.Stats);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor),
            Content = new ContentControl
            {
                Content = unitDetails,
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task DetailsSpellTest()
    {
        GameModel gameModel = LoadScenario(null);
        SpellDetailsViewModel spellDetails = SpellDetailsViewModel.Create(new WorldSpellDefinitionId("G000SS0008"), gameModel.Definitions, gameModel.Texts);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor),
            Content = new ContentControl
            {
                Content = spellDetails,
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task TooltipTest()
    {
        StackPanel darkTooltips = new()
        {
            Spacing = 20,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new ToolTip { Content = "Gold", Opacity = 1.0, HorizontalAlignment = HorizontalAlignment.Left },
                new ToolTip { Content = "Ability lvl 3 required to unlock this glyph", Opacity = 1.0, HorizontalAlignment = HorizontalAlignment.Left }
            }
        };

        StackPanel panelTooltips = new()
        {
            Spacing = 20,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new ToolTip { Content = "Imperial Knight", Opacity = 1.0, HorizontalAlignment = HorizontalAlignment.Left },
                new ToolTip { Content = "Ability lvl 3 required to unlock this glyph", Opacity = 1.0, HorizontalAlignment = HorizontalAlignment.Left }
            }
        };

        Panel panel = new()
        {
            Background = new SolidColorBrush(Theme.Panel.TranslucentBackgroundColor),
            Children = { panelTooltips }
        };

        Grid.SetColumn(panel, 1);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 640,
            Height = 260,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor),
            Content = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,*"),
                Children = { darkTooltips, panel }
            }
        };

        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task PriceButtonTest()
    {
        WorldResourceSet resources = new(1000, 1000, 100, 1000, 1000, 1000);
        WorldResourceSet[] prices =
        [
            new(200, 0, 0, 0, 0, 0),
            new(0, 550, 300, 0, 0, 0),
            new(0, 550, 300, 400, 0, 0),
            new(0, 550, 300, 400, 1250, 0),
            new(1500, 550, 300, 400, 1250, 0)
        ];

        StackPanel panel = new()
        {
            Width = 304,
            Margin = new Thickness(18),
            Spacing = 14,
            HorizontalAlignment = HorizontalAlignment.Left
        };

        foreach (WorldResourceSet price in prices)
        {
            panel.Children.Add(new PriceButton
            {
                Classes = { "pill" },
                Content = "Research",
                Status = new OfferStatusViewModel(new OfferPriceViewModel(price, resources), null)
            });
        }

        Window window = new()
        {
            Width = 340,
            Height = 380,
            Background = Brushes.Black,
            Content = panel
        };

        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task AlertErrorTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, new WorldFortificationId("S107FT0000")));

        await WaitUntilAsync(() => HasStableState(window));

        gameViewModel.ShowError("The party does not have enough leadership");

        await SkipFramesAsync(5);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task AlertInfoTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        gameViewModel.OpenScreen(ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, new WorldFortificationId("S107FT0000")));

        await WaitUntilAsync(() => HasStableState(window));

        gameViewModel.ShowInfo(IconMoniker.Spellbook, "Item used", "Scroll of Healing");

        await SkipFramesAsync(5);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleHotkeyHintsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleReachAllTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Human);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[2], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(1, defenders.Units[3], BattleSide.Defender, gameModel), GridPosition.FrontBottom);
        builder.Add(MakeBattleUnit(2, defenders.Units[3], BattleSide.Defender, gameModel), GridPosition.FrontTop);
        builder.Add(MakeBattleUnit(3, defenders.Units[3], BattleSide.Defender, gameModel), GridPosition.BackCenter);

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleAutoBattleTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: true,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel screen = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(screen);

        await WaitForBattleAsync(window);

        screen.ToggleAutoBattleCommand.Execute(null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleHoverTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));

        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        BattleState state = Assert.NotNull(gameModel.Snapshot.BattleState);

        foreach ((BattleUnit unit, GridPosition position) in state.DefenderGrid.GetUnits())
        {
            if (unit.Id == new BattleUnitId(4))
            {
                viewModel.Hover(new BattleGridTile(BattleSide.Defender, position));
            }
        }

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleRenderResolutionTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.UpdateSettings(GameSettings.Create(100, 100, false, 50, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true));
        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattlePortraitsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        BattleUnit wounded = MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel);
        BattleUnit critical = MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel);
        BattleUnit dead = MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel);
        BattleUnit scratched = MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel);

        BattleUnit paralyzed = MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel);
        BattleUnit petrified = MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel);

        builder.Add(paralyzed with { StatusEffects = [new BattleParalyzeStatusEffect(RemainingTurns: 2)] });
        builder.Add(wounded with { Hitpoints = wounded.Hitpoints / 2, StatusEffects = [new BattlePoisonStatusEffect(Damage: 10, RemainingTurns: 2)] });
        builder.Add(critical with { Hitpoints = critical.Hitpoints / 5 });

        builder.Add(petrified with { StatusEffects = [new BattlePetrifyStatusEffect(RemainingTurns: 2)] });
        builder.Add(scratched with { Hitpoints = scratched.Hitpoints * 4 / 5, StatusEffects = [new BattleFrostbiteStatusEffect(Damage: 10, RemainingTurns: 2)] });
        builder.Add(dead with { Hitpoints = 0 });

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleHereticCapitalTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldState world = gameModel.Snapshot.WorldState;
        WorldCapital capital = world.Fortifications.Values.OfType<WorldCapital>().First(candidate => world.Players[candidate.OwnerId].Race == WorldRace.Heretic);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Heretic);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                capital.Footprint.TopLeft));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleAuraTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, new UnitDefinitionId("G000UU0022"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, new UnitDefinitionId("G000UU0009"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, new UnitDefinitionId("G000UU0010"), BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, new UnitDefinitionId("G000UU0099"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, new UnitDefinitionId("G000UU0096"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, new UnitDefinitionId("G000UU0098"), BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleOutcomeTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        await battle.DispatchCommandAsync(new BattleAutoResolveCommand());

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleLogTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        await battle.DispatchCommandAsync(new BattleAutoResolveCommand());

        viewModel.OpenLogCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<BattleLogPopupViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleLogEmptyTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        viewModel.OpenLogCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<BattleLogPopupViewModel>());

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleUnitDetailsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        viewModel.ShowUnitDetails(new BattleUnitId(3));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleUnitDetailsPendingUpgradeTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);
        UnitDefinition inspected = gameModel.Definitions.GetUnit(defenders.Units[0]);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(2, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(3, defenders.Units[0], BattleSide.Defender, gameModel) with { Experience = inspected.ExperienceNextLevel - 1 });

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        viewModel.ShowUnitDetails(new BattleUnitId(3));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleItemsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel), new GridPosition(0, 1));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel), new GridPosition(0, 0));
        builder.Add(MakeBattleUnit(2, defenders.Units[0], BattleSide.Defender, gameModel), new GridPosition(0, 1));
        builder.AddItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, new ItemDefinitionId("G000IG0005"), Charges: null, Used: false));
        builder.AddItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle2, new ItemDefinitionId("G000IG0006"), Charges: null, Used: false));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleDefenderItemsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Undead);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Human);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Units[0], BattleSide.Attacker, gameModel), new GridPosition(0, 1));
        builder.Add(MakeBattleUnit(1, defenders.Leaders[0], BattleSide.Defender, gameModel), new GridPosition(0, 1));
        builder.AddItem(new BattleItem(BattleSide.Defender, LeaderEquipmentSlot.Battle1, new ItemDefinitionId("G000IG0005"), Charges: null, Used: false));
        builder.AddItem(new BattleItem(BattleSide.Defender, LeaderEquipmentSlot.Battle2, new ItemDefinitionId("G000IG0006"), Charges: null, Used: false));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleTargetTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel), new GridPosition(0, 1));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel), new GridPosition(0, 0));
        builder.Add(MakeBattleUnit(2, defenders.Units[0], BattleSide.Defender, gameModel) with { Hitpoints = 40 }, new GridPosition(0, 1));
        builder.AddItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, new ItemDefinitionId("G000IG0005"), Charges: null, Used: false));
        builder.AddItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle2, new ItemDefinitionId("G000IG0006"), Charges: null, Used: false));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        viewModel.Hover(new BattleGridTile(BattleSide.Defender, new GridPosition(0, 1)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleLargeUnitsTest()
    {
        using Sandbox sb = Sandbox.Create();

        UnitDefinitionId manticore = new("g000uu6016");

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, manticore, BattleSide.Attacker, gameModel), new GridPosition(0, 0));

        builder.Add(MakeBattleUnit(1, manticore, BattleSide.Defender, gameModel), new GridPosition(0, 1));
        builder.Add(MakeBattleUnit(2, defenders.Units[0], BattleSide.Defender, gameModel), new GridPosition(0, 2));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        viewModel.Hover(new BattleGridTile(BattleSide.Attacker, new GridPosition(0, 0)));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleDeadUnitsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel) with { Hitpoints = 0 });
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel) with { Hitpoints = 0 });
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleStatusEffectsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel) with
        {
            StatusEffects =
            [
                new BattleDefendStatusEffect(),
                new BattleIncreaseDamageStatusEffect(Percent: 25, IsInfinite: false),
                new BattleFortificationStatusEffect(Armor: 15)
            ]
        });
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel) with
        {
            StatusEffects =
            [
                new BattlePoisonStatusEffect(RemainingTurns: 2, Damage: 5),
                new BattleFrostbiteStatusEffect(RemainingTurns: 3, Damage: 4),
                new BattleBlisterStatusEffect(RemainingTurns: 1, Damage: 6),
                new BattleShatterArmorStatusEffect(Armor: 20),
                new BattleReduceInitiativeStatusEffect(Percent: 50, IsInfinite: false)
            ]
        });
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel) with
        {
            StatusEffects = [new BattleRetreatStatusEffect(1)]
        });

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel) with
        {
            StatusEffects =
            [
                new BattleFrostbiteStatusEffect(RemainingTurns: 1, Damage: 3),
                new BattleShatterArmorStatusEffect(Armor: 20),
                new BattleParalyzeStatusEffect(RemainingTurns: 1)
            ]
        });
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel) with
        {
            StatusEffects = [new BattlePetrifyStatusEffect(RemainingTurns: 2)]
        });
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel) with
        {
            StatusEffects =
            [
                new BattleReduceDamageStatusEffect(Percent: 50, IsInfinite: true),
                new BattleCureStatusEffect(),
                new BattleTransformStatusEffect(BattleTransformType.LevelDrain, defenders.Units[1], RestoreLevel: 2, RemainingTurns: 3)
            ]
        });

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        await CaptureAsync(window);

        viewModel.Hover(new BattleGridTile(BattleSide.Defender, new GridPosition(0, 0)));

        await CaptureAsync(window, "target");

        viewModel.Hover(null);

        viewModel.ShowUnitDetails(new BattleUnitId(1));

        await CaptureAsync(window, "details");

        viewModel.ShowUnitDetails(new BattleUnitId(0));

        await CaptureAsync(window, "details-increase");
    }

    [AvaloniaTest]
    public async Task BattleUnitModifiersTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel) with
        {
            Modifiers =
            [
                UnitModifier.FromEquipment(new UnitModifierDefinitionId("g000um2306")),
                UnitModifier.FromEquipment(new UnitModifierDefinitionId("g000um2402")),
                UnitModifier.FromEquipment(new UnitModifierDefinitionId("g000um2111")),
                new UnitModifier(new UnitModifierDefinitionId("g000um2015"), RemainingTurns: 3),
                UnitModifier.Permanent(new UnitModifierDefinitionId("g000um2007")),
                new UnitModifier(new UnitModifierDefinitionId("g000um9002"), RemainingTurns: 2),
                UnitModifier.FromAttack(new UnitModifierDefinitionId("g000um2401"))
            ],
            WardModifiers = [new BattleUnitWardModifier(new BattleUnitId(1), new UnitModifierDefinitionId("g000um2401"), new UnitAttackSourceWard(UnitAttackSource.Air, UnitWardCategory.Once))]
        });
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel) with
        {
            Modifiers =
            [
                UnitModifier.FromEquipment(new UnitModifierDefinitionId("g000um2104")),
                new UnitModifier(new UnitModifierDefinitionId("g000um2009"), RemainingTurns: 1)
            ],
            StatusEffects = [new BattlePoisonStatusEffect(RemainingTurns: 2, Damage: 5)]
        });
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel) with
        {
            Modifiers = [UnitModifier.FromEquipment(new UnitModifierDefinitionId("g000um2104"))]
        });

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        await CaptureAsync(window);

        viewModel.ShowUnitDetails(new BattleUnitId(0));

        await CaptureAsync(window, "details");
    }

    [AvaloniaTest]
    public async Task BattleAttackTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        BattleGridTile[] tiles =
        [
            new(BattleSide.Attacker, new GridPosition(0, 0)),
            new(BattleSide.Attacker, new GridPosition(0, 1)),
            new(BattleSide.Attacker, new GridPosition(0, 2)),
            new(BattleSide.Defender, new GridPosition(0, 0)),
            new(BattleSide.Defender, new GridPosition(0, 1)),
            new(BattleSide.Defender, new GridPosition(0, 2))
        ];

        for (int attempt = 0; attempt < 6; attempt++)
        {
            foreach (BattleGridTile tile in tiles)
            {
                Task clickTask = viewModel.ClickAsync(tile);

                if (viewModel.AnimationState is not null)
                {
                    break;
                }
            }

            if (viewModel.AnimationState is not null)
            {
                break;
            }

            Task skipTask = viewModel.SkipCommand.ExecuteAsync(null);
            viewModel.CompleteAnimation(TimeSpan.Zero);
            await skipTask;
        }

        Assert.That(viewModel.AnimationState, Is.Not.Null);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleFullGridsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, new UnitDefinitionId("g000uu0070"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, new UnitDefinitionId("g000uu0071"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, new UnitDefinitionId("g000uu0073"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(3, new UnitDefinitionId("g000uu0052"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(4, new UnitDefinitionId("g000uu0062"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(5, new UnitDefinitionId("g000uu0072"), BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(6, new UnitDefinitionId("g000uu5017"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(7, new UnitDefinitionId("g000uu5113"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(8, new UnitDefinitionId("g000uu5030"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(9, new UnitDefinitionId("g000uu5018"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(10, new UnitDefinitionId("g000uu5034"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(11, new UnitDefinitionId("g000uu5031"), BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(44, 32)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleUltraWideTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, new UnitDefinitionId("g000uu0070"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, new UnitDefinitionId("g000uu0071"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, new UnitDefinitionId("g000uu0073"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(3, new UnitDefinitionId("g000uu0052"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(4, new UnitDefinitionId("g000uu0062"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(5, new UnitDefinitionId("g000uu0072"), BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(6, new UnitDefinitionId("g000uu5017"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(7, new UnitDefinitionId("g000uu5113"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(8, new UnitDefinitionId("g000uu5030"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(9, new UnitDefinitionId("g000uu5018"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(10, new UnitDefinitionId("g000uu5034"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(11, new UnitDefinitionId("g000uu5031"), BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(44, 32)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1920, 810);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleSuperUltraWideTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, new UnitDefinitionId("g000uu0070"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, new UnitDefinitionId("g000uu0071"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, new UnitDefinitionId("g000uu0073"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(3, new UnitDefinitionId("g000uu0052"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(4, new UnitDefinitionId("g000uu0062"), BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(5, new UnitDefinitionId("g000uu0072"), BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(6, new UnitDefinitionId("g000uu5017"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(7, new UnitDefinitionId("g000uu5113"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(8, new UnitDefinitionId("g000uu5030"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(9, new UnitDefinitionId("g000uu5018"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(10, new UnitDefinitionId("g000uu5034"), BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(11, new UnitDefinitionId("g000uu5031"), BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(44, 32)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, 1920, 720);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleInterleavedRowsTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, new UnitDefinitionId("g000uu0057"), BattleSide.Attacker, gameModel), GridPosition.AtFrontLine(1));

        builder.Add(MakeBattleUnit(1, new UnitDefinitionId("g000uu5258"), BattleSide.Defender, gameModel), GridPosition.AtFrontLine(2));
        builder.Add(MakeBattleUnit(2, new UnitDefinitionId("g000uu0087"), BattleSide.Defender, gameModel), GridPosition.AtFrontLine(0));
        builder.Add(MakeBattleUnit(3, new UnitDefinitionId("g000uu5262"), BattleSide.Defender, gameModel), GridPosition.AtBackLine(0));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(19, 3)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new BattleScreenViewModel(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0)));

        await WaitForBattleAsync(window);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleSummonTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);
        UnitDefinitionId summonerId = new("g000uu8012");

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, summonerId, BattleSide.Attacker, gameModel), GridPosition.FrontBottom);

        builder.Add(MakeBattleUnit(1, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(2, defenders.Units[0], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        while (battle.State.CurrentUnitId != new BattleUnitId(0))
        {
            Task skipTask = viewModel.SkipCommand.ExecuteAsync(null);
            viewModel.CompleteAnimation(TimeSpan.Zero);
            await skipTask;
        }

        viewModel.Hover(new BattleGridTile(BattleSide.Attacker, GridPosition.BackCenter));

        Assert.That(viewModel.RenderState.Placeholders, Is.Not.Empty);

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleHealTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);
        UnitDefinitionId healerId = new("g000uu0011");

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, healerId, BattleSide.Attacker, gameModel), GridPosition.BackCenter);
        builder.Add(MakeBattleUnit(1, attackers.Leaders[0], BattleSide.Attacker, gameModel) with { Hitpoints = 60 }, GridPosition.FrontCenter);
        builder.Add(MakeBattleUnit(2, attackers.Units[0], BattleSide.Attacker, gameModel) with { Hitpoints = 40 }, GridPosition.FrontTop);

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        while (battle.State.CurrentUnitId != new BattleUnitId(0))
        {
            Task skipTask = viewModel.SkipCommand.ExecuteAsync(null);
            viewModel.CompleteAnimation(TimeSpan.Zero);
            await skipTask;
        }

        viewModel.Hover(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontTop));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task BattleUnitDetailsCursorTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        UnitPortrait portrait = window.GetVisualDescendants()
            .OfType<UnitPortrait>()
            .First(control => control.DataContext is BattleGridUnitViewModel unit && unit.UnitId == new BattleUnitId(4));

        Point center = new(portrait.Bounds.Width / 2.0, portrait.Bounds.Height / 2.0);
        Point point = Assert.NotNull(portrait.TranslatePoint(center, window));

        window.MouseMove(point);
        await SkipFramesAsync(5);
        window.MouseDown(point, MouseButton.Right);
        await SkipFramesAsync(5);

        Assert.That(viewModel.InspectedUnit, Is.Not.Null);
        Assert.That(viewModel.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.CastSpell));

        window.MouseUp(point, MouseButton.Right);
    }

    [AvaloniaTest]
    public async Task BattleHotkeyAfterClickTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, attackers.Units[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(2, attackers.Units[1], BattleSide.Attacker, gameModel));

        builder.Add(MakeBattleUnit(3, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(4, defenders.Units[0], BattleSide.Defender, gameModel));
        builder.Add(MakeBattleUnit(5, defenders.Units[1], BattleSide.Defender, gameModel));

        EngineContext engine = new(new RandomProvider(0), gameModel.Definitions, gameModel.Stats, GameScenarioProvider.Empty, new GlobalVariables());

        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                engine,
                builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo()),
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: false,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        BattleScreenViewModel viewModel = new(gameModel, battle, gameViewModel, assets, NullAssetPreloader.Instance, MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true), new RandomProvider(0));
        gameViewModel.ShowScreen(viewModel);

        await WaitForBattleAsync(window);

        Button defend = window.GetVisualDescendants()
            .OfType<Button>()
            .First(button => button.Command == viewModel.DefendCommand);

        Point center = new(defend.Bounds.Width / 2.0, defend.Bounds.Height / 2.0);
        Point point = Assert.NotNull(defend.TranslatePoint(center, window));

        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        await WaitUntilAsync(() => viewModel.DefendCommand.CanExecute(null));

        Assert.That(battle.State.CurrentUnitTurn, Is.EqualTo(new BattleUnitTurn(new BattleUnitId(1), BattleUnitTurnType.Normal)));

        window.KeyPress(Key.D, RawInputModifiers.None, PhysicalKey.D, "d");
        await SkipFramesAsync(5);

        Assert.That(battle.State.CurrentUnitTurn, Is.EqualTo(new BattleUnitTurn(new BattleUnitId(0), BattleUnitTurnType.Normal)));
        Assert.That(battle.State.TurnQueue, Is.EqualTo([
            new BattleUnitTurn(new BattleUnitId(3), BattleUnitTurnType.Normal),
            new BattleUnitTurn(new BattleUnitId(4), BattleUnitTurnType.Normal),
            new BattleUnitTurn(new BattleUnitId(5), BattleUnitTurnType.Normal)
        ]));
    }

    [AvaloniaTest]
    public async Task UpdatePromptTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));
        ClientVersion clientVersion = new("0.13.0", "2d40300");
        using UpdateClient updateClient = new(clientVersion, sb.GetPath("downloads"), NullLog.Instance);

        gameViewModel.OpenScreen(new UpdatePromptViewModel(
            new UpdateInfo(
                new ClientVersion("0.14.0", null),
                new Uri("https://github.com/GalleanDev/Gallean/releases/tag/v0.14.0"),
                new Uri("https://gallean.org/go/4/0.14.0/linux-x64")),
            clientVersion,
            updateClient,
            new UpdateInstaller(sb.RootPath),
            () => { },
            NullLog.Instance));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task DetailsBattleItemsTest()
    {
        GameModel gameModel = LoadScenario(null);
        WorldRaceDefinition attackers = gameModel.Definitions.GetRace(WorldRace.Human);
        WorldRaceDefinition defenders = gameModel.Definitions.GetRace(WorldRace.Undead);

        BattleStateBuilder builder = new(gameModel.Definitions);

        builder.Add(MakeBattleUnit(0, attackers.Leaders[0], BattleSide.Attacker, gameModel));
        builder.Add(MakeBattleUnit(1, defenders.Leaders[0], BattleSide.Defender, gameModel));
        builder.AddItem(new BattleItem(BattleSide.Defender, LeaderEquipmentSlot.Battle1, new ItemDefinitionId("G000IG0005"), Charges: null, Used: false));
        builder.AddItem(new BattleItem(BattleSide.Defender, LeaderEquipmentSlot.Battle2, new ItemDefinitionId("G000IG0006"), Charges: null, Used: true));

        BattleState state = builder.Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());
        UnitDetailsViewModel unitDetails = UnitDetailsViewModel.CreateFromBattle(state, new BattleUnitId(1), null, gameModel.Definitions, gameModel.Texts, gameModel.Stats);

        Window window = new()
        {
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = BaseWidth,
            Height = BaseHeight,
            Background = new SolidColorBrush(Theme.Common.WindowBackgroundColor),
            Content = new ContentControl
            {
                Content = unitDetails,
                ClipToBounds = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        AssetScope.SetAssets(window, assets);
        RegisterWindow(window);
        window.Show();

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task ModSelectPromptTest()
    {
        using Sandbox sb = Sandbox.Create();

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));
        gameViewModel.OpenScreen(new ModSelectPromptViewModel(
            [
                new ModInfo(new ModId("alliance"), "Alliance", "0.9", "Emanuel Wall", new Dictionary<Language, string> { [Language.English] = "A saga of four quests about the last alliance of the Empire and the Mountain Clans, with new units, spells and artifacts." }.ToImmutableSortedDictionary(), [Language.English, Language.Polish]),
                new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish])
            ],
            selectedModId: new ModId("alliance"),
            Language.English,
            async _ => { }));

        await CaptureAsync(window);
    }

    [AvaloniaTest]
    public async Task WorldQuickcastTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameModel scenario = LoadScenario(null);

        WorldState state = scenario.World.State;
        WorldPlayerId playerId = state.TurnInfo.CurrentPlayerId;
        WorldPlayer player = state.Players[playerId];

        WorldPlayer learned = player with
        {
            Resources = player.Resources with { LifeMana = 600 },
            Spellbook = new WorldPlayerSpellbook(
                player.Spellbook.Available,
                [
                    new WorldSpellDefinitionId("g000ss0002"),
                    new WorldSpellDefinitionId("g000ss0004"),
                    new WorldSpellDefinitionId("g000ss0007"),
                    new WorldSpellDefinitionId("g000ss0008"),
                    new WorldSpellDefinitionId("g000ss0014")
                ])
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty
                    .Add(new WorldSpellDefinitionId("g000ss0004"), 3)
                    .Add(new WorldSpellDefinitionId("g000ss0014"), 2)
                    .Add(new WorldSpellDefinitionId("g000ss0008"), 1)
            }
        };

        GameModel gameModel = LoadScenario(state with { Players = state.Players.SetItem(playerId, learned) });

        (GameViewModel gameViewModel, GameView window) = Initialize(sb, BaseWidth, BaseHeight);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        WorldScreenView view = await WaitForWorldAsync(window);

        await CaptureAsync(window);

        Button available = view.GetVisualDescendants().OfType<Button>().First(button => button.DataContext == world.QuickcastSlots[0]);
        window.MouseMove(Assert.NotNull(available.TranslatePoint(new Point(24, 24), window)));

        Assert.That(available.IsEffectivelyEnabled, Is.True);
        Assert.That(available.IsPointerOver, Is.True);
        Assert.That(ToolTip.GetIsOpen(available), Is.True);

        await CaptureAsync(window, "available");

        Button unaffordable = view.GetVisualDescendants().OfType<Button>().First(button => button.DataContext == world.QuickcastSlots[1]);
        window.MouseMove(Assert.NotNull(unaffordable.TranslatePoint(new Point(24, 24), window)));

        Assert.That(unaffordable.IsEffectivelyEnabled, Is.False);
        Assert.That(ToolTip.GetIsOpen(unaffordable), Is.True);

        await CaptureAsync(window, "unaffordable");

        Button summon = view.GetVisualDescendants().OfType<Button>().First(button => button.DataContext == world.QuickcastSlots[2]);
        window.MouseMove(Assert.NotNull(summon.TranslatePoint(new Point(24, 24), window)));

        Assert.That(ToolTip.GetIsOpen(summon), Is.True);

        await CaptureAsync(window, "summon");

        await world.QuickcastSlots[0].CastCommand.ExecuteAsync(null);
        window.MouseMove(Assert.NotNull(view.World.TranslatePoint(new Point(683, 300), window)));

        Assert.That(world.ActionPromptText, Is.EqualTo("Select a target for the spell on the map."));

        await CaptureAsync(window, "targeting");
    }
}
