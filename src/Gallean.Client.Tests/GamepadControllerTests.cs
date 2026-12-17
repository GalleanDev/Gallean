using System.Diagnostics;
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
        using GamepadController controller = new(window, reader);

        window.Show();

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewCampaign));

        reader.Snapshot = Snapshot(dpadDown: true);

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewScenario);

        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewScenario));
    }

    [AvaloniaTest]
    public async Task MainMenu_DPadUp_MovesFocusToPreviousButton()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader);

        window.Show();

        gameViewModel.ShowScreen(new MainMenuScreenViewModel(gameViewModel, saves: []));

        MainMenuScreenView mainMenu = window.GetVisualDescendants().OfType<MainMenuScreenView>().First();

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        reader.Snapshot = Snapshot(dpadDown: true);

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewScenario);

        reader.Snapshot = Snapshot(dpadUp: true);

        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() == mainMenu.NewCampaign);

        Assert.That(window.FocusManager?.GetFocusedElement(), Is.EqualTo(mainMenu.NewCampaign));
    }

    [AvaloniaTest]
    public async Task MainMenu_AButton_ActivatesFocusedButton()
    {
        using Sandbox sb = Sandbox.Create();

        GameView window = CreateGameView(out GameViewModel gameViewModel, sb);
        FakeGamepadStateReader reader = new();
        using GamepadController controller = new(window, reader);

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
        using GamepadController controller = new(window, reader);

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
        using GamepadController controller = new(window, reader);

        window.Show();

        ShowScenarioSelect(gameViewModel);

        await WaitUntilAsync(() => window.GetVisualDescendants().OfType<ScenarioSelectScreenView>().Any());
        await WaitUntilAsync(() => window.FocusManager?.GetFocusedElement() is not null);

        reader.Snapshot = Snapshot(b: true);

        await WaitUntilAsync(() => gameViewModel.TopScreen is MainMenuScreenViewModel);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<MainMenuScreenViewModel>());
    }
}
