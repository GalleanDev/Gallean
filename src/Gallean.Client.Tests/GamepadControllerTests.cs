using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;
using Gallean.Engine.Contracts;
using Gallean.Engine.Tests;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;
using NUnit.Framework;
using SkiaSharp;

namespace Gallean.Client.Tests;

[NonParallelizable]
public sealed class GamepadControllerTests
{
    private IReadOnlyList<GameCampaign> campaigns = null!;
    private IGameTextProvider texts = null!;
    private IGameDefinitionProvider definitions = null!;
    private IUnitStatsProvider stats = null!;
    private CleanupList cleanupList = null!;

    private sealed class FakeGamepadStateReader : IGamepadStateReader
    {
        public GamepadSnapshot? Snapshot { get; set; }

        public int ReadCount { get; private set; }

        public GamepadSnapshot? ReadSnapshot()
        {
            ReadCount++;
            return Snapshot;
        }
    }

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        (campaigns, texts, definitions, stats) =
            new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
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

    private static GamepadSnapshot Snapshot(
        bool a = false, bool b = false, bool y = false, bool start = false,
        bool dpadUp = false, bool dpadDown = false, bool dpadLeft = false, bool dpadRight = false,
        int stickX = 0, int stickY = 0,
        bool rightShoulder = false, int rightStickX = 0, int rightStickY = 0,
        bool select = false, bool leftShoulder = false,
        bool x = false, bool leftTrigger = false,
        GamepadGlyphStyle glyphStyle = GamepadGlyphStyle.Xbox,
        bool rightTrigger = false) =>
        new(a, b, y, start, dpadUp, dpadDown, dpadLeft, dpadRight, stickX, stickY, rightShoulder, rightStickX, rightStickY, select, leftShoulder, x, leftTrigger, glyphStyle, rightTrigger);

    private (GameView Window, GameViewModel Game, FakeGamepadStateReader Reader) CreateHarness(Sandbox sb)
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new() { DataContext = gameViewModel };
        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        window.Show();

