using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;
using NUnit.Framework;

namespace Gallean.Client.Tests;

[NonParallelizable]
public sealed class GamepadControllerTests
{
    private const int BaseWidth = 1366;
    private const int BaseHeight = 768;

    private sealed class FakeGamepadStateReader : IGamepadStateReader
    {
        public GamepadSnapshot? Snapshot { get; set; }

        public GamepadSnapshot? ReadSnapshot() => Snapshot;
    }

    private static GamepadSnapshot Snapshot(
        bool a = false, bool b = false, bool start = false,
        bool dpadUp = false, bool dpadDown = false, bool dpadLeft = false, bool dpadRight = false,
        int stickX = 0, int stickY = 0) =>
        new(a, b, start, dpadUp, dpadDown, dpadLeft, dpadRight, stickX, stickY);

    private static GameView CreateGameView(out GameViewModel gameViewModel, Sandbox sb)
    {
        gameViewModel = new TestGameViewModelBuilder()
            .WithSaveStore(new GameSaveStore(sb.GetPath("saves"), 10))
            .WithLeaderStore(new LeaderStore(sb.GetPath("leaders")))
            .WithSettingsStore(new GameSettingsStore(sb.GetPath("config")))
            .Build();

        GameView window = new() { DataContext = gameViewModel };
        return window;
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

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        while (!condition() && stopwatch.Elapsed < TimeSpan.FromSeconds(10))
        {
            await SkipFramesAsync(5);
        }
    }

    [AvaloniaTest]
    public async Task MainMenu_InitialFocus_IsFirstVisibleButton()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        using GamepadController controller = new(window, new FakeGamepadStateReader());