        return (window, gameViewModel, reader);
    }

    private static async Task SkipFramesAsync(int count)
    {
        Dispatcher.UIThread.RunJobs();

        for (int frame = 0; frame < count; frame++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            await Task.Delay(TimeSpan.FromMilliseconds(5));
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static async Task WaitForPollAsync(FakeGamepadStateReader reader)
    {
        int before = reader.ReadCount;
        await WaitUntilAsync(() => reader.ReadCount > before, "GamepadController did not poll the reader.");
    }

    private static async Task SelectCityWheelOptionAsync(
        CityTabView city, FakeGamepadStateReader reader, bool forParty, int index, int count)
    {
        reader.Snapshot = Snapshot(leftTrigger: !forParty, rightTrigger: forParty);
        await WaitUntilAsync(() => city.ActionWheel.IsVisible, "The city tab radial menu did not open.");
        double angle = -Math.PI / 2 + index * Math.Tau / count;
        reader.Snapshot = Snapshot(stickX: (int)(25000 * Math.Cos(angle)), stickY: (int)(25000 * Math.Sin(angle)));
        await WaitForPollAsync(reader);
        Assert.That(city.ActionWheel.IsVisible, Is.True);
    }

    private static async Task SelectPartyWheelOptionAsync(StackTabView party, FakeGamepadStateReader reader, int index, int count)
    {
        reader.Snapshot = Snapshot(rightTrigger: true);
        await WaitUntilAsync(() => party.ActionWheel.IsVisible && party.ActionWheel.OptionCount == count, "The party tab radial menu did not open.");
        double angle = -Math.PI / 2 + index * Math.Tau / count;
        reader.Snapshot = Snapshot(stickX: (int)(25000 * Math.Cos(angle)), stickY: (int)(25000 * Math.Sin(angle)));
        await WaitForPollAsync(reader);
        Assert.That(party.ActionWheel.IsVisible, Is.True);
        Assert.That(party.ActionWheel.OptionCount, Is.EqualTo(count));
    }

    private static async Task TapAsync(FakeGamepadStateReader reader, GamepadSnapshot pressed)
    {
        reader.Snapshot = pressed;
        await WaitForPollAsync(reader);
        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
    }

    private static async Task WaitUntilAsync(Func<bool> condition, string? failureMessage = null)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        while (!condition() && stopwatch.Elapsed < TimeSpan.FromSeconds(10))
        {
            await SkipFramesAsync(2);
        }

        if (failureMessage is not null)
        {
            Assert.That(condition(), Is.True, failureMessage);
        }
    }

    private ScenarioSelectScreenViewModel ShowScenarioSelect(GameViewModel gameViewModel)
    {
        ScenarioSelectScreenViewModel screen = new(
            gameViewModel,
            NullAssetPreloader.Instance,
            [new ScenarioSelectSource(null, texts, definitions, stats, campaigns, [])]);
        gameViewModel.ShowScreen(screen);

        return screen;
    }

    private RaceSelectScreenViewModel ShowRaceSelect(GameViewModel gameViewModel)
    {
        GameScenario scenario = new(
            ModId: null,
            CustomScenarioId: null,
            "S217SC0000",
            "Fardale's Web",
            null,
            "Destroy the web",
            1,
            48,
            4,
            "Strategy First",
            IsSkirmish: true,
            CanImportLeader: true,
            [
                new ScenarioRace(WorldRace.Elf, new GlobalTextId("X000TG0013")),
                new ScenarioRace(WorldRace.Human, new GlobalTextId("X000TG0000"))
            ],
            []);

        RaceSelectScreenViewModel screen = new(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, scenario);
        gameViewModel.ShowScreen(screen);

        return screen;
    }

    private ScenarioConfigurationScreenViewModel ShowScenarioConfiguration(
        GameViewModel gameViewModel,
        bool singleHumanRace = false,
        string scenarioId = "S217SC0000")
    {
        ScenarioRace[] playableRaces = singleHumanRace
            ? [new ScenarioRace(WorldRace.Elf, new GlobalTextId("X000TG0013"))]
            : [
                new ScenarioRace(WorldRace.Elf, new GlobalTextId("X000TG0013")),
                new ScenarioRace(WorldRace.Human, new GlobalTextId("X000TG0000"))
            ];

        GameScenario scenario = new(
            ModId: null,
            CustomScenarioId: null,
            scenarioId,
            "Fardale's Web",
            null,
            "Destroy the web",
            1,
            48,
            4,
            "Strategy First",
            IsSkirmish: true,
            CanImportLeader: true,
            playableRaces,
            []);

        ScenarioConfigurationScreenViewModel screen = new(gameViewModel, texts, definitions, stats, scenario, [.. playableRaces]);
        gameViewModel.ShowScreen(screen);

        return screen;
    }

    private static ComboBox FindComboBox(GameView window, object itemsSource) =>
        window.GetVisualDescendants()
            .OfType<ComboBox>()
            .First(combo => ReferenceEquals(combo.ItemsSource, itemsSource));

    [AvaloniaTest]
    public async Task MainMenu_InitialFocus_IsFirstVisibleButton()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, _) = CreateHarness(sb);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await WaitUntilAsync(() =>
        {
            MainMenuScreenView? view = window.GetVisualDescendants().OfType<MainMenuScreenView>().FirstOrDefault();
            return view is not null && window.FocusManager?.GetFocusedElement() == view.NewCampaign;
        });

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewCampaign));
        PlateChrome chrome = mainMenu.NewCampaign.GetVisualDescendants().OfType<PlateChrome>().First();
        Assert.That(chrome.Glow, Is.Not.Null);
    }

    [AvaloniaTest]
    public async Task KeyboardHints_OnlyShowWhileAltIsHeldWithGamepadConnected()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        reader.Snapshot = Snapshot();
        await SkipFramesAsync(3);

        Assert.That(GamepadScope.GetIsConnected(window), Is.True);
        Assert.That(gameViewModel.ShowHints, Is.False);

        window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
        Assert.That(gameViewModel.ShowHints, Is.True);

        window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);

        Assert.That(gameViewModel.ShowHints, Is.False);
    }

    [AvaloniaTest]
    public async Task MainMenu_DPadDown_MovesFocusToNextButton()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewCampaign));

        await TapAsync(reader, Snapshot(dpadDown: true));

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewScenario);
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewScenario));
    }

    [AvaloniaTest]
    public async Task MainMenu_DPadUp_MovesFocusToPreviousButton()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        await TapAsync(reader, Snapshot(dpadDown: true));
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewScenario);

        await TapAsync(reader, Snapshot(dpadUp: true));
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewCampaign));
    }

    [AvaloniaTest]
    public async Task MainMenu_AButton_ActivatesFocusedButton()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        int clickCount = 0;
        mainMenu.NewCampaign.Click += (_, _) => clickCount++;

        reader.Snapshot = Snapshot(a: true);

        await WaitUntilAsync(() => clickCount > 0);
        Assert.That(clickCount, Is.GreaterThan(0));
    }

    [AvaloniaTest]
    public async Task MainMenu_WhenWindowMinimized_IgnoresGamepadInput()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        window.WindowState = WindowState.Minimized;
        reader.Snapshot = Snapshot(dpadDown: true);
        await SkipFramesAsync(5);
        reader.Snapshot = Snapshot();
        await SkipFramesAsync(5);

        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewCampaign));
    }

    [AvaloniaTest]
    public async Task ScenarioSelect_InitialFocus_IsScenarioList()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, _) = CreateHarness(sb);

        ShowScenarioSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ListBox>().Any());
        ListBox list = window.GetVisualDescendants().OfType<ListBox>().First();

        await WaitUntilAsync(() =>
            window.FocusManager?.GetFocusedElement() is Visual focused &&
            (ReferenceEquals(focused, list) || list.IsVisualAncestorOf(focused)));

        Visual? focusedElement = window.FocusManager?.GetFocusedElement() as Visual;
        Assert.That(focusedElement, Is.Not.Null);
        Assert.That(ReferenceEquals(focusedElement, list) || list.IsVisualAncestorOf(focusedElement!), Is.True);
    }

    [AvaloniaTest]
    public async Task ScenarioSelect_AButton_StartsSelectedScenario()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ShowScenarioSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ScenarioSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        string focusedBefore = window.FocusManager?.GetFocusedElement()?.GetType().Name ?? "null";

        reader.Snapshot = Snapshot(a: true);

        await WaitUntilAsync(() => gameViewModel.TopScreen is RaceSelectScreenViewModel);

        Assert.That(
            gameViewModel.TopScreen,
            Is.InstanceOf<RaceSelectScreenViewModel>(),
            $"A button did not start the scenario; focused element was {focusedBefore}");
    }

    [AvaloniaTest]
    public async Task ScenarioSelect_BButton_ReturnsToMainMenu()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ShowScenarioSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ScenarioSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        reader.Snapshot = Snapshot(b: true);

        await WaitUntilAsync(() => gameViewModel.TopScreen is MainMenuScreenViewModel);
        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<MainMenuScreenViewModel>());
    }

    [AvaloniaTest]
    public async Task RaceSelect_DPadRight_CyclesPlayerTypeWithWraparound()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        RaceSelectScreenViewModel raceSelect = ShowRaceSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<RaceSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        RaceSelectItemViewModel elf = raceSelect.Races[0];
        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));

        await TapAsync(reader, Snapshot(dpadRight: true));
        await WaitUntilAsync(() => elf.PlayerType == PlayerType.Computer, "First DPadRight did not cycle Human -> Computer.");

        await TapAsync(reader, Snapshot(dpadRight: true));
        await WaitUntilAsync(() => elf.PlayerType == PlayerType.Human, "Second DPadRight did not wrap Computer -> Human.");

        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));
    }

    [AvaloniaTest]
    public async Task RaceSelect_DPadLeft_CyclesPlayerTypeBackward()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        RaceSelectScreenViewModel raceSelect = ShowRaceSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<RaceSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        RaceSelectItemViewModel elf = raceSelect.Races[0];
        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));

        await TapAsync(reader, Snapshot(dpadLeft: true));
        await WaitUntilAsync(() => elf.PlayerType == PlayerType.Computer, "First DPadLeft did not wrap Human -> Computer.");

        await TapAsync(reader, Snapshot(dpadLeft: true));
        await WaitUntilAsync(() => elf.PlayerType == PlayerType.Human, "Second DPadLeft did not cycle Computer -> Human.");

        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));
    }

    [AvaloniaTest]
    public async Task RaceSelect_DPadRight_WhenFocusLagsSelection_ChangesSelectedRace()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        RaceSelectScreenViewModel raceSelect = ShowRaceSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ListBox>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        ListBox list = window.GetVisualDescendants().OfType<ListBox>().First();
        list.SelectedIndex = 1;
        await SkipFramesAsync(2);

        RaceSelectItemViewModel elf = raceSelect.Races[0];
        RaceSelectItemViewModel human = raceSelect.Races[1];
        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));
        Assert.That(human.PlayerType, Is.EqualTo(PlayerType.Computer));

        await TapAsync(reader, Snapshot(dpadRight: true));
        await WaitUntilAsync(() => human.PlayerType == PlayerType.Human, "DPadRight did not cycle selected race.");

        Assert.That(human.PlayerType, Is.EqualTo(PlayerType.Human));
        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));
    }

    [AvaloniaTest]
    public async Task RaceSelect_ComboBoxDropdown_RemainsOpenWithGamepadControllerRunning()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ShowRaceSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ComboBox>().Any());
        ComboBox combo = window.GetVisualDescendants().OfType<ComboBox>().First();
        combo.Focus();
        combo.IsDropDownOpen = true;

        reader.Snapshot = Snapshot();
        await SkipFramesAsync(10);

        Assert.That(combo.IsDropDownOpen, Is.True);
    }

    [AvaloniaTest]
    public async Task RaceSelect_AButton_OpensScenarioConfiguration()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ShowRaceSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<RaceSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        reader.Snapshot = Snapshot(a: true);

        await WaitUntilAsync(() => gameViewModel.TopScreen is ScenarioConfigurationScreenViewModel);
        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ScenarioConfigurationScreenViewModel>());
    }

    [AvaloniaTest]
    public async Task RaceSelect_BButton_ReturnsToScenarioSelect()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ShowScenarioSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ScenarioSelectScreenView>().Any());

        ScenarioSelectScreenViewModel scenarioSelect = (ScenarioSelectScreenViewModel)gameViewModel.TopScreen!;
        scenarioSelect.StartCommand.Execute(null);

        await WaitUntilAsync(() => gameViewModel.TopScreen is RaceSelectScreenViewModel);
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<RaceSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        reader.Snapshot = Snapshot(b: true);

        await WaitUntilAsync(() => gameViewModel.TopScreen is ScenarioSelectScreenViewModel);
        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ScenarioSelectScreenViewModel>());
    }

    [AvaloniaTest]
    public async Task ScenarioConfiguration_DPadRight_CyclesPortraitWithWraparound()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ScenarioConfigurationScreenViewModel configuration = ShowScenarioConfiguration(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<Button>().Any(b => b.Classes.Contains("portrait")));
        Button portrait = window.GetVisualDescendants()
            .OfType<Button>()
            .First(b => b.Classes.Contains("portrait"));
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == portrait);
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(portrait));

        Assert.That(configuration.LordFaceVariant, Is.EqualTo(0));

        await TapAsync(reader, Snapshot(dpadRight: true));
        await WaitUntilAsync(() => configuration.LordFaceVariant == 1, "DPadRight did not advance portrait.");

        await TapAsync(reader, Snapshot(dpadLeft: true));
        await WaitUntilAsync(() => configuration.LordFaceVariant == 0, "DPadLeft did not step back portrait.");

        await TapAsync(reader, Snapshot(dpadLeft: true));
        await WaitUntilAsync(() => configuration.LordFaceVariant == 3, "DPadLeft did not wrap portrait to last variant.");

        Assert.That(configuration.LordFaceVariant, Is.EqualTo(3));
    }

    [AvaloniaTest]
    public async Task ScenarioConfiguration_DPadRight_CyclesLordCategory()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ScenarioConfigurationScreenViewModel configuration = ShowScenarioConfiguration(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ComboBox>().Any(c => ReferenceEquals(c.ItemsSource, configuration.LordCategories)));

        ComboBox lordCombo = FindComboBox(window, configuration.LordCategories);
        lordCombo.Focus();
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == lordCombo);

        Assert.That(configuration.SelectedLordCategory, Is.EqualTo(LordCategory.Warrior));

        await TapAsync(reader, Snapshot(dpadRight: true));
        await WaitUntilAsync(() => configuration.SelectedLordCategory == LordCategory.Mage, "DPadRight did not advance lord category.");

        await TapAsync(reader, Snapshot(dpadLeft: true));
        await WaitUntilAsync(() => configuration.SelectedLordCategory == LordCategory.Warrior, "DPadLeft did not restore lord category.");

        Assert.That(configuration.SelectedLordCategory, Is.EqualTo(LordCategory.Warrior));
    }

    [AvaloniaTest]
    public async Task ScenarioConfiguration_DPadRight_CyclesDifficultyWithWraparound()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ScenarioConfigurationScreenViewModel configuration = ShowScenarioConfiguration(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ComboBox>().Any(c => ReferenceEquals(c.ItemsSource, configuration.Difficulties)));

        ComboBox difficultyCombo = FindComboBox(window, configuration.Difficulties);
        difficultyCombo.Focus();
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == difficultyCombo);

        Assert.That(configuration.SelectedDifficulty, Is.EqualTo(WorldDifficulty.Average));

        for (int press = 0; press < 3; press++)
        {
            await TapAsync(reader, Snapshot(dpadRight: true));
        }

        await WaitUntilAsync(() => configuration.SelectedDifficulty == WorldDifficulty.Easy);
        Assert.That(configuration.SelectedDifficulty, Is.EqualTo(WorldDifficulty.Easy));
    }

    [AvaloniaTest]
    public async Task ScenarioConfiguration_YButton_OpensLeaderImport()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ShowScenarioConfiguration(gameViewModel, singleHumanRace: true);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ScenarioConfigurationScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        await TapAsync(reader, Snapshot(y: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is LeaderImportScreenViewModel);
        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<LeaderImportScreenViewModel>());

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        await TapAsync(reader, Snapshot(b: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ScenarioConfigurationScreenViewModel);
        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ScenarioConfigurationScreenViewModel>());
    }

    [AvaloniaTest]
    public async Task ScenarioConfiguration_AButton_AdvancesToNextPlayer()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ScenarioConfigurationScreenViewModel configuration = ShowScenarioConfiguration(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ComboBox>().Any(c => ReferenceEquals(c.ItemsSource, configuration.Difficulties)));
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        Assert.That(configuration.IsLastPlayer, Is.False);

        ComboBox difficultyCombo = FindComboBox(window, configuration.Difficulties);
        difficultyCombo.Focus();
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == difficultyCombo);

        await TapAsync(reader, Snapshot(a: true));

        await WaitUntilAsync(() => gameViewModel.TopScreen is ScenarioConfigurationScreenViewModel { IsLastPlayer: true });
        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ScenarioConfigurationScreenViewModel>());
    }

    [AvaloniaTest]
    public async Task ScenarioConfiguration_AButton_StartsGameForLastPlayer()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ScenarioConfigurationScreenViewModel configuration = ShowScenarioConfiguration(
            gameViewModel, singleHumanRace: true, scenarioId: "S000SC0000");

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ComboBox>().Any(c => ReferenceEquals(c.ItemsSource, configuration.Difficulties)));

        ComboBox difficultyCombo = FindComboBox(window, configuration.Difficulties);
        difficultyCombo.Focus();
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == difficultyCombo);

        reader.Snapshot = Snapshot(a: true);
        await SkipFramesAsync(2);

        await WaitUntilAsync(() => gameViewModel.TopScreen is ErrorScreenViewModel);
        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ErrorScreenViewModel>());
    }

    [AvaloniaTest]
    public async Task RaceSelect_DPadUp_DoesNotFocusScenarioListBehind()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        ShowScenarioSelect(gameViewModel);

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is ListBoxItem);
        await SkipFramesAsync(10);

        ScenarioSelectScreenViewModel scenarioSelect = (ScenarioSelectScreenViewModel)gameViewModel.TopScreen!;
        scenarioSelect.StartCommand.Execute(null);

        await WaitUntilAsync(() => gameViewModel.TopScreen is RaceSelectScreenViewModel);
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<RaceSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is ListBoxItem);
        await SkipFramesAsync(10);

        RaceSelectScreenView raceView = window.GetVisualDescendants().OfType<RaceSelectScreenView>().First();
        ComboBox playerType = raceView.GetVisualDescendants().OfType<ComboBox>().First();
        playerType.Focus();
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == playerType);

        await TapAsync(reader, Snapshot(dpadUp: true));
        await SkipFramesAsync(5);

        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(playerType));
    }

    private async Task<(GameView Window, GameViewModel Game, WorldScreenViewModel World, WorldScreenView View, FakeGamepadStateReader Reader)> CreateWorldHarnessAsync(
        Sandbox sb,
        bool includeCapital = false,
        bool adjacentStacks = false,
        bool withCity = false)
    {
        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        string[] mapRows = Enumerable.Repeat(new string('.', 24), 24).ToArray();
        WorldMap map = TestHelpers.BuildMap(mapRows);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10,
            leadership: 6);
        WorldStack alpha = TestHelpers.SimpleStack(
            new WorldStackId("Alpha"),
            player.Id,
            new WorldPosition(12, 12),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader1"), leader),
            movementPoints: 10);
        WorldStack exhausted = TestHelpers.SimpleStack(
            new WorldStackId("Exhausted"),
            player.Id,
            adjacentStacks ? new WorldPosition(13, 12) : new WorldPosition(14, 12),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 0);
        WorldStack bravo = TestHelpers.SimpleStack(
            new WorldStackId("Bravo"),
            player.Id,
            new WorldPosition(16, 12),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader3"), leader),
            movementPoints: 10);

        TestWorldEngineBuilder worldBuilder = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(alpha)
            .WithStack(exhausted)
            .WithStack(bravo)
            .WithSubrace(TestHelpers.NeutralSubrace);

        if (includeCapital)
        {
            WorldCapital capital = TestHelpers.SimpleCapital(
                new WorldFortificationId("Capital"),
                player.Id,
                new WorldPosition(4, 4),
                UnitGrid<WorldUnit>.Empty);
            worldBuilder.WithCapital(capital);
        }

        if (withCity)
        {
            WorldCityDefinition cityLevel1 = TestHelpers.SimpleCityDefinition(
                new WorldCityDefinitionId(WorldRace.Human, 1),
                new WorldResourceSet(100, 0, 0, 0, 0, 0));
            worldBuilder.WithDefinition(cityLevel1);
            worldBuilder.WithCity(TestHelpers.SimpleCity(
                new WorldFortificationId("City"),
                cityLevel1,
                player.Id,
                new WorldPosition(10, 10),
                UnitGrid<WorldUnit>.Empty));
        }

        (GameSession session, _) = worldBuilder.BuildSession();
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<WorldScreenView>().Any(), "WorldScreenView did not attach.");
        WorldScreenView worldView = window.GetVisualDescendants().OfType<WorldScreenView>().First();

        await WaitUntilAsync(() => worldView.SnapshotWorker?.Current is not null, "WorldScreenSnapshotWorker did not produce an initial snapshot.");
        world.CompleteGameStart();
        await SkipFramesAsync(4);

        return (window, gameViewModel, world, worldView, reader);
    }

    [AvaloniaTest]
    public async Task World_RightStick_PansMapCamera()
    {
        using Sandbox sb = Sandbox.Create();
        (_, _, _, WorldScreenView worldView, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        Point initialCenter = worldView.Camera.Center;

        reader.Snapshot = Snapshot(rightStickX: 30000, rightStickY: 20000);
        await WaitUntilAsync(
            () => worldView.Camera.Center.X > initialCenter.X + 20 && worldView.Camera.Center.Y > initialCenter.Y + 20,
            "Right stick did not pan the world camera.");

        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);
        Point stoppedTarget = worldView.Camera.Target;
        await SkipFramesAsync(5);

        Assert.That(worldView.Camera.Target.X, Is.EqualTo(stoppedTarget.X).Within(0.01));
        Assert.That(worldView.Camera.Target.Y, Is.EqualTo(stoppedTarget.Y).Within(0.01));
    }

    [AvaloniaTest]
    public async Task World_LeftStick_MovesVirtualCursorAndUpdatesMapHover()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, _, WorldScreenViewModel world, _, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        Assert.That(CursorScope.GetVirtualPosition(window), Is.Null);

        Point center = new(window.ClientSize.Width / 2.0, window.ClientSize.Height / 2.0);
        reader.Snapshot = Snapshot(stickX: 32767, stickY: 16000);

        await WaitUntilAsync(() =>
        {
            Point? pos = CursorScope.GetVirtualPosition(window);
            return pos is not null && pos.Value.X > center.X + 20 && pos.Value.Y > center.Y + 5;
        }, "Left stick did not move the virtual cursor.");

        await WaitUntilAsync(() => world.RenderRequest.Cursor.HoverTile is not null, "Moving the virtual cursor did not update world hover tile.");

        Point? finalPosition = CursorScope.GetVirtualPosition(window);
        Assert.That(finalPosition, Is.Not.Null);
        Assert.That(finalPosition!.Value.X, Is.GreaterThan(center.X));
        Assert.That(finalPosition.Value.Y, Is.GreaterThan(center.Y));
    }

    [AvaloniaTest]
    public async Task World_RightShoulder_SelectsFirstAvailableAndCyclesActiveHeroes()
    {
        using Sandbox sb = Sandbox.Create();
        (_, _, WorldScreenViewModel world, _, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        Assert.That(world.StackItems.All(item => !item.IsSelected), Is.True);

        await TapAsync(reader, Snapshot(rightShoulder: true));
        await WaitUntilAsync(() => world.StackItems.First(i => i.StackId == new WorldStackId("Alpha")).IsSelected, "R1 did not select the first available hero.");

        await TapAsync(reader, Snapshot(rightShoulder: true));
        await WaitUntilAsync(() => world.StackItems.First(i => i.StackId == new WorldStackId("Bravo")).IsSelected, "R1 did not switch to the next active hero.");

        await TapAsync(reader, Snapshot(rightShoulder: true));
        await WaitUntilAsync(() => world.StackItems.First(i => i.StackId == new WorldStackId("Alpha")).IsSelected, "R1 did not wrap back to the first active hero.");

        await TapAsync(reader, Snapshot(leftShoulder: true));
        await WaitUntilAsync(() => world.StackItems.First(i => i.StackId == new WorldStackId("Bravo")).IsSelected, "L1 did not select the previous active hero.");
    }

    [AvaloniaTest]
    public async Task World_AButton_ClicksMapToSelectHeroAndBuildMovePath()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, _, WorldScreenViewModel world, WorldScreenView worldView, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        WorldPosition alphaTile = new(12, 12);
        worldView.Camera.LookAt(WorldTransform.ToWorldPoint(alphaTile));
        await SkipFramesAsync(2);

        Assert.That(world.StackItems.All(item => !item.IsSelected), Is.True);

        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => world.StackItems.First(i => i.StackId == new WorldStackId("Alpha")).IsSelected, "A button did not select the hero under the cursor.");

        reader.Snapshot = Snapshot(stickX: 32767);
        await WaitUntilAsync(() => world.RenderRequest.Cursor.HoverTile is { } hovered && hovered != alphaTile, "Left stick did not move cursor to a neighboring tile.");
        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);

        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => world.RenderRequest.Cursor.Path is not null, "A button did not set a move path on the clicked tile.");
        Assert.That(world.StackItems.First(i => i.StackId == new WorldStackId("Alpha")).IsFinished, Is.False);
    }

    [AvaloniaTest]
    public async Task World_AButton_ClicksHudButtonAndDeactivatesVirtualCursor()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, WorldScreenViewModel world, WorldScreenView worldView, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        Button menuButton = worldView.GetVisualDescendants()
            .OfType<Button>()
            .First(button => button.Command == world.OpenGameMenuCommand);
        Point? buttonCenter = menuButton.TranslatePoint(new Point(menuButton.Bounds.Width / 2.0, menuButton.Bounds.Height / 2.0), window);
        Assert.That(buttonCenter, Is.Not.Null);

        window.MouseMove(buttonCenter!.Value);
        await SkipFramesAsync(2);

        await TapAsync(reader, Snapshot(a: true));

        await WaitUntilAsync(() => gameViewModel.TopScreen is GameMenuViewModel, "A button did not click the pause menu HUD button.");
        await WaitUntilAsync(() => CursorScope.GetVirtualPosition(window) is null, "Virtual cursor did not hide after leaving the world screen.");
    }

    [AvaloniaTest]
    public async Task World_RealMouseMove_HidesVirtualCursor()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, _, _, _, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        reader.Snapshot = Snapshot(stickX: 25000);
        await WaitUntilAsync(() => CursorScope.GetVirtualPosition(window) is not null, "Left stick did not activate the virtual cursor.");
        window.MouseMove(new Point(200, 200));
        await SkipFramesAsync(2);

        Assert.That(CursorScope.GetVirtualPosition(window), Is.Null);
        Assert.That(GamepadScope.GetIsGamepadInput(window), Is.False);

        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        reader.Snapshot = Snapshot(stickX: 25000);
        await WaitUntilAsync(() => CursorScope.GetVirtualPosition(window) is not null, "Moving the stick again did not restore its virtual cursor.");
    }

    [AvaloniaTest]
    public async Task World_HoldingAAcrossTransition_DoesNotTriggerPhantomClick()
    {
        using Sandbox sb = Sandbox.Create();
        (_, GameViewModel gameViewModel, WorldScreenViewModel world, WorldScreenView worldView, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        WorldPosition alphaTile = new(12, 12);
        worldView.Camera.LookAt(WorldTransform.ToWorldPoint(alphaTile));
        await SkipFramesAsync(2);

        ExitPromptViewModel prompt = new(gameViewModel);
        gameViewModel.OpenScreen(prompt);
        await SkipFramesAsync(2);

        reader.Snapshot = Snapshot(a: true);
        await WaitForPollAsync(reader);

        gameViewModel.CloseScreen(prompt);
        await WaitUntilAsync(() => ReferenceEquals(gameViewModel.TopScreen, world));
        await WaitForPollAsync(reader);
        await SkipFramesAsync(4);

        Assert.That(world.StackItems.All(item => !item.IsSelected), Is.True, "Holding A across a screen transition should not click the map.");

        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        await TapAsync(reader, Snapshot(a: true));

        await WaitUntilAsync(() => world.StackItems.First(i => i.StackId == new WorldStackId("Alpha")).IsSelected, "Fresh A press after release did not click the map.");
    }

    [AvaloniaTest]
    public async Task World_Select_WithConfirmEnabled_OpensPromptAndConfirmEndsTurn()
    {
        using Sandbox sb = Sandbox.Create();
        (_, GameViewModel gameViewModel, WorldScreenViewModel world, _, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        Assert.That(gameViewModel.Settings.ConfirmEndTurn, Is.True);
        int initialTurn = world.RenderRequest.State.TurnInfo.TurnNumber;

        await TapAsync(reader, Snapshot(select: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ConfirmPromptViewModel, "Select did not open the end turn confirmation prompt.");
        Assert.That(world.RenderRequest.State.TurnInfo.TurnNumber, Is.EqualTo(initialTurn));

        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));

        await WaitUntilAsync(() => ReferenceEquals(gameViewModel.TopScreen, world), "Confirming the prompt did not return to the world screen.");
        await WaitUntilAsync(() => world.RenderRequest.State.TurnInfo.TurnNumber == initialTurn + 1, "Confirming the prompt did not end the turn.");
    }

    [AvaloniaTest]
    public async Task World_Select_WithConfirmEnabled_CancelKeepsCurrentTurn()
    {
        using Sandbox sb = Sandbox.Create();
        (_, GameViewModel gameViewModel, WorldScreenViewModel world, _, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        int initialTurn = world.RenderRequest.State.TurnInfo.TurnNumber;

        await TapAsync(reader, Snapshot(select: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ConfirmPromptViewModel, "Select did not open the end turn confirmation prompt.");

        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(b: true));

        await WaitUntilAsync(() => ReferenceEquals(gameViewModel.TopScreen, world), "Canceling the prompt did not return to the world screen.");
        await SkipFramesAsync(4);
        Assert.That(world.RenderRequest.State.TurnInfo.TurnNumber, Is.EqualTo(initialTurn));
    }

    [AvaloniaTest]
    public async Task World_Select_WithConfirmDisabled_EndsTurnImmediately()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, WorldScreenViewModel world, WorldScreenView worldView, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb);

        Button endTurn = worldView.FindControl<Button>("EndTurnButton")!;
        Assert.That(endTurn.IsEffectivelyVisible, Is.True);

        gameViewModel.UpdateSettings(gameViewModel.Settings with { ConfirmEndTurn = false });
        int initialTurn = world.RenderRequest.State.TurnInfo.TurnNumber;

        await TapAsync(reader, Snapshot(select: true));

        await WaitUntilAsync(() => world.RenderRequest.State.TurnInfo.TurnNumber == initialTurn + 1, "Select did not end the turn immediately when confirmation is disabled.");
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(endTurn.IsEffectivelyVisible, Is.False);

        window.MouseMove(new Point(300, 300));
        Assert.That(endTurn.IsEffectivelyVisible, Is.True);
    }

    [AvaloniaTest]
    public async Task City_Shoulders_SwitchCitiesForwardAndBackwardWithWraparound()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, WorldScreenViewModel world, _, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb, includeCapital: true, withCity: true);

        world.OpenCapitalCommand.Execute(null);
        await WaitUntilAsync(() => gameViewModel.TopScreen is ManagementScreenViewModel, "Capital screen did not open.");
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ManagementScreenView>().Any(), "ManagementScreenView did not attach.");
        await SkipFramesAsync(2);

        WorldFortificationId capitalId = ((ManagementScreenViewModel)gameViewModel.TopScreen!).FortificationId!.Value;

        // The fortification screen has a single tab, so the shoulders cycle the player's cities.
        await TapAsync(reader, Snapshot(rightShoulder: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ManagementScreenViewModel { FortificationId: var id } && id != capitalId, "R1 did not move to the next city.");
        ManagementScreenViewModel city = (ManagementScreenViewModel)gameViewModel.TopScreen!;
        Assert.That(city.SelectedTab, Is.InstanceOf<CityTabViewModel>());
        await TapAsync(reader, Snapshot(rightShoulder: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ManagementScreenViewModel { FortificationId: var id } && id == capitalId && !ReferenceEquals(gameViewModel.TopScreen, city), "R1 did not wrap around to the capital.");

        await TapAsync(reader, Snapshot(leftShoulder: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ManagementScreenViewModel { FortificationId: var id } && id == city.FortificationId, "L1 did not return to the city.");

        await TapAsync(reader, Snapshot(leftShoulder: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ManagementScreenViewModel { FortificationId: var id } && id == capitalId, "L1 did not wrap around to the capital.");
    }

    [AvaloniaTest]
    public async Task CityTab_PartyWheel_ExecutesActionsOnTheFocusedUnit()
    {
        using Sandbox sb = Sandbox.Create();

        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayerBuildingDefinition temple = new(
            Id: new WorldPlayerBuildingDefinitionId("temple"),
            NameTextId: new GlobalTextId("Temple"),
            DescriptionTextId: new GlobalTextId("Temple description"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Heal,
            UnitBranch: null,
            IsSideshow: false,
            Level: 1,
            Cost: WorldResourceSet.Empty,
            UnitIds: []);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([temple.Id], [temple.Id]),
            Spellbook = new WorldPlayerSpellbook([], [])
        };

        UnitDefinition leaderDef = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 5);
        UnitDefinition soldierDef = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 40, damage: 10) with
        {
            HealCost = new WorldResourceSet(1, 0, 0, 0, 0, 0),
            ReviveCost = new WorldResourceSet(50, 0, 0, 0, 0, 0)
        };
        UnitDefinition knightDef = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 200, initiative: 50, damage: 20);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDef.Id, 100, 0, leaderDef.Level, [], null, false);
        WorldUnit woundedSoldier = new(new WorldUnitId("wounded"), soldierDef.Id, 30, 0, soldierDef.Level, [], null, false);
        WorldUnit deadSoldier = new(new WorldUnitId("dead"), soldierDef.Id, 0, 0, soldierDef.Level, [], null, false);

        IGameDefinitionProvider stackDefs = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDef)
            .AddUnit(soldierDef)
            .AddUnit(knightDef)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(deadSoldier, GridPosition.FrontCenter, false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            capital.Entrance,
            TestHelpers.StackUnitGrid(
                stackDefs,
                [
                    (leader, GridPosition.FrontBottom),
                    (woundedSoldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(temple)
            .WithDefinition(leaderDef)
            .WithDefinition(soldierDef)
            .WithDefinition(knightDef)
            .WithUnitUpgrade(new UnitUpgradeDefinition(soldierDef.Id, knightDef.Id, RequiredBuildingId: null))
            .WithCapital(capital)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<CityTabView>().Any(), "CityTabView did not attach.");
        CityTabView cityView = window.GetVisualDescendants().OfType<CityTabView>().First();

        reader.Snapshot = Snapshot(glyphStyle: GamepadGlyphStyle.PlayStation);
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        Assert.That(GamepadScope.GetIsConnected(window), Is.True);
        Assert.That(GamepadScope.GetGlyphStyle(window), Is.EqualTo(GamepadGlyphStyle.PlayStation));

        Button woundedSlotButton = cityView.GetVisualDescendants()
            .OfType<Button>()
            .First(button => button.DataContext is UnitGridSlotViewModel slot && slot.UnitId == woundedSoldier.Id);
        Button deadSlotButton = cityView.GetVisualDescendants()
            .OfType<Button>()
            .First(button => button.DataContext is UnitGridSlotViewModel slot && slot.UnitId == deadSoldier.Id);

        woundedSlotButton.Focus();
        await SkipFramesAsync(2);

        await SelectCityWheelOptionAsync(cityView, reader, forParty: true, index: 1, count: 4);
        Assert.That(cityView.HealButton.IsEffectivelyVisible, Is.False);
        await TapAsync(reader, Snapshot(a: true));
        Assert.That(cityView.ActionWheel.IsVisible, Is.True, "Resurrect should be disabled for a living unit.");
        await TapAsync(reader, Snapshot(b: true));
        Assert.That(cityView.ActionWheel.IsVisible, Is.False);
        Assert.That(gameViewModel.TopScreen, Is.SameAs(management));

        await SelectCityWheelOptionAsync(cityView, reader, forParty: true, index: 0, count: 4);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => session.World.State.Stacks[stack.Id].Units.GetUnits()
            .First(u => u.Unit.Id == woundedSoldier.Id).Unit.Hitpoints == 100, "R2 wheel did not heal the wounded unit.");

        await SelectCityWheelOptionAsync(cityView, reader, forParty: true, index: 3, count: 4);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ConfirmPromptViewModel, "R2 wheel did not open Lock unit type prompt.");
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => ReferenceEquals(gameViewModel.TopScreen, management), "Confirming Lock prompt did not return to city.");
        await WaitUntilAsync(() => session.World.State.Stacks[stack.Id].Units.GetUnits()
            .First(u => u.Unit.Id == woundedSoldier.Id).Unit.IsTypeLocked, "Unit type was not locked.");

        deadSlotButton.Focus();
        await SkipFramesAsync(2);
        await SelectCityWheelOptionAsync(cityView, reader, forParty: true, index: 1, count: 4);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => session.World.State.Fortifications[capital.Id].Garrison.GetUnits()
            .First(u => u.Unit.Id == deadSoldier.Id).Unit.Hitpoints > 0, "R2 wheel did not resurrect the dead unit.");

        await SelectCityWheelOptionAsync(cityView, reader, forParty: true, index: 2, count: 4);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ConfirmPromptViewModel, "R2 wheel did not open Dismiss prompt.");
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => ReferenceEquals(gameViewModel.TopScreen, management), "Confirming Dismiss prompt did not return to city.");
        await WaitUntilAsync(() => !session.World.State.Fortifications[capital.Id].Garrison.GetUnits()
            .Any(u => u.Unit.Id == deadSoldier.Id), "R2 wheel did not dismiss the unit.");
    }

    [AvaloniaTest]
    public void GamepadIconPack_AllButtonsResolveForXboxAndPlayStation()
    {
        GamepadButton[] buttons =
        [
            GamepadButton.A,
            GamepadButton.B,
            GamepadButton.X,
            GamepadButton.Y,
            GamepadButton.LeftShoulder,
            GamepadButton.RightShoulder,
            GamepadButton.LeftTrigger,
            GamepadButton.RightTrigger,
            GamepadButton.Select,
            GamepadButton.Start,
            GamepadButton.DpadLeft,
            GamepadButton.DpadRight
        ];

        foreach (GamepadGlyphStyle style in Enum.GetValues<GamepadGlyphStyle>())
        {
            foreach (GamepadButton button in buttons)
            {
                IconMoniker moniker = GamepadHint.ResolveMoniker(button, style);
                Assert.That(moniker, Is.Not.EqualTo(IconMoniker.Unknown));

                IconGeometry geometry = Icons.Get(moniker);
                Assert.That(geometry.Layers, Is.Not.Empty);
                Assert.That(geometry.ViewBox, Is.GreaterThan(0));
            }
        }

        Assert.That(GamepadHint.ResolveMoniker(GamepadButton.A, GamepadGlyphStyle.PlayStation), Is.EqualTo(IconMoniker.GamepadCross));
        Assert.That(GamepadHint.ResolveMoniker(GamepadButton.A, GamepadGlyphStyle.Xbox), Is.EqualTo(IconMoniker.GamepadA));
        Assert.That(GamepadHint.ResolveMoniker(GamepadButton.LeftTrigger, GamepadGlyphStyle.PlayStation), Is.EqualTo(IconMoniker.GamepadL2));
        Assert.That(GamepadHint.ResolveMoniker(GamepadButton.LeftTrigger, GamepadGlyphStyle.Xbox), Is.EqualTo(IconMoniker.GamepadLT));
    }

    [AvaloniaTest]
    public async Task CityTab_SelectMoveSwapUnits_EnforcesLeaderAndGuardianBoundaries()
    {
        using Sandbox sb = Sandbox.Create();

        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDef = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 5);
        UnitDefinition soldierDef = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 40, damage: 10);
        UnitDefinition guardianDef = TestHelpers.SimpleUnitDefinition("guardian", maxHitpoints: 900, initiative: 90, damage: 250) with
        {
            Category = UnitCategory.Guardian
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDef.Id, 100, 0, 1, [], null, false);
        WorldUnit soldierA = new(new WorldUnitId("soldierA"), soldierDef.Id, 100, 0, 1, [], null, false);
        WorldUnit soldierB = new(new WorldUnitId("soldierB"), soldierDef.Id, 100, 0, 1, [], null, false);
        WorldUnit guardian = new(new WorldUnitId("guardian"), guardianDef.Id, 900, 0, 1, [], null, false);

        IGameDefinitionProvider defs = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDef)
            .AddUnit(soldierDef)
            .AddUnit(guardianDef)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(guardian, GridPosition.FrontCenter, false)
                .Place(soldierB, GridPosition.BackCenter, false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            capital.Entrance,
            TestHelpers.StackUnitGrid(
                defs,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldierA, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDef)
            .WithDefinition(soldierDef)
            .WithDefinition(guardianDef)
            .WithCapital(capital)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<CityTabView>().Any(), "CityTabView did not attach.");
        CityTabView cityView = window.GetVisualDescendants().OfType<CityTabView>().First();
        CityTabViewModel cityTab = (CityTabViewModel)management.Tabs[0];

        Button FindSlotButton(UnitGridViewModel grid, GridPosition position) =>
            cityView.GetVisualDescendants()
                .OfType<Button>()
                .First(button => button.DataContext is UnitGridSlotViewModel slot &&
                                 ReferenceEquals(slot.Grid, grid) &&
                                 slot.Position == position);

        FindSlotButton(cityTab.StackGrid, GridPosition.FrontCenter).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => cityTab.StackGrid.Slots.First(s => s.Position == GridPosition.FrontCenter).IsSelected, "A did not select soldierA.");

        await TapAsync(reader, Snapshot(b: true));
        await WaitUntilAsync(() => cityTab.StackGrid.Slots.All(s => !s.IsSelected), "B did not clear unit selection.");
        Assert.That(gameViewModel.TopScreen, Is.SameAs(management), "B should clear selection before closing the city screen.");
        Assert.That(
            (window.FocusManager?.GetFocusedElement() as Button)?.DataContext,
            Is.InstanceOf<UnitGridSlotViewModel>().With.Property(nameof(UnitGridSlotViewModel.UnitId)).EqualTo(soldierA.Id),
            "Focus should stay on soldierA after clearing selection.");

        FindSlotButton(cityTab.StackGrid, GridPosition.FrontCenter).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => cityTab.StackGrid.Slots.First(s => s.Position == GridPosition.FrontCenter).IsSelected);

        FindSlotButton(cityTab.StackGrid, GridPosition.BackTop).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => session.World.State.Stacks[stack.Id].Units[GridPosition.BackTop]?.Id == soldierA.Id, "Selected unit did not move to empty party slot.");
        Assert.That(session.World.State.Stacks[stack.Id].Units[GridPosition.FrontCenter], Is.Null);
        await WaitUntilAsync(
            () => (window.FocusManager?.GetFocusedElement() as Button)?.DataContext is UnitGridSlotViewModel focusedSlot &&
                  ReferenceEquals(focusedSlot.Grid, cityTab.StackGrid) &&
                  focusedSlot.Position == GridPosition.BackTop &&
                  focusedSlot.UnitId == soldierA.Id,
            "Focus did not remain on the moved unit after moving and clearing selection.");

        FindSlotButton(cityTab.StackGrid, GridPosition.BackTop).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => cityTab.StackGrid.Slots.First(s => s.Position == GridPosition.BackTop).IsSelected);

        FindSlotButton(cityTab.GarrisonGrid, GridPosition.BackCenter).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => session.World.State.Fortifications[capital.Id].Garrison[GridPosition.BackCenter]?.Id == soldierA.Id &&
                  session.World.State.Stacks[stack.Id].Units[GridPosition.BackTop]?.Id == soldierB.Id,
            "Selecting occupied target slot did not swap units across party and garrison.");

        FindSlotButton(cityTab.StackGrid, GridPosition.BackTop).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => cityTab.StackGrid.Slots.First(s => s.Position == GridPosition.BackTop).IsSelected);

        FindSlotButton(cityTab.GarrisonGrid, GridPosition.FrontTop).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => session.World.State.Fortifications[capital.Id].Garrison[GridPosition.FrontTop]?.Id == soldierB.Id, "Selected unit did not transfer to empty garrison slot.");
        Assert.That(gameViewModel.TopScreen, Is.SameAs(management));

        FindSlotButton(cityTab.StackGrid, GridPosition.FrontBottom).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => cityTab.StackGrid.Slots.First(s => s.Position == GridPosition.FrontBottom).IsSelected);
        Assert.That(cityTab.GarrisonGrid.Slots.All(s => !s.IsHighlighted), Is.True, "Garrison slots must not be highlighted for a party leader.");

        FindSlotButton(cityTab.GarrisonGrid, GridPosition.BackTop).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await SkipFramesAsync(3);
        Assert.That(session.World.State.Stacks[stack.Id].Units[GridPosition.FrontBottom]?.Id, Is.EqualTo(leader.Id), "Leader must not move to garrison.");

        FindSlotButton(cityTab.StackGrid, GridPosition.FrontTop).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => session.World.State.Stacks[stack.Id].Units[GridPosition.FrontTop]?.Id == leader.Id, "Leader did not reposition within party.");

        FindSlotButton(cityTab.GarrisonGrid, GridPosition.FrontCenter).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => cityTab.GarrisonGrid.Slots.First(s => s.Position == GridPosition.FrontCenter).IsSelected);
        Assert.That(cityTab.StackGrid.Slots.All(s => !s.IsHighlighted), Is.True, "Party slots must not be highlighted for a city guardian.");

        FindSlotButton(cityTab.StackGrid, GridPosition.BackBottom).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await SkipFramesAsync(3);
        Assert.That(session.World.State.Fortifications[capital.Id].Garrison[GridPosition.FrontCenter]?.Id, Is.EqualTo(guardian.Id), "Guardian must not move to party.");

        FindSlotButton(cityTab.GarrisonGrid, GridPosition.BackBottom).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => session.World.State.Fortifications[capital.Id].Garrison[GridPosition.BackBottom]?.Id == guardian.Id, "Guardian did not reposition within garrison.");
        await WaitUntilAsync(
            () => (window.FocusManager?.GetFocusedElement() as Button)?.DataContext is UnitGridSlotViewModel focusedSlot &&
                  ReferenceEquals(focusedSlot.Grid, cityTab.GarrisonGrid) &&
                  focusedSlot.Position == GridPosition.BackBottom &&
                  focusedSlot.UnitId == guardian.Id,
            "Focus did not stay on guardian after repositioning.");

        cityView.DismissButton.Focus();
        await SkipFramesAsync(2);
        Assert.That(cityView.HealButton.IsEnabled, Is.False);
        Assert.That(cityView.ResurrectButton.IsEnabled, Is.False);
        Assert.That(cityView.DismissButton.IsEnabled, Is.True);
        Assert.That(cityView.LockTypeButton.IsEnabled, Is.False);
    }

    [AvaloniaTest]
    public async Task CityTab_ActionCommands_FocusFirstValidTargetUnit()
    {
        using Sandbox sb = Sandbox.Create();

        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayerBuildingDefinition temple = new(
            Id: new WorldPlayerBuildingDefinitionId("temple"),
            NameTextId: new GlobalTextId("Temple"),
            DescriptionTextId: new GlobalTextId("Temple description"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Heal,
            UnitBranch: null,
            IsSideshow: false,
            Level: 1,
            Cost: WorldResourceSet.Empty,
            UnitIds: []);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([temple.Id], [temple.Id]),
            Spellbook = new WorldPlayerSpellbook([], [])
        };

        UnitDefinition leaderDef = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 5);
        UnitDefinition soldierDef = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 40, damage: 10) with
        {
            HealCost = new WorldResourceSet(1, 0, 0, 0, 0, 0),
            ReviveCost = new WorldResourceSet(50, 0, 0, 0, 0, 0)
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDef.Id, 100, 0, 1, [], null, false);
        WorldUnit woundedSoldier = new(new WorldUnitId("wounded"), soldierDef.Id, 30, 0, 1, [], null, false);
        WorldUnit deadSoldier = new(new WorldUnitId("dead"), soldierDef.Id, 0, 0, 1, [], null, false);

        IGameDefinitionProvider defs = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDef)
            .AddUnit(soldierDef)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(deadSoldier, GridPosition.FrontCenter, false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            capital.Entrance,
            TestHelpers.StackUnitGrid(
                defs,
                [
                    (leader, GridPosition.FrontBottom),
                    (woundedSoldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(temple)
            .WithDefinition(leaderDef)
            .WithDefinition(soldierDef)
            .WithCapital(capital)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<CityTabView>().Any(), "CityTabView did not attach.");
        CityTabView cityView = window.GetVisualDescendants().OfType<CityTabView>().First();

        cityView.HealButton.Focus();
        await SkipFramesAsync(2);
        Assert.That(cityView.HealButton.IsEnabled, Is.True);
        Assert.That(cityView.ResurrectButton.IsEnabled, Is.True);
        Assert.That(cityView.LockTypeButton.IsEnabled, Is.False);

        cityView.HealButton.Command!.Execute(null);
        await WaitUntilAsync(
            () => (window.FocusManager?.GetFocusedElement() as Button)?.DataContext is UnitGridSlotViewModel focused &&
                  focused.UnitId == woundedSoldier.Id,
            "Heal command did not focus the first healable unit.");

        ((CityTabViewModel)management.SelectedTab!).CancelTargetingCommand.Execute(null);
        await SkipFramesAsync(2);

        cityView.ResurrectButton.Command!.Execute(null);
        await WaitUntilAsync(
            () => (window.FocusManager?.GetFocusedElement() as Button)?.DataContext is UnitGridSlotViewModel focused &&
                  focused.UnitId == deadSoldier.Id,
            "Resurrect command did not focus the first dead unit.");
    }

    [AvaloniaTest]
    public async Task CityTab_PartyAndCityWheels_WorkEndToEnd()
    {
        using Sandbox sb = Sandbox.Create();

        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDef = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDef = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 40, damage: 10);
        ItemDefinition potionDef = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("Potion"),
            new GlobalTextId("Potion desc"),
            ItemCategory.PotionHeal,
            new WorldResourceSet(10, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(25),
            AnimationUnitId: null);

        WorldItem stackItem = new(new WorldItemId("stackPotion"), potionDef.Id, Charges: null);
        WorldItem cityItem = new(new WorldItemId("cityPotion"), potionDef.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDef.Id, 100, 0, 1, [], null, false);
        WorldUnit garrisonSoldier = new(new WorldUnitId("garrisonSoldier"), soldierDef.Id, 100, 0, 1, [], null, false);

        IGameDefinitionProvider defs = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDef)
            .AddUnit(soldierDef)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(garrisonSoldier, GridPosition.FrontCenter, false)
                .Build()) with
        {
            Inventory = new WorldInventory([cityItem])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            capital.Entrance,
            TestHelpers.StackUnitGrid(defs, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20) with
        {
            Inventory = new WorldInventory([stackItem])
        };

        TestWorldEngineBuilder builder = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDef)
            .WithDefinition(soldierDef)
            .WithDefinition(potionDef)
            .WithCapital(capital)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace);
        foreach (WorldRaceDefinition race in TestGameDefinitionProvider.CreateDefaultRaces())
        {
            builder = builder.WithRace(race.Race == WorldRace.Human
                ? race with { Leaders = [leaderDef.Id], MaleLeaderNameCount = 1, FemaleLeaderNameCount = 1 }
                : race);
        }

        (GameSession session, _) = builder.BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<CityTabView>().Any(), "CityTabView did not attach.");
        CityTabView cityView = window.GetVisualDescendants().OfType<CityTabView>().First();

        await SelectCityWheelOptionAsync(cityView, reader, forParty: false, index: 3, count: 4);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => session.World.State.Fortifications[capital.Id].Inventory.Items.IsEmpty &&
                  session.World.State.Stacks[stack.Id].Inventory.Items.Length == 2,
            "L2 wheel did not transfer all inventory from city to party.");

        await SelectCityWheelOptionAsync(cityView, reader, forParty: false, index: 2, count: 4);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => session.World.State.Stacks[stack.Id].Inventory.Items.IsEmpty &&
                  session.World.State.Fortifications[capital.Id].Inventory.Items.Length == 2,
            "L2 wheel did not transfer all inventory from party to city.");

        await SelectCityWheelOptionAsync(cityView, reader, forParty: false, index: 1, count: 4);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => session.World.State.Stacks[stack.Id].Position != capital.Entrance,
            "L2 wheel did not exit the party from the city.");

        ManagementScreenViewModel managementWithoutLeader = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(managementWithoutLeader);
        await WaitUntilAsync(() => window.GetTopScreenRoot()?.GetVisualDescendants().OfType<CityTabView>().Any() == true,
            "CityTabView did not reattach.");
        CityTabView emptyCity = window.GetTopScreenRoot()!.GetVisualDescendants().OfType<CityTabView>().First();

        Button hireButton = emptyCity.GetVisualDescendants().OfType<Button>()
            .First(button => button.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "Hire leader"));
        Assert.That(hireButton.IsEffectivelyVisible, Is.True);

        GamepadHint hireHint = hireButton.GetVisualDescendants().OfType<GamepadHint>().First();
        reader.Snapshot = null;
        await WaitForPollAsync(reader);
        Assert.That(hireHint.DesiredSize, Is.EqualTo(default(Size)), "Gamepad hint must hide when the mouse or keyboard is used.");

        reader.Snapshot = Snapshot(stickX: 25000);
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);
        Assert.That(hireHint.DesiredSize, Is.EqualTo(new Size(16, 16)), "Gamepad hint must show while the gamepad is used.");

        // The longest translation must still fit inside the fixed blankslate slot on one line.
        hireButton.GetVisualDescendants().OfType<TextBlock>().First(text => text.Text == "Hire leader").Text = "Нанять предводителя";
        Dispatcher.UIThread.RunJobs();
        Assert.That(hireButton.Bounds.Width, Is.LessThanOrEqualTo(200), "Hire button must fit the blankslate slot.");
        Assert.That(hireButton.Bounds.Height, Is.EqualTo(28), "Hire button must stay on one line.");
        Assert.That(hireHint.DesiredSize, Is.EqualTo(new Size(16, 16)));

        await TapAsync(reader, Snapshot(x: true));
        await WaitUntilAsync(
            () => emptyCity.ActionWheel.IsVisible && emptyCity.ActionWheel.OptionCount == 1,
            "Square did not open the leader hire wheel.");
        await TapAsync(reader, Snapshot(b: true));
        await WaitUntilAsync(() => !emptyCity.ActionWheel.IsVisible, "B did not close the leader hire wheel.");

        await SelectCityWheelOptionAsync(emptyCity, reader, forParty: false, index: 1, count: 2);

        // "Hire leader" replaces the city wheel with the leader purchase offers; picking an
        // offer asks for confirmation, confirming it hires the leader.
        int leaderOffers = new LeaderPurchaseViewModel(gameModel, gameViewModel, capital.Id).Options.Count;
        Assert.That(leaderOffers, Is.GreaterThan(0));
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => emptyCity.ActionWheel.IsVisible && emptyCity.ActionWheel.OptionCount == leaderOffers,
            "Leader hire did not open the leader purchase wheel.");
        Assert.That(gameViewModel.TopScreen, Is.SameAs(managementWithoutLeader), "Hire leader bought a leader before an offer was picked.");

        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ConfirmPromptViewModel, "Leader offer did not open the purchase confirmation prompt.");
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => session.World.State.Stacks.Values.Any(hired => hired.Position == capital.Entrance),
            "Leader purchase did not hire a leader.");
    }

    [AvaloniaTest]
    public async Task PartyTab_ShowsOnePartyGridForAnExistingLeader()
    {
        using Sandbox sb = Sandbox.Create();
        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDef = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack party = TestHelpers.SimpleStack(
            new WorldStackId("Party"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader1"), leaderDef),
            movementPoints: 10);

        TestWorldEngineBuilder builder = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDef)
            .WithCapital(capital)
            .WithStack(party)
            .WithSubrace(TestHelpers.NeutralSubrace);
        foreach (WorldRaceDefinition race in TestGameDefinitionProvider.CreateDefaultRaces())
        {
            builder = builder.WithRace(race.Race == WorldRace.Human
                ? race with { Leaders = [leaderDef.Id], MaleLeaderNameCount = 1, FemaleLeaderNameCount = 1 }
                : race);
        }

        (GameSession session, _) = builder.BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, party.Id);
        gameViewModel.ShowScreen(management);

        StackTabViewModel partyTab = (StackTabViewModel)management.SelectedTab;
        await WaitUntilAsync(() => window.GetTopScreenRoot()?.GetVisualDescendants()
            .OfType<StackTabView>().Any(view => view.IsEffectivelyVisible) == true);

        StackTabView partyView = window.GetTopScreenRoot()!.GetVisualDescendants().OfType<StackTabView>()
            .Single(view => view.IsEffectivelyVisible);
        await WaitUntilAsync(() => partyView.GetVisualDescendants().OfType<Button>()
            .Any(button => button.IsEffectivelyVisible && button.DataContext is UnitGridSlotViewModel { UnitId: not null }));
        Assert.That(partyView.GetVisualDescendants().OfType<ItemsControl>().Count(control =>
            control.IsEffectivelyVisible && ReferenceEquals(control.ItemsSource, partyTab.UnitGrid.Slots)), Is.EqualTo(1));
        Assert.That(partyView.GetVisualDescendants().OfType<LeaderBlankslateView>(), Is.Empty);
    }

    [AvaloniaTest]
    public async Task PartyTab_MoveUnitAndUnitWheel_DismissesAndLocks()
    {
        using Sandbox sb = Sandbox.Create();
        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition leaderDef = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 5);
        UnitDefinition soldierDef = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 40, damage: 10);
        UnitDefinition knightDef = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 200, initiative: 50, damage: 20);
        WorldUnit leader = new(new WorldUnitId("leader"), leaderDef.Id, 100, 0, leaderDef.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDef.Id, 100, 0, soldierDef.Level, [], null, false);
        IGameDefinitionProvider defs = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDef)
            .AddUnit(soldierDef)
            .AddUnit(knightDef)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            capital.Entrance,
            TestHelpers.StackUnitGrid(defs, [(leader, GridPosition.FrontBottom), (soldier, GridPosition.FrontCenter)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDef)
            .WithDefinition(soldierDef)
            .WithDefinition(knightDef)
            .WithUnitUpgrade(new UnitUpgradeDefinition(soldierDef.Id, knightDef.Id, RequiredBuildingId: null))
            .WithCapital(capital)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id);
        gameViewModel.ShowScreen(management);

        StackTabViewModel partyTab = (StackTabViewModel)management.SelectedTab;
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<StackTabView>().Any(view => view.IsEffectivelyVisible), "StackTabView did not attach.");
        await SkipFramesAsync(2);

        StackTabView partyView = window.GetVisualDescendants().OfType<StackTabView>().First(view => view.IsEffectivelyVisible);
        Button FindSlotButton(GridPosition position) =>
            partyView.GetVisualDescendants()
                .OfType<Button>()
                .First(button => button.DataContext is UnitGridSlotViewModel slot && slot.Position == position);

        Assert.That(partyView.DismissButton.IsEffectivelyVisible, Is.True);
        Assert.That(partyView.LockTypeButton.IsEffectivelyVisible, Is.True);

        FindSlotButton(GridPosition.FrontCenter).Focus();
        await SkipFramesAsync(2);
        reader.Snapshot = Snapshot(y: true);
        await WaitForPollAsync(reader);
        await WaitUntilAsync(
            () => gameViewModel.TopScreen is DetailsViewModel { Content: UnitDetailsViewModel },
            "Triangle did not show the unit description.");
        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        await WaitUntilAsync(
            () => ReferenceEquals(gameViewModel.TopScreen, management),
            "Releasing Triangle did not hide the unit description.");
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.SameAs(FindSlotButton(GridPosition.FrontCenter)));

        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => partyTab.UnitGrid.Slots.First(slot => slot.Position == GridPosition.FrontCenter).IsSelected,
            "A did not select the party unit.");
        Assert.That(partyView.DismissButton.IsEffectivelyVisible, Is.False, "Dismiss stays on screen for the gamepad after it moved to R2.");
        Assert.That(partyView.LockTypeButton.IsEffectivelyVisible, Is.False, "Lock unit type stays on screen for the gamepad after it moved to R2.");
        Assert.That(partyView.SpellItemsButton.IsEffectivelyVisible, Is.True, "Scrolls and staffs is not in the radial menu and must stay visible.");
        Assert.That(partyTab.UnitGrid.Slots.First(slot => slot.Position == GridPosition.BackTop).IsHighlighted, Is.True);

        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => partyTab.UnitGrid.Slots.All(slot => !slot.IsSelected),
            "A on the selected unit did not clear the selection.");

        FindSlotButton(GridPosition.FrontCenter).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => partyTab.UnitGrid.Slots.First(slot => slot.Position == GridPosition.FrontCenter).IsSelected);

        await TapAsync(reader, Snapshot(b: true));
        await WaitUntilAsync(() => partyTab.UnitGrid.Slots.All(slot => !slot.IsSelected), "B did not clear the party unit selection.");
        Assert.That(gameViewModel.TopScreen, Is.SameAs(management));

        FindSlotButton(GridPosition.FrontCenter).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        FindSlotButton(GridPosition.BackTop).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => session.World.State.Stacks[stack.Id].Units[GridPosition.BackTop]?.Id == soldier.Id,
            "Selected unit did not move to the empty party slot.");
        Assert.That(session.World.State.Stacks[stack.Id].Units[GridPosition.FrontCenter], Is.Null);
        Assert.That(partyTab.UnitGrid.Slots.All(slot => !slot.IsSelected), Is.True);

        reader.Snapshot = Snapshot(leftTrigger: true);
        await WaitForPollAsync(reader);
        Assert.That(partyView.ActionWheel.IsVisible, Is.False, "L2 must not open a wheel on the party tab.");
        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);

        FindSlotButton(GridPosition.BackTop).Focus();
        await SkipFramesAsync(2);
        await SelectPartyWheelOptionAsync(partyView, reader, index: 1, count: 2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ConfirmPromptViewModel, "R2 wheel did not open Lock unit type prompt.");
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => ReferenceEquals(gameViewModel.TopScreen, management), "Confirming Lock prompt did not return to the party tab.");
        await WaitUntilAsync(
            () => session.World.State.Stacks[stack.Id].Units.GetUnits().First(unit => unit.Unit.Id == soldier.Id).Unit.IsTypeLocked,
            "Unit type was not locked.");

        FindSlotButton(GridPosition.BackTop).Focus();
        await SkipFramesAsync(2);
        await SelectPartyWheelOptionAsync(partyView, reader, index: 0, count: 2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ConfirmPromptViewModel, "R2 wheel did not open Dismiss prompt.");
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => ReferenceEquals(gameViewModel.TopScreen, management), "Confirming Dismiss prompt did not return to the party tab.");
        await WaitUntilAsync(
            () => !session.World.State.Stacks[stack.Id].Units.GetUnits().Any(unit => unit.Unit.Id == soldier.Id),
            "R2 wheel did not dismiss the unit.");
        Assert.That(session.World.State.Stacks[stack.Id].Units.GetUnits().Any(unit => unit.Unit.Id == leader.Id), Is.True);
    }

    [AvaloniaTest]
    public async Task PartyTab_GamepadInventory_SelectsPotionOrArtifactThenAppliesIt()
    {
        using Sandbox sb = Sandbox.Create();
        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition leaderDef = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 5) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse
            };
        UnitDefinition soldierDef = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 40, damage: 10);
        UnitModifierDefinition weaponModifier = TestHelpers.SimpleModifier("weapon-mod") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(20, 0, 0) }
        };
        ItemDefinition potion = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("potion"),
            new GlobalTextId("desc"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);
        ItemDefinition secondPotionDefinition = potion with
        {
            Id = new ItemDefinitionId("potion2"),
            NameTextId = new GlobalTextId("potion2")
        };
        ItemDefinition weapon = new(
            new ItemDefinitionId("weapon"),
            new GlobalTextId("weapon"),
            new GlobalTextId("desc"),
            ItemCategory.Weapon,
            WorldResourceSet.Empty,
            EquipmentModifierId: weaponModifier.Id,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
        WorldItem firstPotion = new(new WorldItemId("Potion1"), potion.Id, Charges: null);
        WorldItem secondPotion = new(new WorldItemId("Potion2"), secondPotionDefinition.Id, Charges: null);
        WorldItem weaponItem = new(new WorldItemId("Weapon"), weapon.Id, Charges: null);
        WorldUnit leader = new(new WorldUnitId("leader"), leaderDef.Id, 100, 0, leaderDef.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDef.Id, 30, 0, soldierDef.Level, [], null, false);
        IGameDefinitionProvider defs = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDef)
            .AddUnit(soldierDef)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(8, 8),
            TestHelpers.StackUnitGrid(defs, [(leader, GridPosition.FrontBottom), (soldier, GridPosition.FrontCenter)]),
            movementPoints: 20) with
        {
            Inventory = new WorldInventory([firstPotion, secondPotion, weaponItem])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Mage))
            .WithPlayer(player)
            .WithDefinition(leaderDef)
            .WithDefinition(soldierDef)
            .WithDefinition(weaponModifier)
            .WithDefinition(potion)
            .WithDefinition(secondPotionDefinition)
            .WithDefinition(weapon)
            .WithCapital(capital)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForStack(gameModel, gameViewModel, stack.Id);
        gameViewModel.ShowScreen(management);

        StackTabViewModel partyTab = (StackTabViewModel)management.SelectedTab;
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<StackTabView>().Any(view => view.IsEffectivelyVisible), "StackTabView did not attach.");
        await SkipFramesAsync(2);

        StackTabView partyView = window.GetVisualDescendants().OfType<StackTabView>().First(view => view.IsEffectivelyVisible);
        Button FindItemButton(WorldItemId id) =>
            partyView.GetVisualDescendants()
                .OfType<Button>()
                .First(button => button.IsEffectivelyVisible && button.DataContext is InventoryItemViewModel item && item.ItemId == id);
        Button FindSlotButton(GridPosition position) =>
            partyView.GetVisualDescendants()
                .OfType<Button>()
                .First(button => button.DataContext is UnitGridSlotViewModel slot && slot.Position == position);
        Button FindEquipmentButton(LeaderEquipmentSlot slot) =>
            partyView.GetVisualDescendants()
                .OfType<Button>()
                .First(button => button.DataContext is LeaderEquipmentSlotViewModel equipment && equipment.Slot == slot);

        await WaitUntilAsync(
            () => partyView.GetVisualDescendants().OfType<Button>()
                .Any(button => button.IsEffectivelyVisible && button.DataContext is InventoryItemViewModel { ItemId: var id } && id == firstPotion.Id),
            "The potion button did not appear.");

        InventoryViewModel inventory = partyTab.InventoryTransfer.Inventory;
        Assert.That(inventory.Filter, Is.EqualTo(InventoryFilterType.All));

        await TapAsync(reader, Snapshot(rightShoulder: true));
        await WaitUntilAsync(() => inventory.Filter == InventoryFilterType.Artifact, "R1 did not show artifacts.");
        Assert.That(inventory.Items.Select(item => item.ItemId), Is.EqualTo(new[] { weaponItem.Id }));

        await TapAsync(reader, Snapshot(rightShoulder: true));
        await WaitUntilAsync(() => inventory.Filter == InventoryFilterType.Potion, "R1 did not show potions.");
        Assert.That(inventory.Items.Select(item => item.ItemId), Is.EquivalentTo(new[] { firstPotion.Id, secondPotion.Id }));

        await TapAsync(reader, Snapshot(rightShoulder: true));
        await WaitUntilAsync(() => inventory.Filter == InventoryFilterType.All, "R1 did not wrap back to all items.");

        await TapAsync(reader, Snapshot(leftShoulder: true));
        await WaitUntilAsync(() => inventory.Filter == InventoryFilterType.Potion, "L1 did not show potions.");

        await TapAsync(reader, Snapshot(leftShoulder: true));
        await WaitUntilAsync(() => inventory.Filter == InventoryFilterType.Artifact, "L1 did not show artifacts.");

        await TapAsync(reader, Snapshot(leftShoulder: true));
        await WaitUntilAsync(() => inventory.Filter == InventoryFilterType.All, "L1 did not wrap back to all items.");

        Button potionButton = FindItemButton(firstPotion.Id);
        Assert.That(potionButton.Focus(NavigationMethod.Directional), Is.True, "Potion button did not take focus.");
        await SkipFramesAsync(2);
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.SameAs(potionButton), "Focus left the potion button before Cross.");
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => partyTab.TargetedItemId == firstPotion.Id, "Cross did not select the potion.");
        await WaitUntilAsync(
            () => window.FocusManager?.GetFocusedElement() == FindSlotButton(GridPosition.FrontCenter),
            "Selecting a potion did not focus a unit that can take it.");
        Assert.That(partyTab.GiftItemId, Is.EqualTo(firstPotion.Id));
        Assert.That(partyTab.InventoryTransfer.Inventory.Items.Single(item => item.ItemId == firstPotion.Id).IsSelected, Is.True);
        Assert.That(partyTab.InventoryTransfer.Inventory.Items.Single(item => item.ItemId == weaponItem.Id).IsSelected, Is.False);
        Assert.That(partyTab.UnitGrid.Slots.First(slot => slot.Position == GridPosition.FrontCenter).IsHighlighted, Is.True);
        Assert.That(partyTab.UnitGrid.Slots.First(slot => slot.Position == GridPosition.FrontBottom).IsHighlighted, Is.False);
        Assert.That(partyTab.Equipment.Slots.First(slot => slot.Slot == LeaderEquipmentSlot.Battle1).IsHighlighted, Is.True);
        Assert.That(partyTab.Equipment.Slots.First(slot => slot.Slot == LeaderEquipmentSlot.Battle2).IsHighlighted, Is.True);
        Assert.That(partyTab.Equipment.Slots.First(slot => slot.Slot == LeaderEquipmentSlot.Artifact1).IsHighlighted, Is.False);
        Assert.That(partyTab.TargetingPromptText, Does.Contain("potion"));

        Button soldierButton = FindSlotButton(GridPosition.FrontCenter);
        Button leaderButton = FindSlotButton(GridPosition.FrontBottom);
        Button battleSlot = FindEquipmentButton(LeaderEquipmentSlot.Battle2);
        foreach (GamepadSnapshot direction in new[]
        {
            Snapshot(dpadUp: true),
            Snapshot(dpadDown: true),
            Snapshot(dpadLeft: true),
            Snapshot(dpadRight: true)
        })
        {
            soldierButton.Focus(NavigationMethod.Directional);
            await SkipFramesAsync(1);
            await TapAsync(reader, direction);
            IInputElement? focused = window.FocusManager?.GetFocusedElement();
            Assert.That(focused, Is.Not.SameAs(leaderButton), "Item cursor moved onto a unit that cannot take the potion.");
            Assert.That(
                focused == soldierButton ||
                focused == FindEquipmentButton(LeaderEquipmentSlot.Battle1) ||
                focused == battleSlot,
                Is.True,
                "Item cursor left the cells that can take the potion.");
        }

        soldierButton.Focus(NavigationMethod.Directional);
        await SkipFramesAsync(1);
        await TapAsync(reader, Snapshot(dpadLeft: true));
        Assert.That(
            window.FocusManager?.GetFocusedElement() == FindEquipmentButton(LeaderEquipmentSlot.Battle1) ||
            window.FocusManager?.GetFocusedElement() == battleSlot,
            Is.True,
            "Left from the wounded unit did not move to a leader battle slot.");

        FindItemButton(firstPotion.Id).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => partyTab.TargetedItemId is null && partyTab.GiftItemId is null, "Cross on the selected potion did not clear it.");

        FindItemButton(firstPotion.Id).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => partyTab.GiftItemId == firstPotion.Id);
        await TapAsync(reader, Snapshot(b: true));
        await WaitUntilAsync(() => partyTab.TargetedItemId is null && partyTab.GiftItemId is null, "B did not clear the selected potion.");
        Assert.That(gameViewModel.TopScreen, Is.SameAs(management));

        FindItemButton(firstPotion.Id).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => partyTab.GiftItemId == firstPotion.Id);
        FindEquipmentButton(LeaderEquipmentSlot.Battle1).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => session.World.State.Stacks[stack.Id].Equipment[LeaderEquipmentSlot.Battle1]?.Id == firstPotion.Id,
            "Cross on a battle slot did not hand the potion to the leader.");
        Assert.That(partyTab.TargetedItemId, Is.Null);
        Assert.That(partyTab.GiftItemId, Is.Null);
        Assert.That(session.World.State.Stacks[stack.Id].Units[GridPosition.FrontCenter]!.Hitpoints, Is.LessThan(35));

        FindItemButton(secondPotion.Id).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => partyTab.TargetedItemId == secondPotion.Id);
        FindSlotButton(GridPosition.FrontBottom).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        Assert.That(partyTab.TargetedItemId, Is.EqualTo(secondPotion.Id), "Cross on a unit that cannot take the potion cleared the selection.");
        Assert.That(session.World.State.Stacks[stack.Id].Units[GridPosition.FrontBottom]!.Hitpoints, Is.EqualTo(100));

        FindSlotButton(GridPosition.FrontCenter).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => session.World.State.Stacks[stack.Id].Units[GridPosition.FrontCenter]!.Hitpoints == 35,
            "Cross on the wounded soldier did not apply the potion.");
        Assert.That(partyTab.TargetedItemId, Is.Null);
        Assert.That(partyTab.GiftItemId, Is.Null);

        FindItemButton(weaponItem.Id).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => partyTab.GiftItemId == weaponItem.Id, "Cross did not select the weapon.");
        await WaitUntilAsync(
            () => window.FocusManager?.GetFocusedElement() == FindEquipmentButton(LeaderEquipmentSlot.Artifact1),
            "Selecting a weapon did not focus an artifact slot.");
        Assert.That(partyTab.TargetedItemId, Is.Null);
        Assert.That(partyTab.UnitGrid.Slots.All(slot => !slot.IsHighlighted), Is.True);
        Assert.That(partyTab.Equipment.Slots.First(slot => slot.Slot == LeaderEquipmentSlot.Artifact1).IsHighlighted, Is.True);
        Assert.That(partyTab.Equipment.Slots.First(slot => slot.Slot == LeaderEquipmentSlot.Artifact2).IsHighlighted, Is.True);
        Assert.That(partyTab.Equipment.Slots.First(slot => slot.Slot == LeaderEquipmentSlot.Battle1).IsHighlighted, Is.False);
        Assert.That(partyTab.Equipment.Slots.First(slot => slot.Slot == LeaderEquipmentSlot.Battle2).IsHighlighted, Is.False);
        Assert.That(partyTab.InventoryTransfer.Inventory.Items.Single(item => item.ItemId == weaponItem.Id).IsSelected, Is.True);

        Button artifact1 = FindEquipmentButton(LeaderEquipmentSlot.Artifact1);
        Button artifact2 = FindEquipmentButton(LeaderEquipmentSlot.Artifact2);
        foreach (GamepadSnapshot direction in new[]
        {
            Snapshot(dpadUp: true),
            Snapshot(dpadDown: true),
            Snapshot(dpadLeft: true),
            Snapshot(dpadRight: true)
        })
        {
            artifact1.Focus(NavigationMethod.Directional);
            await SkipFramesAsync(1);
            await TapAsync(reader, direction);
            Assert.That(
                window.FocusManager?.GetFocusedElement() == artifact1 ||
                window.FocusManager?.GetFocusedElement() == artifact2,
                Is.True,
                "Weapon cursor moved off the leader artifact slots.");
        }

        artifact1.Focus(NavigationMethod.Directional);
        await SkipFramesAsync(1);
        await TapAsync(reader, Snapshot(dpadRight: true));
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.SameAs(artifact2), "Right did not move between artifact slots.");

        PlateChrome availableSlot = artifact1.GetVisualDescendants().OfType<PlateChrome>().Single();
        PlateChrome focusedSlot = artifact2.GetVisualDescendants().OfType<PlateChrome>().Single();
        Assert.That(availableSlot.StrokeThickness, Is.EqualTo(1.5));
        Assert.That(availableSlot.GlowHalo, Is.Null);
        Assert.That(focusedSlot.GlowHalo, Is.Not.Null);

        FindSlotButton(GridPosition.FrontCenter).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        Assert.That(partyTab.GiftItemId, Is.EqualTo(weaponItem.Id));
        Assert.That(partyTab.UnitGrid.Slots.All(slot => !slot.IsSelected), Is.True, "Cross on a unit equipped the artifact or started a move.");

        reader.Snapshot = Snapshot(rightTrigger: true);
        await WaitForPollAsync(reader);
        Assert.That(partyView.ActionWheel.IsVisible, Is.False, "R2 opened a wheel while an item was selected.");
        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);

        FindEquipmentButton(LeaderEquipmentSlot.Artifact1).Focus();
        await SkipFramesAsync(2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => session.World.State.Stacks[stack.Id].Equipment[LeaderEquipmentSlot.Artifact1]?.Id == weaponItem.Id,
            "Cross on an artifact slot did not hand the weapon to the leader.");
        Assert.That(partyTab.GiftItemId, Is.Null);
        Assert.That(session.World.State.Stacks[stack.Id].Inventory.Items.Any(item => item.Id == weaponItem.Id), Is.False);
    }

    [AvaloniaTest]
    public async Task ManagementScreen_ReplacesQAndEWithL1AndR1WhenGamepadConnected()
    {
        using Sandbox sb = Sandbox.Create();
        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition guardianDef = TestHelpers.SimpleUnitDefinition("guardian", maxHitpoints: 200, initiative: 40, damage: 10);
        WorldUnit guardian = new(new WorldUnitId("g1"), guardianDef.Id, 200, 0, 1, [], null, false);
        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(guardian, GridPosition.FrontCenter, false)
                .Build());

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(guardianDef)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        reader.Snapshot = null;
        window.Show();

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ManagementScreenView>().Any(), "ManagementScreenView did not attach.");
        ManagementScreenView managementView = window.GetVisualDescendants().OfType<ManagementScreenView>().First();

        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        Assert.That(managementView.PreviousTabIcon.IsVisible, Is.True);
        Assert.That(managementView.NextTabIcon.IsVisible, Is.True);
        Assert.That(managementView.PreviousTabButton.Classes.Contains("gamepad"), Is.False);
        Assert.That(managementView.NextTabButton.Classes.Contains("gamepad"), Is.False);
        Assert.That(managementView.PreviousTabGamepadHint.DesiredSize, Is.EqualTo(default(Size)));
        Assert.That(managementView.NextTabGamepadHint.DesiredSize, Is.EqualTo(default(Size)));

        reader.Snapshot = Snapshot(stickX: 25000, glyphStyle: GamepadGlyphStyle.PlayStation);
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        Assert.That(managementView.PreviousTabIcon.IsVisible, Is.False);
        Assert.That(managementView.NextTabIcon.IsVisible, Is.False);
        Assert.That(managementView.PreviousTabButton.Classes.Contains("gamepad"), Is.True);
        Assert.That(managementView.NextTabButton.Classes.Contains("gamepad"), Is.True);
        Assert.That(managementView.PreviousTabButton.IsEffectivelyVisible, Is.False);
        Assert.That(managementView.NextTabButton.IsEffectivelyVisible, Is.False);
        Assert.That(GamepadScope.GetGlyphStyle(managementView.PreviousTabGamepadHint), Is.EqualTo(GamepadGlyphStyle.PlayStation));
        Assert.That(
            GamepadHint.ResolveMoniker(managementView.PreviousTabGamepadHint.Button, GamepadScope.GetGlyphStyle(managementView.PreviousTabGamepadHint)),
            Is.EqualTo(IconMoniker.GamepadL1));
        Assert.That(
            GamepadHint.ResolveMoniker(managementView.NextTabGamepadHint.Button, GamepadScope.GetGlyphStyle(managementView.NextTabGamepadHint)),
            Is.EqualTo(IconMoniker.GamepadR1));

        reader.Snapshot = Snapshot(glyphStyle: GamepadGlyphStyle.Xbox);
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        Assert.That(
            GamepadHint.ResolveMoniker(managementView.PreviousTabGamepadHint.Button, GamepadScope.GetGlyphStyle(managementView.PreviousTabGamepadHint)),
            Is.EqualTo(IconMoniker.GamepadLB));
        Assert.That(
            GamepadHint.ResolveMoniker(managementView.NextTabGamepadHint.Button, GamepadScope.GetGlyphStyle(managementView.NextTabGamepadHint)),
            Is.EqualTo(IconMoniker.GamepadRB));

        reader.Snapshot = null;
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        Assert.That(managementView.PreviousTabIcon.IsVisible, Is.True);
        Assert.That(managementView.NextTabIcon.IsVisible, Is.True);
        Assert.That(managementView.PreviousTabButton.Classes.Contains("gamepad"), Is.False);
        Assert.That(managementView.NextTabButton.Classes.Contains("gamepad"), Is.False);
        Assert.That(managementView.PreviousTabGamepadHint.DesiredSize, Is.EqualTo(default(Size)));
        Assert.That(managementView.NextTabGamepadHint.DesiredSize, Is.EqualTo(default(Size)));
    }

    [AvaloniaTest]
    public async Task ManagementScreen_TopBarCannotReceiveFocus()
    {
        using Sandbox sb = Sandbox.Create();
        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition guardianDef = TestHelpers.SimpleUnitDefinition("guardian", maxHitpoints: 200, initiative: 40, damage: 10);
        WorldUnit guardian = new(new WorldUnitId("g1"), guardianDef.Id, 200, 0, 1, [], null, false);
        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(guardian, GridPosition.FrontCenter, false)
                .Build());

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(guardianDef)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<CityTabView>().Any(), "CityTabView did not attach.");
        ManagementScreenView managementView = window.GetVisualDescendants().OfType<ManagementScreenView>().First();
        CityTabView cityView = window.GetVisualDescendants().OfType<CityTabView>().First();

        Assert.That(managementView.PreviousTabButton.Focusable, Is.False);
        Assert.That(managementView.NextTabButton.Focusable, Is.False);
        foreach (Button tabButton in managementView.TabStrip.GetVisualDescendants().OfType<Button>())
        {
            Assert.That(tabButton.Focusable, Is.False);
        }

        // The capital scene (and with it the toggle-interface buttons) comes from the mod
        // definitions since the upstream rework; the test world has none, so anchor on any
        // visible focusable button inside the city tab instead.
        Button anchor = cityView.GetVisualDescendants()
            .OfType<Button>()
            .First(button => button.Focusable && button.IsEffectivelyVisible && button.IsEffectivelyEnabled);
        Assert.That(anchor.Focus(), Is.True);
        await SkipFramesAsync(2);

        for (int i = 0; i < 4; i++)
        {
            await TapAsync(reader, Snapshot(dpadUp: true));
            await SkipFramesAsync(2);
            Visual? focused = window.FocusManager?.GetFocusedElement() as Visual;
            Assert.That(focused is not null && cityView.IsVisualAncestorOf(focused), Is.True, "Focus escaped CityTabView into the top tab bar.");
        }
    }

    [AvaloniaTest]
    public async Task CityTab_PurchaseUnit_FocusesPurchasedUnit()
    {
        using Sandbox sb = Sandbox.Create();
        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0)
        };
        UnitDefinition soldierDef = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 40, damage: 10) with
        {
            PurchaseCost = new WorldResourceSet(50, 0, 0, 0, 0, 0)
        };
        WorldRaceDefinition raceDef = new(
            Race: WorldRace.Human,
            NameTextId: new GlobalTextId("Human"),
            Income: WorldResourceSet.Empty,
            NativeTerrain: WorldMapTerrain.Human,
            IsPlayable: true,
            CapitalRegeneration: 35,
            CapitalProtectionModifierId: null,
            Cities: [],
            Leaders: [],
            Units: [soldierDef.Id],
            MaleLeaderNameCount: 1,
            FemaleLeaderNameCount: 1);
        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(soldierDef)
            .WithRace(raceDef)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();
        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<CityTabView>().Any(), "CityTabView did not attach.");
        CityTabView cityView = window.GetVisualDescendants().OfType<CityTabView>().First();
        CityTabViewModel cityTab = (CityTabViewModel)cityView.DataContext!;

        UnitGridSlotViewModel emptySlot = cityTab.GarrisonGrid.Slots.First(s => s.Position == GridPosition.BackBottom);
        await ((IUnitGridSelectionProvider)cityTab).InvokeEmptySlotAsync(emptySlot.Reference);

        await WaitUntilAsync(
            () => cityView.ActionWheel.IsVisible && cityView.ActionWheel.OptionCount == 1,
            "Empty garrison slot did not open the unit hire wheel.");
        await TapAsync(reader, Snapshot(a: true));

        await WaitUntilAsync(
            () => gameViewModel.TopScreen == management &&
                  window.FocusManager?.GetFocusedElement() is Button { DataContext: UnitGridSlotViewModel focused } &&
                  focused.Grid == cityTab.GarrisonGrid &&
                  focused.Position == GridPosition.BackBottom &&
                  focused.UnitId is not null,
            "Focus did not land on the purchased unit slot.");
    }

    [AvaloniaTest]
    public async Task WorldScreen_MapAndHeroRadialMenus_WorkEndToEnd()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, WorldScreenViewModel world, WorldScreenView worldView, FakeGamepadStateReader reader) =
            await CreateWorldHarnessAsync(sb, includeCapital: true, adjacentStacks: true);

        await OpenFromRadialMenuAsync<CityTabViewModel>(Snapshot());
        await OpenFromRadialMenuAsync<BuildingTabViewModel>(Snapshot(stickX: 24000, stickY: -24000));
        await OpenFromRadialMenuAsync<SpellbookTabViewModel>(Snapshot(stickX: -24000, stickY: 24000));
        await OpenFromRadialMenuAsync<QuestTabViewModel>(Snapshot(
            stickX: (int)Math.Round(25000 * Math.Cos(-Math.PI / 2 + 3 * Math.Tau / 7)),
            stickY: (int)Math.Round(25000 * Math.Sin(-Math.PI / 2 + 3 * Math.Tau / 7))));

        async Task OpenFromRadialMenuAsync<TTab>(GamepadSnapshot direction)
        {
            reader.Snapshot = Snapshot(leftTrigger: true);
            await WaitUntilAsync(() => worldView.IsRadialMenuOpen, "L2 did not open the radial menu.");
            reader.Snapshot = Snapshot();
            await WaitForPollAsync(reader);
            Assert.That(worldView.IsRadialMenuOpen, Is.True);
            Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

            reader.Snapshot = direction with { LeftTrigger = false };
            await WaitForPollAsync(reader);
            await TapAsync(reader, Snapshot(a: true));
            await WaitUntilAsync(
                () => gameViewModel.TopScreen is ManagementScreenViewModel management && management.SelectedTab is TTab,
                "A did not open the selected tab.");
            if (typeof(TTab) == typeof(CityTabViewModel))
            {
                await WaitUntilAsync(() => window.GetTopScreenRoot() is ManagementScreenView, "City view did not attach.");
                ManagementScreenView city = (ManagementScreenView)window.GetTopScreenRoot()!;
                Assert.That(city.Navigation.IsEffectivelyVisible, Is.False);
                window.MouseMove(new Point(300, 300));
                Assert.That(city.Navigation.IsEffectivelyVisible, Is.True);
                Assert.That(city.Navigation.CapitalButton.Command, Is.SameAs(world.OpenCapitalCommand));
            }

            gameViewModel.TopScreen!.CloseCommand.Execute(null);
            await WaitUntilAsync(() => gameViewModel.TopScreen == world, "Did not return to the map.");
            Assert.That(worldView.IsRadialMenuOpen, Is.False);
        }

        WorldStackId alphaId = new("Alpha");
        world.SelectStackItemCommand.Execute(alphaId);
        await WaitUntilAsync(() => world.StackItems.First(i => i.StackId == alphaId).IsSelected, "Alpha was not selected.");

        WorldStackItemViewModel hero = world.StackItems.First(i => i.StackId == alphaId);
        RadialMenu menu = worldView.FindControl<RadialMenu>("RadialMenu")!;
        await OpenHeroRadialMenuAsync(Snapshot());
        Assert.That(menu.GetVisualDescendants().OfType<SpriteVisual>().Any(sprite => sprite.SpriteKey == hero.PortraitKey), Is.True);
        Assert.That(menu.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == hero.LeaderName), Is.True);

        await TapAsync(reader, Snapshot(b: true));
        Assert.That(worldView.IsRadialMenuOpen, Is.False);
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        await OpenHeroRadialMenuAsync(Snapshot());
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => gameViewModel.TopScreen is ManagementScreenViewModel { SelectedTab: StackTabViewModel },
            "The hero menu did not open hero inspection.");
        gameViewModel.TopScreen!.CloseCommand.Execute(null);
        await WaitUntilAsync(() => gameViewModel.TopScreen == world, "Did not return to world screen after closing Inspect.");

        await OpenHeroRadialMenuAsync(Snapshot(dpadLeft: true));
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => gameViewModel.TopScreen is ManagementScreenViewModel { SelectedTab: ExchangeTabViewModel },
            "The hero menu did not open Exchange.");
        gameViewModel.TopScreen!.CloseCommand.Execute(null);
        await WaitUntilAsync(() => gameViewModel.TopScreen == world, "Did not return to world screen after closing Exchange.");

        WorldPosition initialPos = world.GameModel.Snapshot.WorldState.Stacks[alphaId].Position;
        WorldPosition targetPos = new(initialPos.X - 1, initialPos.Y);
        await world.HandleMapClickAsync(targetPos, null, 1);
        await WaitUntilAsync(() => world.ContinuePathCommand.CanExecute(null), "ContinuePathCommand did not become executable after plotting path.");

        int worldPointerClicks = 0;
        worldView.World.PointerPressed += (_, _) => worldPointerClicks++;

        await OpenHeroRadialMenuAsync(Snapshot(dpadRight: true));
        await TapAsync(reader, Snapshot(a: true));

        await WaitUntilAsync(
            () =>
            {
                world.CompleteAnimation();
                return world.GameModel.Snapshot.WorldState.Stacks[alphaId].Position == targetPos;
            },
            "The hero menu did not continue movement along the plotted path.");
        Assert.That(worldPointerClicks, Is.EqualTo(0), "Confirming a hero action should not fire a synthetic left mouse click.");

        await OpenHeroRadialMenuAsync(Snapshot(stickX: -24000, stickY: 16000));
        await TapAsync(reader, Snapshot(a: true));

        await WaitUntilAsync(
            () => world.StackItems.First(i => i.StackId == new WorldStackId("Bravo")).IsSelected && gameViewModel.TopScreen == world,
            "The hero menu did not finish Alpha and advance to Bravo.");
        Assert.That(worldView.IsRadialMenuOpen, Is.False);

        async Task OpenHeroRadialMenuAsync(GamepadSnapshot direction)
        {
            reader.Snapshot = Snapshot(rightTrigger: true);
            await WaitUntilAsync(() => worldView.IsRadialMenuOpen, "R2 did not open the hero radial menu.");
            reader.Snapshot = direction;
            await WaitForPollAsync(reader);
            Assert.That(worldView.IsRadialMenuOpen, Is.True);
        }
    }

    [AvaloniaTest]
    public async Task CityTab_CityWheel_UpgradesCityNotCapital()
    {
        using Sandbox sb = Sandbox.Create();
        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(16, 16);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0)
        };
        WorldCityDefinition cityLevel1 = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 1),
            new WorldResourceSet(100, 0, 0, 0, 0, 0));
        WorldCityDefinition cityLevel2 = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 2),
            new WorldResourceSet(200, 0, 0, 0, 0, 0));
        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityLevel1,
            player.Id,
            new WorldPosition(10, 10),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(cityLevel1)
            .WithDefinition(cityLevel2)
            .WithPlayer(player)
            .WithCapital(capital)
            .WithCity(city)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel capitalScreen = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(capitalScreen);
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<CityTabView>().Any(), "Capital CityTabView did not attach.");

        CityTabView capitalView = window.GetTopScreenRoot()!.GetVisualDescendants().OfType<CityTabView>().First();
        await SelectCityWheelOptionAsync(capitalView, reader, forParty: false, index: 0, count: 2);
        await TapAsync(reader, Snapshot(a: true));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(capitalScreen));
        Assert.That(capitalView.ActionWheel.IsVisible, Is.True, "Upgrade should be disabled in the capital.");
        await TapAsync(reader, Snapshot(b: true));

        ManagementScreenViewModel cityScreen = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, city.Id);
        gameViewModel.ShowScreen(cityScreen);
        await WaitUntilAsync(
            () => window.GetTopScreenRoot()?.GetVisualDescendants().OfType<CityTabView>()
                .Any(v => v.DataContext is CityTabViewModel vm && vm.UpgradeCommand.CanExecute(null)) == true,
            "CityTabView for upgradable city did not attach.");

        CityTabView cityView = window.GetTopScreenRoot()!.GetVisualDescendants().OfType<CityTabView>().First();
        await SelectCityWheelOptionAsync(cityView, reader, forParty: false, index: 0, count: 2);
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ConfirmPromptViewModel,
            "L2 wheel did not open city upgrade confirmation.");
    }

    [AvaloniaTest]
    public async Task CityTab_InitialFocus_PrefersHeroThenGuardianThenDefender()
    {
        using Sandbox sb = Sandbox.Create();
        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(16, 16);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDef = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDef = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 40, damage: 10);
        UnitDefinition guardianDef = TestHelpers.SimpleUnitDefinition("guardian", maxHitpoints: 300, initiative: 60, damage: 50) with
        {
            Category = UnitCategory.Guardian
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDef.Id, 100, 0, 1, [], null, false);
        WorldUnit partySoldier = new(new WorldUnitId("partySoldier"), soldierDef.Id, 100, 0, 1, [], null, false);
        WorldUnit capitalSoldier = new(new WorldUnitId("capitalSoldier"), soldierDef.Id, 100, 0, 1, [], null, false);
        WorldUnit guardian = new(new WorldUnitId("guardian"), guardianDef.Id, 300, 0, 1, [], null, false);
        WorldUnit cityDefender = new(new WorldUnitId("cityDefender"), soldierDef.Id, 100, 0, 1, [], null, false);

        IGameDefinitionProvider defs = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDef)
            .AddUnit(soldierDef)
            .AddUnit(guardianDef)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(capitalSoldier, GridPosition.FrontTop, false)
                .Place(guardian, GridPosition.BackBottom, false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            capital.Entrance,
            TestHelpers.StackUnitGrid(defs, [(partySoldier, GridPosition.FrontTop), (leader, GridPosition.BackBottom)]),
            movementPoints: 20);

        WorldCityDefinition cityDef = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 2),
            WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDef,
            player.Id,
            new WorldPosition(11, 11),
            new UnitGrid<WorldUnit>.Builder()
                .Place(cityDefender, GridPosition.BackCenter, false)
                .Build());

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(leaderDef)
            .WithDefinition(soldierDef)
            .WithDefinition(guardianDef)
            .WithDefinition(cityDef)
            .WithPlayer(player)
            .WithCapital(capital)
            .WithCity(city)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel capitalWithHero = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(capitalWithHero);

        await WaitUntilAsync(
            () => window.FocusManager?.GetFocusedElement() is Button { DataContext: UnitGridSlotViewModel focused } &&
                  focused.UnitId == leader.Id,
            "Initial city focus did not land on the visiting hero.");

        ((CityTabViewModel)capitalWithHero.SelectedTab!).ExitStackCommand.Execute(null);
        await WaitUntilAsync(
            () => gameModel.Snapshot.WorldState.Stacks[stack.Id].Position != capital.Entrance,
            "Stack did not exit capital.");
        ManagementScreenViewModel capitalNoHero = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(capitalNoHero);

        await WaitUntilAsync(
            () => window.FocusManager?.GetFocusedElement() is Button { DataContext: UnitGridSlotViewModel focused } &&
                  focused.UnitId == guardian.Id,
            "Initial capital focus without hero did not land on the capital guardian.");

        ManagementScreenViewModel regularCity = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, city.Id);
        gameViewModel.ShowScreen(regularCity);

        await WaitUntilAsync(
            () => window.FocusManager?.GetFocusedElement() is Button { DataContext: UnitGridSlotViewModel focused } &&
                  focused.UnitId == cityDefender.Id,
            "Initial city focus without hero did not land on the garrison defender.");
    }

    [AvaloniaTest]
    public async Task World_TriangleButton_ShowsAndHidesObjectInfoLikeRightClick()
    {
        using Sandbox sb = Sandbox.Create();
        (_, GameViewModel gameViewModel, WorldScreenViewModel world, WorldScreenView worldView, FakeGamepadStateReader reader) =
            await CreateWorldHarnessAsync(sb, includeCapital: true);

        WorldPosition alphaTile = new(12, 12);
        worldView.Camera.LookAt(WorldTransform.ToWorldPoint(alphaTile));
        await SkipFramesAsync(2);

        Assert.That(world.PositionInfo, Is.Null);
        Assert.That(worldView.PositionInfoPopup.IsOpen, Is.False);

        reader.Snapshot = Snapshot(y: true);
        await WaitForPollAsync(reader);

        await WaitUntilAsync(
            () => world.PositionInfo is WorldStackInfoViewModel && worldView.PositionInfoPopup.IsOpen,
            "Holding Triangle did not show object info popup on the world map.");

        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);

        await WaitUntilAsync(
            () => world.PositionInfo is null && !worldView.PositionInfoPopup.IsOpen,
            "Releasing Triangle did not hide object info popup on the world map.");

        reader.Snapshot = Snapshot(leftTrigger: true, y: true);
        await WaitUntilAsync(() => worldView.IsRadialMenuOpen, "L2 did not open the radial menu.");
        Assert.That(world.PositionInfo, Is.Null);
        Assert.That(worldView.PositionInfoPopup.IsOpen, Is.False);

        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        Assert.That(worldView.IsRadialMenuOpen, Is.True);
        await TapAsync(reader, Snapshot(b: true));
        Assert.That(worldView.IsRadialMenuOpen, Is.False);
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [AvaloniaTest]
    public async Task BattleScreen_L2AndR2RadialMenus_WorkEndToEnd()
    {
        using Sandbox sb = Sandbox.Create();

        UnitDefinition leaderDef = TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 60, damage: 10) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 2
        };
        UnitDefinition allyDef = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 50, damage: 5);
        UnitDefinition ally2Def = TestHelpers.SimpleUnitDefinition("ally2", maxHitpoints: 50, initiative: 45, damage: 5);
        UnitDefinition enemyDef = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 30, initiative: 30, damage: 5);

        GlobalVariables globals = new() { BattleInitiativeVariance = 0, BattleDamageVariance = 0 };
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(globals)
            .WithDefinition(leaderDef)
            .WithDefinition(allyDef)
            .WithDefinition(ally2Def)
            .WithDefinition(enemyDef)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        BattleUnitId leaderId = new(1);
        BattleUnitId allyId = new(2);
        BattleUnitId ally2Id = new(3);
        BattleUnitId enemyId = new(4);

        BattleUnit leader = TestHelpers.SimpleBattleUnit(leaderId, null, leaderDef.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(allyId, null, allyDef.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit ally2 = TestHelpers.SimpleBattleUnit(ally2Id, null, ally2Def.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit enemy = TestHelpers.SimpleBattleUnit(enemyId, null, enemyDef.Id, BattleSide.Defender, hitpoints: 30);

        BattleState battleState = new BattleStateBuilder(engine.Definitions)
            .Add(leader)
            .Add(ally)
            .Add(ally2)
            .Add(enemy)
            .Build(
                new BattleModifiers(
                    new BattleSideModifiers(ExperiencePercent: 0, AccuracyBonus: 0, RandomDamageBonus: 0, CanRetreat: true),
                    BattleSideModifiers.None),
                TestHelpers.SimpleBattleInfo());

        EngineContext battleEngine = new(new RandomProvider(0), engine.Definitions, engine.UnitStats, GameScenarioProvider.Empty, globals);
        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                battleEngine,
                battleState,
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: true,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite sprite = assetBuilder.CreateSprite(SKColors.Gray, 80, 120);
        Sprite depthSprite = assetBuilder.CreateSprite(SKColors.Gray, 80, 120);
        Sprite background = sprite with { Depth = depthSprite.Image, Normal = depthSprite.Image, Albedo = depthSprite.Image };
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [sprite]);
        Animation attackAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: 1, SecondTriggerFrame: 0),
            [sprite]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.BattleBackground ? background : sprite, long.MaxValue)
            .ResolveAnimation(key => key switch
            {
                AssetAnimationKey.BattleUnit { Pose: AssetAnimationKey.BattleUnitPose.Attack } => attackAnimation,
                AssetAnimationKey.BattleEffect => null,
                _ => animation
            }, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        BattleScreenViewModel battleVm = new(
            gameModel,
            battle,
            gameViewModel,
            testAssets,
            NullAssetPreloader.Instance,
            MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true),
            new RandomProvider(0));

        window.Show();
        gameViewModel.ShowScreen(battleVm);
        await battleVm.CompleteTransitionAsync();
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<BattleScreenView>().Any(), "BattleScreenView did not attach.");
        BattleScreenView battleView = window.GetVisualDescendants().OfType<BattleScreenView>().First();
        battleView.Battlefield.IsVisible = false;
        await SkipFramesAsync(2);
        Assert.That(gameViewModel.TopScreen, Is.SameAs(battleVm), (gameViewModel.TopScreen as ErrorScreenViewModel)?.Message ?? gameViewModel.TopScreen?.GetType().Name);

        bool sideSwitchTriggered = false;
        battleVm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(BattleScreenViewModel.SideSwitchState) && battleVm.SideSwitchState is not null)
            {
                sideSwitchTriggered = true;
                Dispatcher.UIThread.Post(() =>
                {
                    if (battleVm.SideSwitchState is not null)
                    {
                        battleVm.CompleteSideSwitchAsync().FileAndForget();
                    }
                }, DispatcherPriority.Send);
            }
        };

        reader.Snapshot = Snapshot(leftTrigger: true);
        await WaitUntilAsync(() => battleView.IsRadialMenuOpen, "L2 did not open the radial menu.");
        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        Assert.That(battleView.IsRadialMenuOpen, Is.True, "The wheel closed when L2 was released.");
        await TapAsync(reader, Snapshot(b: true));
        Assert.That(battleView.IsRadialMenuOpen, Is.False, "Circle did not close the radial menu.");
        Assert.That(gameViewModel.TopScreen, Is.SameAs(battleVm), "Circle closed the battle instead of the wheel.");

        await ConfirmWheelAsync(turnMenu: false, index: 1);
        await WaitUntilAsync(() => gameViewModel.TopScreen is BattleLogPopupViewModel, "The battle log sector did not open the log.");
        gameViewModel.TopScreen!.CloseCommand.Execute(null);
        await WaitUntilAsync(() => gameViewModel.TopScreen == battleVm, "Did not return to battle after closing log.");

        BattlePosition initialBattlePosition = gameViewModel.Settings.BattlePosition;
        await ConfirmWheelAsync(turnMenu: false, index: 2);
        await WaitUntilAsync(
            () => sideSwitchTriggered && gameViewModel.Settings.BattlePosition != initialBattlePosition && battleVm.SideSwitchState is null,
            "The switch-sides sector did not switch battle sides.");

        await ConfirmWheelAsync(turnMenu: false, index: 0);
        await WaitUntilAsync(() => gameViewModel.TopScreen is ConfirmPromptViewModel, "The instant-resolve sector did not open the prompt.");
        gameViewModel.TopScreen!.CloseCommand.Execute(null);
        await WaitUntilAsync(() => gameViewModel.TopScreen == battleVm, "Did not return to battle after canceling instant resolve.");

        Assert.That(gameModel.Snapshot.BattleState!.CurrentUnitId, Is.EqualTo(leaderId));
        await AimWheelAsync(turnMenu: true, index: 4);
        Assert.That(WheelTitle(), Is.EqualTo(LeaderEquipmentSlotFormatter.FormatName(LeaderEquipmentSlot.Battle1, texts)));
        await AimWheelAsync(turnMenu: true, index: 5);
        Assert.That(WheelTitle(), Is.EqualTo(LeaderEquipmentSlotFormatter.FormatName(LeaderEquipmentSlot.Battle2, texts)));
        Assert.That(battleView.ActionWheel.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "1"), Is.True);
        Assert.That(battleView.ActionWheel.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "2"), Is.True);
        await TapAsync(reader, Snapshot(a: true));
        Assert.That(battleView.IsRadialMenuOpen, Is.True, "Cross confirmed an empty battle item slot.");
        Assert.That(gameModel.Snapshot.BattleState!.CurrentUnitId, Is.EqualTo(leaderId));
        await TapAsync(reader, Snapshot(b: true));
        Assert.That(battleView.IsRadialMenuOpen, Is.False);

        await ConfirmWheelAsync(turnMenu: true, index: 0);
        await WaitUntilAsync(
            () =>
            {
                battleVm.CompleteAnimation(TimeSpan.Zero);
                return gameModel.Snapshot.BattleState!.CurrentUnitId == allyId;
            },
            "The wait sector did not execute Wait.");

        await ConfirmWheelAsync(turnMenu: true, index: 3);
        await WaitUntilAsync(
            () =>
            {
                battleVm.CompleteAnimation(TimeSpan.Zero);
                return gameModel.Snapshot.BattleState!.CurrentUnitId == ally2Id;
            },
            "The defend sector did not execute Defend.");

        await ConfirmWheelAsync(turnMenu: true, index: 1);
        await WaitUntilAsync(
            () =>
            {
                battleVm.CompleteAnimation(TimeSpan.Zero);
                if (gameViewModel.TopScreen is ErrorScreenViewModel err)
                {
                    Assert.Fail(err.Message);
                }
                return gameModel.Snapshot.BattleState is { } s && s.CurrentUnitId == leaderId;
            },
            "The skip sector did not execute Skip.");

        await ConfirmWheelAsync(turnMenu: true, index: 2);
        await WaitUntilAsync(
            () =>
            {
                battleVm.CompleteAnimation(TimeSpan.Zero);
                return gameModel.Snapshot.BattleState!.GetUnit(leaderId).IsRetreating();
            },
            "The retreat sector did not execute Retreat.");

        Assert.That(battleVm.IsAutoBattle, Is.False);
        await ConfirmWheelAsync(turnMenu: false, index: 3);
        await WaitUntilAsync(() => battleVm.IsAutoBattle, "The auto-play sector did not enable auto-battle.");

        await ConfirmWheelAsync(turnMenu: false, index: 3);
        await WaitUntilAsync(() => !battleVm.IsAutoBattle, "The auto-play sector did not disable auto-battle.");

        async Task ConfirmWheelAsync(bool turnMenu, int index)
        {
            await AimWheelAsync(turnMenu, index);
            await TapAsync(reader, Snapshot(a: true));
        }

        async Task AimWheelAsync(bool turnMenu, int index)
        {
            if (!battleView.IsRadialMenuOpen)
            {
                reader.Snapshot = turnMenu ? Snapshot(rightTrigger: true) : Snapshot(leftTrigger: true);
                await WaitUntilAsync(() => battleView.IsRadialMenuOpen, turnMenu ? "R2 did not open the radial menu." : "L2 did not open the radial menu.");
                reader.Snapshot = Snapshot();
                await WaitForPollAsync(reader);
            }

            Assert.That(battleView.IsRadialMenuOpen, Is.True, "The wheel closed when the trigger was released.");
            Assert.That(battleView.ActionWheel.OptionCount, Is.EqualTo(turnMenu ? 6 : 4));
            double angle = -Math.PI / 2 + index * Math.Tau / battleView.ActionWheel.OptionCount;
            reader.Snapshot = Snapshot(stickX: (int)Math.Round(25000 * Math.Cos(angle)), stickY: (int)Math.Round(25000 * Math.Sin(angle)));
            await WaitForPollAsync(reader);
            Assert.That(battleView.IsRadialMenuOpen, Is.True);
        }

        string? WheelTitle()
        {
            return battleView.ActionWheel.GetVisualDescendants().OfType<TextBlock>().First(text => text.FontSize == 18).Text;
        }
    }

    [AvaloniaTest]
    public async Task BattleScreen_R2RadialMenu_ShowsItemSlotsAndUsesPotion()
    {
        using Sandbox sb = Sandbox.Create();

        UnitDefinition leaderDef = TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 60, damage: 10) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 1
        };
        UnitDefinition allyDef = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 50, initiative: 50, damage: 5);
        UnitDefinition enemyDef = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 30, initiative: 30, damage: 5);
        ItemDefinition potion = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("Healing Potion"),
            new GlobalTextId("Heals 30 hit points"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(30),
            AnimationUnitId: null);
        ItemDefinition elixir = new(
            new ItemDefinitionId("elixir"),
            new GlobalTextId("Elixir"),
            new GlobalTextId("Heals 10 hit points"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(10),
            AnimationUnitId: null);

        GlobalVariables globals = new() { BattleInitiativeVariance = 0, BattleDamageVariance = 0 };
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(globals)
            .WithDefinition(leaderDef)
            .WithDefinition(allyDef)
            .WithDefinition(enemyDef)
            .WithDefinition(potion)
            .WithDefinition(elixir)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        BattleUnitId leaderId = new(1);
        BattleUnitId allyId = new(2);
        BattleUnitId enemyId = new(3);
        BattleUnit leader = TestHelpers.SimpleBattleUnit(leaderId, null, leaderDef.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(allyId, null, allyDef.Id, BattleSide.Attacker, hitpoints: 20);
        BattleUnit enemy = TestHelpers.SimpleBattleUnit(enemyId, null, enemyDef.Id, BattleSide.Defender, hitpoints: 30);

        BattleState battleState = new BattleStateBuilder(engine.Definitions)
            .Add(leader)
            .Add(ally)
            .Add(enemy)
            .AddItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .AddItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle2, elixir.Id, Charges: null, Used: false))
            .Build(
                new BattleModifiers(
                    new BattleSideModifiers(ExperiencePercent: 0, AccuracyBonus: 0, RandomDamageBonus: 0, CanRetreat: true),
                    BattleSideModifiers.None),
                TestHelpers.SimpleBattleInfo());

        EngineContext battleEngine = new(new RandomProvider(0), engine.Definitions, engine.UnitStats, GameScenarioProvider.Empty, globals);
        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                battleEngine,
                battleState,
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: true,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite sprite = assetBuilder.CreateSprite(SKColors.Gray, 80, 120);
        Sprite depthSprite = assetBuilder.CreateSprite(SKColors.Gray, 80, 120);
        Sprite background = sprite with { Depth = depthSprite.Image, Normal = depthSprite.Image, Albedo = depthSprite.Image };
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [sprite]);
        Animation attackAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: 1, SecondTriggerFrame: 0),
            [sprite]);
        Animation potionAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 8, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: 4, SecondTriggerFrame: null),
            [sprite]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.BattleBackground ? background : sprite, long.MaxValue)
            .ResolveAnimation(key => key switch
            {
                AssetAnimationKey.BattleUnit { Pose: AssetAnimationKey.BattleUnitPose.Attack } => attackAnimation,
                AssetAnimationKey.BattleEffect.Item => potionAnimation,
                AssetAnimationKey.BattleEffect => null,
                _ => animation
            }, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        BattleScreenViewModel battleVm = new(
            gameModel,
            battle,
            gameViewModel,
            testAssets,
            NullAssetPreloader.Instance,
            MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true),
            new RandomProvider(0));

        window.Show();
        gameViewModel.ShowScreen(battleVm);
        await battleVm.CompleteTransitionAsync();
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<BattleScreenView>().Any(), "BattleScreenView did not attach.");
        BattleScreenView battleView = window.GetVisualDescendants().OfType<BattleScreenView>().First();
        battleView.Battlefield.IsVisible = false;
        await SkipFramesAsync(2);
        Assert.That(gameViewModel.TopScreen, Is.SameAs(battleVm), (gameViewModel.TopScreen as ErrorScreenViewModel)?.Message ?? gameViewModel.TopScreen?.GetType().Name);
        Assert.That(gameModel.Snapshot.BattleState!.CurrentUnitId, Is.EqualTo(leaderId));
        Assert.That(gameModel.Snapshot.BattleState.GetUnit(allyId).Hitpoints, Is.EqualTo(20));

        AssetSpriteKey potionIcon = ItemIconResolver.Resolve(gameModel.Definitions, potion.Id);
        AssetSpriteKey elixirIcon = ItemIconResolver.Resolve(gameModel.Definitions, elixir.Id);

        await AimAsync(4);
        Assert.That(WheelTitle(), Is.EqualTo("Healing Potion"));
        Assert.That(VisibleDetail(), Does.Contain("Heals 30 hit points"));
        await AimAsync(5);
        Assert.That(WheelTitle(), Is.EqualTo("Elixir"));
        Assert.That(VisibleDetail(), Does.Contain("Heals 10 hit points"));
        Assert.That(battleView.ActionWheel.GetVisualDescendants().OfType<SpriteVisual>().Any(visual => visual.SpriteKey == potionIcon), Is.True);
        Assert.That(battleView.ActionWheel.GetVisualDescendants().OfType<SpriteVisual>().Any(visual => visual.SpriteKey == elixirIcon), Is.True);
        await TapAsync(reader, Snapshot(b: true));

        await AimAsync(4);
        await TapAsync(reader, Snapshot(a: true));
        Assert.That(battleView.IsRadialMenuOpen, Is.False, "Confirming the potion left the wheel open.");
        Assert.That(battleVm.ItemPromptText, Is.Not.Null);
        Assert.That(gameModel.Snapshot.BattleState.GetUnit(allyId).Hitpoints, Is.EqualTo(20));

        await TapAsync(reader, Snapshot(b: true));
        await WaitUntilAsync(() => battleVm.ItemPromptText is null, "Circle did not cancel the potion target.");
        Assert.That(gameViewModel.TopScreen, Is.SameAs(battleVm));
        Assert.That(gameModel.Snapshot.BattleState.CurrentUnitId, Is.EqualTo(leaderId));

        await AimAsync(4);
        await TapAsync(reader, Snapshot(a: true));
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () =>
            {
                battleVm.CompleteAnimation(TimeSpan.Zero);
                if (gameViewModel.TopScreen is ErrorScreenViewModel err)
                {
                    Assert.Fail(err.Message);
                }

                BattleState? state = gameModel.Snapshot.BattleState;
                return state is not null &&
                    state.GetUnit(allyId).Hitpoints == 50 &&
                    state.Items.Any(item => item.Slot == LeaderEquipmentSlot.Battle1 && item.Used) &&
                    state.Items.Any(item => item.Slot == LeaderEquipmentSlot.Battle2 && !item.Used);
            },
            "Cross did not use the potion from battle item I on the wounded ally.");

        async Task AimAsync(int index)
        {
            if (!battleView.IsRadialMenuOpen)
            {
                reader.Snapshot = Snapshot(rightTrigger: true);
                await WaitUntilAsync(() => battleView.IsRadialMenuOpen, "R2 did not open the radial menu.");
                reader.Snapshot = Snapshot();
                await WaitForPollAsync(reader);
            }

            Assert.That(battleView.ActionWheel.OptionCount, Is.EqualTo(6));
            double angle = -Math.PI / 2 + index * Math.Tau / battleView.ActionWheel.OptionCount;
            reader.Snapshot = Snapshot(stickX: (int)Math.Round(25000 * Math.Cos(angle)), stickY: (int)Math.Round(25000 * Math.Sin(angle)));
            await WaitForPollAsync(reader);
        }

        string? WheelTitle()
        {
            return battleView.ActionWheel.GetVisualDescendants().OfType<TextBlock>().First(text => text.FontSize == 18).Text;
        }

        string VisibleDetail()
        {
            return string.Join(
                '\n',
                battleView.ActionWheel.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsVisible).Select(text => text.Text));
        }
    }

    [AvaloniaTest]
    public async Task BattleScreen_GamepadCursor_OnlyTargetsValidUnitsAndExecutesOnCross()
    {
        using Sandbox sb = Sandbox.Create();

        UnitDefinition archerDef = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 100, initiative: 60, damage: 15) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("archer"), initiative: 60, damage: 15, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition clericDef = TestHelpers.SimpleUnitDefinition("cleric", maxHitpoints: 100, initiative: 50, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("cleric"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Heal,
                Heal = 30
            }
        };
        UnitDefinition allyDef = TestHelpers.SimpleUnitDefinition("ally", maxHitpoints: 100, initiative: 20, damage: 5);
        UnitDefinition enemyDef = TestHelpers.SimpleUnitDefinition("enemy", maxHitpoints: 100, initiative: 30, damage: 5);

        GlobalVariables globals = new() { BattleInitiativeVariance = 0, BattleDamageVariance = 0 };
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(globals)
            .WithDefinition(archerDef)
            .WithDefinition(clericDef)
            .WithDefinition(allyDef)
            .WithDefinition(enemyDef)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        BattleUnitId archerId = new(1);
        BattleUnitId clericId = new(2);
        BattleUnitId allyId = new(3);
        BattleUnitId enemy1Id = new(4);
        BattleUnitId enemy2Id = new(5);

        BattleUnit archer = TestHelpers.SimpleBattleUnit(archerId, null, archerDef.Id, BattleSide.Attacker, hitpoints: 70);
        BattleUnit cleric = TestHelpers.SimpleBattleUnit(clericId, null, clericDef.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit ally = TestHelpers.SimpleBattleUnit(allyId, null, allyDef.Id, BattleSide.Attacker, hitpoints: 40);
        BattleUnit enemy1 = TestHelpers.SimpleBattleUnit(enemy1Id, null, enemyDef.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit enemy2 = TestHelpers.SimpleBattleUnit(enemy2Id, null, enemyDef.Id, BattleSide.Defender, hitpoints: 100);

        BattleState battleState = new BattleStateBuilder(engine.Definitions)
            .Add(archer, GridPosition.FrontTop)
            .Add(ally, GridPosition.FrontBottom)
            .Add(cleric, GridPosition.BackCenter)
            .Add(enemy1, GridPosition.FrontTop)
            .Add(enemy2, GridPosition.FrontBottom)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        EngineContext battleEngine = new(new RandomProvider(0), engine.Definitions, engine.UnitStats, GameScenarioProvider.Empty, globals);
        await gameModel.RunAsync(() =>
        {
            gameModel.Session.StartBattle(new BattleSession(
                battleEngine,
                battleState,
                NullBattleUnitUpgradeResolver.Instance,
                _ => { },
                isAttackerAi: false,
                isDefenderAi: true,
                canAutoResolve: true,
                new WorldPosition(0, 0)));
        });
        BattleModel battle = Assert.NotNull(gameModel.ActiveBattle);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite sprite = assetBuilder.CreateSprite(SKColors.Gray, 80, 120);
        Sprite depthSprite = assetBuilder.CreateSprite(SKColors.Gray, 80, 120);
        Sprite background = sprite with { Depth = depthSprite.Image, Normal = depthSprite.Image, Albedo = depthSprite.Image };
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [sprite]);
        Animation attackAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: 1, SecondTriggerFrame: 0),
            [sprite]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.BattleBackground ? background : sprite, long.MaxValue)
            .ResolveAnimation(key => key switch
            {
                AssetAnimationKey.BattleUnit { Pose: AssetAnimationKey.BattleUnitPose.Attack } => attackAnimation,
                AssetAnimationKey.BattleEffect => null,
                _ => animation
            }, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());

        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(testAssets)
            .WithAudioPlayer(audioPlayer)
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new()
        {
            DataContext = gameViewModel,
            WindowState = WindowState.Normal,
            SizeToContent = SizeToContent.Manual,
            Width = 1366,
            Height = 768
        };
        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new() { Snapshot = Snapshot() };
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        BattleScreenViewModel battleVm = new(
            gameModel,
            battle,
            gameViewModel,
            testAssets,
            NullAssetPreloader.Instance,
            MusicQueue.Create([new AssetSoundKey.BattleMusic(Variant: 0) { ModId = null }], isLooping: true),
            new RandomProvider(0));

        window.Show();
        gameViewModel.ShowScreen(battleVm);
        await battleVm.CompleteTransitionAsync();
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<BattleScreenView>().Any(), "BattleScreenView did not attach.");
        BattleScreenView battleView = window.GetVisualDescendants().OfType<BattleScreenView>().First();
        battleView.Battlefield.IsVisible = false;
        await WaitForPollAsync(reader);

        await WaitUntilAsync(
            () => battleVm.SelectedTargetTile == new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop),
            "Archer's initial gamepad target should be enemy1 (Defender FrontTop).");
        Assert.That(battleVm.TargetUnit?.UnitId, Is.EqualTo(enemy1Id));

        reader.Snapshot = Snapshot(y: true);
        await WaitForPollAsync(reader);
        await WaitUntilAsync(
            () => battleVm.InspectedUnit is not null,
            "Triangle did not show the targeted unit description.");
        Assert.That(
            battleView.GetVisualDescendants().Any(visual =>
                visual is Avalonia.Controls.Primitives.Popup
                {
                    IsOpen: true,
                    DataContext: BattleGridUnitViewModel { UnitId: var id }
                } && id == enemy1Id),
            Is.True,
            "Triangle did not open the unit description popup.");
        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        await WaitUntilAsync(
            () => battleVm.InspectedUnit is null,
            "Releasing Triangle did not hide the unit description.");

        await TapAsync(reader, Snapshot(dpadLeft: true));
        await SkipFramesAsync(2);
        Assert.That(battleVm.SelectedTargetTile, Is.EqualTo(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop)));

        await TapAsync(reader, Snapshot(dpadDown: true));
        await WaitUntilAsync(
            () => battleVm.SelectedTargetTile == new BattleGridTile(BattleSide.Defender, GridPosition.FrontBottom),
            "D-pad Down did not move selection to enemy2.");
        Assert.That(battleVm.TargetUnit?.UnitId, Is.EqualTo(enemy2Id));

        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () =>
            {
                battleVm.CompleteAnimation(TimeSpan.Zero);
                return gameModel.Snapshot.BattleState!.CurrentUnitId == clericId;
            },
            "Cross (A) did not execute archer's attack on enemy2.");
        Assert.That(gameModel.Snapshot.BattleState!.GetUnit(enemy2Id).Hitpoints, Is.EqualTo(85));
        Assert.That(gameModel.Snapshot.BattleState!.GetUnit(enemy1Id).Hitpoints, Is.EqualTo(100));

        await WaitUntilAsync(
            () => battleVm.SelectedTargetTile == new BattleGridTile(BattleSide.Attacker, GridPosition.FrontTop),
            "Cleric's initial gamepad target should be wounded archer (Attacker FrontTop).");
        Assert.That(battleVm.TargetUnit?.UnitId, Is.EqualTo(archerId));

        await TapAsync(reader, Snapshot(dpadRight: true));
        await SkipFramesAsync(2);
        Assert.That(battleVm.SelectedTargetTile, Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontTop)));

        await TapAsync(reader, Snapshot(dpadDown: true));
        await WaitUntilAsync(
            () => battleVm.SelectedTargetTile == new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom),
            "D-pad Down did not move healer selection to wounded ally.");
        Assert.That(battleVm.TargetUnit?.UnitId, Is.EqualTo(allyId));

        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () =>
            {
                battleVm.CompleteAnimation(TimeSpan.Zero);
                return gameModel.Snapshot.BattleState!.GetUnit(allyId).Hitpoints == 70;
            },
            "Cross (A) did not execute cleric's heal on wounded ally.");
    }

    [AvaloniaTest]
    public async Task BuildingTab_GamepadCursor_OnlyNavigatesBuildingsConstructsOnCrossAndTogglesDetailsOnTriangle()
    {
        using CleanupList cleanupList = new();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        GameView window = new()
        {
            DataContext = gameViewModel,
            Width = 1366,
            Height = 768
        };

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);

        UnitDefinition squireDef = TestHelpers.SimpleUnitDefinition("squire", maxHitpoints: 100, initiative: 40, damage: 20) with { Level = 1 };
        UnitDefinition knightDef = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 150, initiative: 45, damage: 30) with { Level = 2 };

        WorldPlayerBuildingDefinitionId guildId = new("guild");
        WorldPlayerBuildingDefinitionId mageTowerId = new("mage_tower");
        WorldPlayerBuildingDefinitionId templeId = new("temple");
        WorldPlayerBuildingDefinitionId stablesId = new("stables");

        WorldPlayerBuildingDefinition guild = new(
            Id: guildId,
            NameTextId: new GlobalTextId("Guild"),
            DescriptionTextId: new GlobalTextId("Guild description"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Guild,
            UnitBranch: null,
            IsSideshow: false,
            Level: 1,
            Cost: new WorldResourceSet(100, 0, 0, 0, 0, 0),
            UnitIds: []);
        WorldPlayerBuildingDefinition mageTower = new(
            Id: mageTowerId,
            NameTextId: new GlobalTextId("Mage Tower"),
            DescriptionTextId: new GlobalTextId("Mage Tower description"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Spell,
            UnitBranch: null,
            IsSideshow: false,
            Level: 1,
            Cost: new WorldResourceSet(150, 0, 0, 0, 0, 0),
            UnitIds: []);
        WorldPlayerBuildingDefinition temple = new(
            Id: templeId,
            NameTextId: new GlobalTextId("Temple"),
            DescriptionTextId: new GlobalTextId("Temple description"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Heal,
            UnitBranch: null,
            IsSideshow: false,
            Level: 1,
            Cost: new WorldResourceSet(200, 0, 0, 0, 0, 0),
            UnitIds: []);
        WorldPlayerBuildingDefinition stables = new(
            Id: stablesId,
            NameTextId: new GlobalTextId("Stables"),
            DescriptionTextId: new GlobalTextId("Stables description"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Unit,
            UnitBranch: UnitBranch.Fighter,
            IsSideshow: false,
            Level: 2,
            Cost: new WorldResourceSet(120, 0, 0, 0, 0, 0),
            UnitIds: [knightDef.Id]);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([guildId, mageTowerId, templeId, stablesId], []),
            Spellbook = new WorldPlayerSpellbook([], [])
        };

        LordDefinition lord = TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior) with
        {
            BuildingIds = [guildId, mageTowerId, templeId, stablesId]
        };

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(lord)
            .WithPlayer(player)
            .WithDefinition(squireDef)
            .WithDefinition(knightDef)
            .WithUnitUpgrade(new UnitUpgradeDefinition(squireDef.Id, knightDef.Id, RequiredBuildingId: stablesId))
            .WithDefinition(guild)
            .WithDefinition(mageTower)
            .WithDefinition(temple)
            .WithDefinition(stables)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForBuildings(gameModel, gameViewModel, capital.Id, capital.Id);
        BuildingTabViewModel buildingTab = (BuildingTabViewModel)management.SelectedTab;
        gameViewModel.ShowScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<BuildingTabView>().Any(), "BuildingTabView did not attach.");
        BuildingTabView buildingView = window.GetVisualDescendants().OfType<BuildingTabView>().First();

        reader.Snapshot = Snapshot(glyphStyle: GamepadGlyphStyle.PlayStation);
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        await WaitUntilAsync(() => buildingTab.SelectedBuilding is not null, "BuildingTab did not auto-select initial building for gamepad.");
        Assert.That(buildingTab.SelectedBuilding!.BuildingId, Is.Not.Null);
        Assert.That(buildingTab.SelectedBuilding.IsBranchRoot, Is.False);
        Assert.That(buildingTab.IsDetailsVisible, Is.True);

        Avalonia.Controls.Primitives.Popup? FindSelectedPopup() => buildingView.GetVisualDescendants()
            .OfType<Avalonia.Controls.Primitives.Popup>()
            .FirstOrDefault(p => ReferenceEquals(p.DataContext, buildingTab.SelectedBuilding));

        await WaitUntilAsync(() => FindSelectedPopup()?.IsOpen == true, "Building details popup should be open by default.");
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.InstanceOf<Button>());
        Assert.That(((Button)window.FocusManager!.GetFocusedElement()!).DataContext, Is.SameAs(buildingTab.SelectedBuilding));

        WorldPlayerBuildingDefinitionId firstId = buildingTab.SelectedBuilding.BuildingId!.Value;
        await TapAsync(reader, Snapshot(dpadDown: true));
        await WaitUntilAsync(
            () => buildingTab.SelectedBuilding is { BuildingId: { } id } && id != firstId,
            "D-pad Down did not move selection to another building.");
        Assert.That(buildingTab.SelectedBuilding!.IsBranchRoot, Is.False);
        Assert.That(((Button)window.FocusManager!.GetFocusedElement()!).DataContext, Is.SameAs(buildingTab.SelectedBuilding));

        WorldPlayerBuildingDefinitionId secondId = buildingTab.SelectedBuilding.BuildingId!.Value;
        await TapAsync(reader, Snapshot(dpadRight: true));
        await WaitUntilAsync(
            () => buildingTab.SelectedBuilding is { BuildingId: { } id } && id != secondId,
            "D-pad Right did not move selection to another building.");
        Assert.That(buildingTab.SelectedBuilding!.IsBranchRoot, Is.False);

        await TapAsync(reader, Snapshot(y: true));
        await WaitUntilAsync(() => !buildingTab.IsDetailsVisible, "Triangle (Y) did not hide building details popup.");
        await WaitUntilAsync(() => FindSelectedPopup()?.IsOpen == false, "Building details popup stayed open after Triangle toggle.");
        Assert.That(buildingTab.SelectedBuilding, Is.Not.Null);

        WorldPlayerBuildingDefinitionId beforeMoveId = buildingTab.SelectedBuilding!.BuildingId!.Value;
        await TapAsync(reader, Snapshot(dpadLeft: true));
        await WaitUntilAsync(
            () => buildingTab.SelectedBuilding is { BuildingId: { } id } && id != beforeMoveId,
            "D-pad Left did not move building selection while details popup was hidden.");
        Assert.That(buildingTab.IsDetailsVisible, Is.False);
        Assert.That(FindSelectedPopup()?.IsOpen, Is.False);

        await TapAsync(reader, Snapshot(y: true));
        await WaitUntilAsync(() => buildingTab.IsDetailsVisible, "Second Triangle (Y) press did not re-enable building details popup.");
        await WaitUntilAsync(() => FindSelectedPopup()?.IsOpen == true, "Building details popup did not reopen after second Triangle press.");

        WorldPlayerBuildingDefinitionId targetBuildId = buildingTab.SelectedBuilding!.BuildingId!.Value;
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => gameModel.Snapshot.WorldState.Players[player.Id].Buildings.Acquired.Contains(targetBuildId),
            "Cross (A) did not construct the selected building.");
    }

    [AvaloniaTest]
    public async Task SpellbookTab_GamepadCursor_OnlyNavigatesSpellsActivatesOnCrossAndTogglesDetailsOnTriangle()
    {
        using CleanupList cleanupList = new();

        TestAssetProviderBuilder assetBuilder = new();
        Sprite ground = assetBuilder.CreateSprite(SKColors.Gray, 64, 32);
        Sprite feature = assetBuilder.CreateSprite(SKColors.Red, 8, 8);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 8, Height: 8, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [feature]);
        TestAssetProvider testAssets = cleanupList.Add(assetBuilder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? ground : feature, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build());
        NullAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(testAssets).WithAudioPlayer(audioPlayer).Build();
        GameView window = new()
        {
            DataContext = gameViewModel,
            Width = 1366,
            Height = 768
        };

        AssetScope.SetAssets(window, testAssets);
        AudioScope.SetAudio(window, audioPlayer);

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);

        WorldPlayerBuildingDefinitionId mageTowerId = new("mage_tower");
        WorldPlayerBuildingDefinition mageTower = new(
            Id: mageTowerId,
            NameTextId: new GlobalTextId("Mage Tower"),
            DescriptionTextId: new GlobalTextId("Mage Tower description"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Spell,
            UnitBranch: null,
            IsSideshow: false,
            Level: 1,
            Cost: WorldResourceSet.Empty,
            UnitIds: []);

        WorldSpellDefinitionId healId = new("spell_a_heal");
        WorldSpellDefinitionId blessId = new("spell_b_bless");
        WorldSpellDefinitionId hasteId = new("spell_c_haste");

        WorldSpellDefinition healSpell = new(
            healId,
            new GlobalTextId("Heal"),
            new GlobalTextId("Heals stack"),
            new GlobalTextId("+20 HP"),
            WorldRace.Human,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(50),
            AiType: WorldAiSpellType.All);
        WorldSpellDefinition blessSpell = new(
            blessId,
            new GlobalTextId("Bless"),
            new GlobalTextId("Blesses stack"),
            new GlobalTextId("+10% damage"),
            WorldRace.Human,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(50),
            AiType: WorldAiSpellType.All);
        WorldSpellDefinition hasteSpell = new(
            hasteId,
            new GlobalTextId("Haste"),
            new GlobalTextId("Hastens stack"),
            new GlobalTextId("+50% move"),
            WorldRace.Human,
            Level: 2,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(50),
            AiType: WorldAiSpellType.All);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 100, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([mageTowerId], [mageTowerId]),
            Spellbook = new WorldPlayerSpellbook([healId, blessId, hasteId], [])
        };

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(mageTower)
            .WithDefinition(healSpell)
            .WithDefinition(blessSpell)
            .WithDefinition(hasteSpell)
            .WithResearchableSpell(new WorldSpellResearchCost(player.LordId, healId, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .WithResearchableSpell(new WorldSpellResearchCost(player.LordId, blessId, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .WithResearchableSpell(new WorldSpellResearchCost(player.LordId, hasteId, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForSpellbook(gameModel, gameViewModel, capital.Id);
        SpellbookTabViewModel spellbookTab = (SpellbookTabViewModel)management.SelectedTab;
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        gameViewModel.OpenScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<SpellbookTabView>().Any(), "SpellbookTabView did not attach.");
        SpellbookTabView spellbookView = window.GetVisualDescendants().OfType<SpellbookTabView>().First();

        reader.Snapshot = Snapshot(glyphStyle: GamepadGlyphStyle.PlayStation);
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        await WaitUntilAsync(() => spellbookTab.SelectedSpell?.SpellId == healId, "SpellbookTab did not auto-select first spell for gamepad.");
        Assert.That(spellbookTab.IsDetailsVisible, Is.True);

        Avalonia.Controls.Primitives.Popup? FindSelectedPopup() => spellbookView.GetVisualDescendants()
            .OfType<Avalonia.Controls.Primitives.Popup>()
            .FirstOrDefault(p => ReferenceEquals(p.DataContext, spellbookTab.SelectedSpell));

        await WaitUntilAsync(() => FindSelectedPopup()?.IsOpen == true, "Spell details popup should be open by default.");
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.InstanceOf<Button>());
        Assert.That(((Button)window.FocusManager!.GetFocusedElement()!).DataContext, Is.SameAs(spellbookTab.SelectedSpell));

        await TapAsync(reader, Snapshot(dpadRight: true));
        await WaitUntilAsync(() => spellbookTab.SelectedSpell?.SpellId == blessId, "D-pad Right did not move to second Level 1 spell.");

        await TapAsync(reader, Snapshot(dpadUp: true));
        await SkipFramesAsync(2);
        Assert.That(spellbookTab.SelectedSpell?.SpellId, Is.EqualTo(blessId));
        Assert.That(((Button)window.FocusManager!.GetFocusedElement()!).DataContext, Is.SameAs(spellbookTab.SelectedSpell));

        await TapAsync(reader, Snapshot(dpadDown: true));
        await WaitUntilAsync(() => spellbookTab.SelectedSpell?.SpellId == hasteId, "D-pad Down did not move to Level 2 spell.");

        await TapAsync(reader, Snapshot(y: true));
        await WaitUntilAsync(() => !spellbookTab.IsDetailsVisible, "Triangle (Y) did not hide spell details popup.");
        await WaitUntilAsync(() => FindSelectedPopup()?.IsOpen == false, "Spell details popup stayed open after Triangle toggle.");

        await TapAsync(reader, Snapshot(dpadUp: true));
        await WaitUntilAsync(() => spellbookTab.SelectedSpell?.SpellId == healId, "D-pad Up did not navigate back to Level 1 while popup was hidden.");
        Assert.That(spellbookTab.IsDetailsVisible, Is.False);
        Assert.That(FindSelectedPopup()?.IsOpen, Is.False);

        await TapAsync(reader, Snapshot(y: true));
        await WaitUntilAsync(() => spellbookTab.IsDetailsVisible, "Second Triangle (Y) press did not re-enable spell details popup.");
        await WaitUntilAsync(() => FindSelectedPopup()?.IsOpen == true, "Spell details popup did not reopen after second Triangle press.");

        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => gameModel.Snapshot.WorldState.Players[player.Id].Spellbook.Acquired.Contains(healId),
            "Cross (A) did not research the selected spell.");
        Assert.That(spellbookTab.SelectedSpell?.SpellId, Is.EqualTo(healId));
        Assert.That(spellbookTab.SelectedSpell?.Type, Is.EqualTo(SpellbookItemType.Known));

        CursorVisual cursor = window.GetVisualDescendants().OfType<CursorVisual>().Single();
        Assert.That(cursor.IsCursorHidden, Is.True);

        await TapAsync(reader, Snapshot(x: true));
        await WaitUntilAsync(() => spellbookView.ActionWheel.IsVisible, "Square did not open quickcast assignment.");
        Assert.That(spellbookView.ActionWheel.OptionCount, Is.EqualTo(spellbookTab.QuickcastSlots.Count));
        await WaitUntilAsync(() => FindSelectedPopup()?.IsOpen == false, "Spell details covered the assignment wheel.");
        await TapAsync(reader, Snapshot(dpadRight: true));
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(
            () => spellbookTab.QuickcastSlots.Any(slot => slot is { Slot: 1, IsPinned: true } && slot.Spell?.SpellId == healId),
            "Cross did not assign the learned spell to slot 2.");
        Assert.That(spellbookView.ActionWheel.IsVisible, Is.False);

        reader.Snapshot = null;
        await WaitUntilAsync(() => !cursor.IsCursorHidden, "Disconnect did not restore the spellbook cursor.");
        management.CloseCommand.Execute(null);
        await WaitUntilAsync(() => window.GetTopScreenRoot() is WorldScreenView, "The map did not reopen.");
        WorldScreenView worldView = (WorldScreenView)window.GetTopScreenRoot()!;
        Assert.That(worldView.QuickcastBar.IsEffectivelyVisible, Is.True);

        await TapAsync(reader, Snapshot(x: true));
        await WaitUntilAsync(() => worldView.ActionWheel.IsVisible, "Square did not open world quickcast.");
        Assert.That(worldView.QuickcastBar.IsEffectivelyVisible, Is.False);
        Assert.That(cursor.IsCursorHidden, Is.False);
        await TapAsync(reader, Snapshot(dpadRight: true));
        await WaitUntilAsync(
            () => worldView.ActionWheel.GetVisualDescendants().OfType<TextBlock>().Any(text =>
                text.Text?.Contains("Heals stack") == true && text.Text.Contains("+20 HP")),
            "The quickcast wheel did not show the spell description and effect.");
        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => world.QuickcastSlots.Any(slot => slot.SpellId == healId && slot.IsSelected),
            "Cross did not select the spell in slot 2 for casting.");
    }

    [AvaloniaTest]
    public async Task ManagementScreen_R1AndL1_SwitchTabsEvenWhenTabHasNoFocusableControls()
    {
        using CleanupList cleanupList = new();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        GameView window = new()
        {
            DataContext = gameViewModel,
            Width = 1366,
            Height = 768
        };

        FakeGamepadStateReader reader = new();
        GamepadController controller = new(
            window,
            reader,
            timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        cleanupList.Add(controller);
        cleanupList.Add(new ActionDisposable(() =>
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }));
        cleanupList.Add(gameViewModel);

        WorldMap map = TestHelpers.SimpleMap(12, 12);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([], []),
            Spellbook = new WorldPlayerSpellbook([], [])
        };

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        GameModel gameModel = cleanupList.Add(new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance));

        window.Show();

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, capital.Id);
        gameViewModel.ShowScreen(management);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ManagementScreenView>().Any(), "ManagementScreenView did not attach.");

        reader.Snapshot = Snapshot(glyphStyle: GamepadGlyphStyle.PlayStation);
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        window.FocusManager?.Focus(null);
        Assert.That(management.SelectedTab, Is.InstanceOf<CityTabViewModel>());

        await TapAsync(reader, Snapshot(rightShoulder: true));
        await SkipFramesAsync(2);
        Assert.That(management.SelectedTab, Is.InstanceOf<CityTabViewModel>(), "R1 does not switch tabs on a single-tab management screen.");

        await TapAsync(reader, Snapshot(leftShoulder: true));
        await SkipFramesAsync(2);
        Assert.That(management.SelectedTab, Is.InstanceOf<CityTabViewModel>(), "L1 does not switch tabs on a single-tab management screen.");
    }

    [AvaloniaTest]
    public async Task NintendoGamepadLayout_SwapsABAndXYButtons()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel gameViewModel, FakeGamepadStateReader reader) = CreateHarness(sb);

        gameViewModel.UpdateSettings(gameViewModel.Settings with { NintendoGamepadLayout = true });
        await gameViewModel.ShowMainMenuCommand.ExecuteAsync(null);
        gameViewModel.OpenSettingsCommand.Execute(null);
        await WaitUntilAsync(() => gameViewModel.TopScreen is SettingsScreenViewModel, "Settings screen did not open.");

        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        List<Key> observedKeys = [];
        window.AddHandler(InputElement.KeyDownEvent, (_, args) =>
        {
            if (args.KeyDeviceType == KeyDeviceType.Gamepad)
            {
                observedKeys.Add(args.Key);
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);

        await TapAsync(reader, Snapshot(x: true));
        await TapAsync(reader, Snapshot(y: true));
        Assert.That(observedKeys, Is.EqualTo(new[] { GamepadVirtualKeys.Triangle, GamepadVirtualKeys.Square }));

        await TapAsync(reader, Snapshot(a: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is MainMenuScreenViewModel, "Swapped A button did not cancel/close Settings screen.");

        Button settingsButton = window.GetVisualDescendants()
            .OfType<Button>()
            .First(b => b.Command == gameViewModel.OpenSettingsCommand);
        settingsButton.Focus();

        await TapAsync(reader, Snapshot(b: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is SettingsScreenViewModel, "Swapped B button did not confirm/open Settings screen.");
    }

    [AvaloniaTest]
    public async Task StartButton_OpensAndClosesPauseMenuFromWorldAndCity()
    {
        using Sandbox sb = Sandbox.Create();
        (_, GameViewModel gameViewModel, WorldScreenViewModel world, _, FakeGamepadStateReader reader) = await CreateWorldHarnessAsync(sb, includeCapital: true);

        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        await SkipFramesAsync(2);

        await TapAsync(reader, Snapshot(start: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is GameMenuViewModel, "Start did not open GameMenu from World Map.");

        await TapAsync(reader, Snapshot(start: true));
        await WaitUntilAsync(() => ReferenceEquals(gameViewModel.TopScreen, world), "Second Start did not close GameMenu back to World Map.");

        world.OpenCapitalCommand.Execute(null);
        await WaitUntilAsync(() => gameViewModel.TopScreen is ManagementScreenViewModel, "Capital did not open.");

        await TapAsync(reader, Snapshot(start: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is GameMenuViewModel, "Start did not open GameMenu from City screen.");

        await TapAsync(reader, Snapshot(start: true));
        await WaitUntilAsync(() => gameViewModel.TopScreen is ManagementScreenViewModel, "Second Start did not close GameMenu back to City screen.");
    }

    [AvaloniaTest]
    public async Task World_RadialMenu_ClosesOnBOrDisconnect()
    {
        using Sandbox sb = Sandbox.Create();
        (GameView window, GameViewModel game, WorldScreenViewModel world, WorldScreenView worldView, FakeGamepadStateReader reader) =
            await CreateWorldHarnessAsync(sb, includeCapital: true);

        reader.Snapshot = Snapshot(leftTrigger: true, x: true);
        await WaitUntilAsync(() => worldView.IsRadialMenuOpen, "L2 did not open the radial menu.");
        Assert.That(worldView.Navigation.IsEffectivelyVisible, Is.False);
        Assert.That(worldView.EndTurn.IsEffectivelyVisible, Is.False);
        Assert.That(worldView.ActionWheel.GetVisualDescendants().OfType<IconVisual>().Select(icon => icon.Moniker),
            Is.SupersetOf(new[] { IconMoniker.Home, IconMoniker.Buildings, IconMoniker.Banner,
                IconMoniker.Quest, IconMoniker.Spellbook, IconMoniker.SaveGame, IconMoniker.LoadGame }));
        Assert.That(worldView.ActionWheel.GetVisualDescendants().OfType<IconVisual>().Select(icon => icon.Moniker),
            Does.Not.Contain(IconMoniker.Stack));
        Assert.That(worldView.PreviousStackButton.IsEffectivelyVisible, Is.False);
        Assert.That(worldView.NextStackButton.IsEffectivelyVisible, Is.False);
        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        Assert.That(worldView.IsRadialMenuOpen, Is.True);
        Assert.That(game.TopScreen, Is.SameAs(world));

        reader.Snapshot = Snapshot(dpadUp: true);
        await WaitForPollAsync(reader);
        await TapAsync(reader, Snapshot(b: true));
        Assert.That(worldView.IsRadialMenuOpen, Is.False);
        Assert.That(game.TopScreen, Is.SameAs(world));

        reader.Snapshot = Snapshot(leftTrigger: true);
        await WaitUntilAsync(() => worldView.IsRadialMenuOpen, "L2 did not reopen the radial menu.");
        window.MouseMove(new Point(300, 300));
        Assert.That(worldView.IsRadialMenuOpen, Is.False);
        Assert.That(worldView.Navigation.IsEffectivelyVisible, Is.True);
        Assert.That(worldView.EndTurn.IsEffectivelyVisible, Is.True);
        Assert.That(worldView.PreviousStackButton.IsEffectivelyVisible, Is.True);
        Assert.That(worldView.NextStackButton.IsEffectivelyVisible, Is.True);
        Assert.That(worldView.QuickcastBar.IsEffectivelyVisible, Is.True);
        Assert.That(worldView.EndTurnButton.Classes.Contains("world-end-turn-button"), Is.True);

        reader.Snapshot = Snapshot();
        await WaitForPollAsync(reader);
        reader.Snapshot = Snapshot(leftTrigger: true);
        await WaitUntilAsync(() => worldView.IsRadialMenuOpen, "L2 did not reopen the radial menu after mouse input.");
        double zoom = worldView.Camera.TargetZoom;
        Point target = worldView.Camera.Target;
        reader.Snapshot = Snapshot(leftTrigger: true, dpadUp: true);
        await WaitForPollAsync(reader);
        Assert.That(worldView.Camera.TargetZoom, Is.EqualTo(zoom));
        Assert.That(worldView.Camera.Target, Is.EqualTo(target));

        reader.Snapshot = null;
        await WaitUntilAsync(() => !worldView.IsRadialMenuOpen, "Disconnect did not close the radial menu.");
        Assert.That(game.TopScreen, Is.SameAs(world));
        Assert.That(worldView.Navigation.IsEffectivelyVisible, Is.True);
        Assert.That(worldView.PreviousStackButton.IsEffectivelyVisible, Is.True);
        Assert.That(worldView.NextStackButton.IsEffectivelyVisible, Is.True);
    }
}