        window.Show();

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        await WaitUntilAsync(() =>
        {
            MainMenuScreenView view = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
            return window.FocusManager?.GetFocusedElement() == view.NewCampaign;
        });

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();
        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewCampaign));
    }

    [AvaloniaTest]
    public async Task MainMenu_DPadDown_MovesFocusToNextButton()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewCampaign));

        reader.Snapshot = Snapshot(dpadDown: true);
        await SkipFramesAsync(3);
        reader.Snapshot = Snapshot();

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewScenario);

        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewScenario));
    }

    [AvaloniaTest]
    public async Task MainMenu_DPadUp_MovesFocusToPreviousButton()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        reader.Snapshot = Snapshot(dpadDown: true);
        await SkipFramesAsync(3);
        reader.Snapshot = Snapshot();

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewScenario);

        reader.Snapshot = Snapshot(dpadUp: true);
        await SkipFramesAsync(3);
        reader.Snapshot = Snapshot();

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewCampaign));
    }

    [AvaloniaTest]
    public async Task MainMenu_AButton_ActivatesFocusedButton()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        int clickCount = 0;
        mainMenu.NewCampaign.Click += (_, _) => clickCount++;

        reader.Snapshot = Snapshot(a: true);

        await WaitUntilAsync(() => clickCount > 0);

        Assert.That(clickCount, Is.GreaterThan(0));
    }

    private static ScenarioSelectScreenViewModel ShowScenarioSelect(GameViewModel gameViewModel)
    {
        (IReadOnlyList<GameCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) =
            new GameLoader(new RandomProvider(0), GameDataCommon.Path, mod: null).LoadCampaigns(Language.English);

        ScenarioSelectScreenViewModel screen = new(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, campaigns, customScenarios: []);
        gameViewModel.ShowScreen(screen);

        return screen;
    }

    [AvaloniaTest]
    public async Task ScenarioSelect_AButton_StartsSelectedScenario()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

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

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

        ShowScenarioSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ScenarioSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        reader.Snapshot = Snapshot(b: true);

        await WaitUntilAsync(() => gameViewModel.TopScreen is MainMenuScreenViewModel);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<MainMenuScreenViewModel>());
    }

    private static RaceSelectScreenViewModel ShowRaceSelect(GameViewModel gameViewModel)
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

        (_, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) =
            new GameLoader(new RandomProvider(0), GameDataCommon.Path, mod: null).LoadCampaigns(Language.English);

        RaceSelectScreenViewModel screen = new(gameViewModel, NullAssetPreloader.Instance, texts, definitions, stats, scenario);
        gameViewModel.ShowScreen(screen);

        return screen;
    }

    [AvaloniaTest]
    public async Task RaceSelect_DPadRight_CyclesPlayerTypeWithWraparound()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

        RaceSelectScreenViewModel raceSelect = ShowRaceSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<RaceSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        RaceSelectItemViewModel elf = raceSelect.Races[0];
        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));

        reader.Snapshot = Snapshot(dpadRight: true);
        await SkipFramesAsync(3);
        reader.Snapshot = Snapshot();
        await SkipFramesAsync(3);

        await WaitUntilAsync(() => elf.PlayerType == PlayerType.Computer);

        reader.Snapshot = Snapshot(dpadRight: true);
        await SkipFramesAsync(3);
        reader.Snapshot = Snapshot();
        await SkipFramesAsync(3);

        await WaitUntilAsync(() => elf.PlayerType == PlayerType.Human);

        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));
    }

    [AvaloniaTest]
    public async Task RaceSelect_DPadLeft_CyclesPlayerTypeBackward()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

        RaceSelectScreenViewModel raceSelect = ShowRaceSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<RaceSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        RaceSelectItemViewModel elf = raceSelect.Races[0];
        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));

        reader.Snapshot = Snapshot(dpadLeft: true);
        await SkipFramesAsync(3);
        reader.Snapshot = Snapshot();
        await SkipFramesAsync(3);

        await WaitUntilAsync(() => elf.PlayerType == PlayerType.Computer);

        reader.Snapshot = Snapshot(dpadLeft: true);
        await SkipFramesAsync(3);
        reader.Snapshot = Snapshot();
        await SkipFramesAsync(3);

        await WaitUntilAsync(() => elf.PlayerType == PlayerType.Human);

        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));
    }

    [AvaloniaTest]
    public async Task RaceSelect_DPadRight_WhenFocusLagsSelection_ChangesSelectedRace()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

        RaceSelectScreenViewModel raceSelect = ShowRaceSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<RaceSelectScreenView>().Any());
        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ListBox>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        // Regression test: focus and selection can desync (the D-pad overshoots the list onto a
        // button and focus returns to a different row than the highlighted one). The arrows must
        // target the highlighted selection, not whatever row happens to hold focus. Move the
        // selection to the bottom race while focus stays on the top row.
        ListBox list = window.GetVisualDescendants().OfType<ListBox>().First();
        list.SelectedIndex = 1;
        await SkipFramesAsync(3);

        RaceSelectItemViewModel elf = raceSelect.Races[0];   // focused row, stays untouched
        RaceSelectItemViewModel human = raceSelect.Races[1]; // selected row, must change
        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));
        Assert.That(human.PlayerType, Is.EqualTo(PlayerType.Computer));

        reader.Snapshot = Snapshot(dpadRight: true);
        await SkipFramesAsync(3);
        reader.Snapshot = Snapshot();
        await SkipFramesAsync(3);

        await WaitUntilAsync(() => human.PlayerType == PlayerType.Human);

        // The selected (bottom) race cycled Computer -> Human; the focused (top) race is unchanged.
        Assert.That(human.PlayerType, Is.EqualTo(PlayerType.Human));
        Assert.That(elf.PlayerType, Is.EqualTo(PlayerType.Human));
    }

    [AvaloniaTest]
    public async Task RaceSelect_AButton_OpensScenarioConfiguration()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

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

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader, timeProvider: new TestTimeProvider(DateTimeOffset.UtcNow, TimeZoneInfo.Utc));

        window.Show();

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
}
