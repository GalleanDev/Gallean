using Gallean.Common;
using Gallean.Engine;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class LeaderExportScreenViewModelTests
{
    private static IReadOnlyList<string> FormatLeaders(IReadOnlyList<LeaderExportLeaderViewModel> leaders)
    {
        List<string> rows = [];

        foreach (LeaderExportLeaderViewModel leader in leaders)
        {
            rows.Add($"{leader.StackId} {leader.Name} {leader.LevelText} | {leader.BattlesWonText} | items={leader.ItemIcons.Count}");
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatItems(IReadOnlyList<LeaderExportItemViewModel> items)
    {
        List<string> rows = [];

        foreach (LeaderExportItemViewModel item in items)
        {
            string row = $"{item.Items[0].DefinitionId} {item.Name} | {item.CountText.Text} | {FormatPrice(item.Price)} | selected={item.Selected} add={item.AddCommand.CanExecute(null)} remove={item.RemoveCommand.CanExecute(null)}";

            if (item.LeaderPortraitKey is not null)
            {
                row += $" | equipped by {item.LeaderName} {item.LeaderPortraitKey.DefinitionId}";
            }

            rows.Add(row);
        }

        return rows;
    }

    private static string FormatPrice(OfferPriceViewModel price)
    {
        List<string> items = [];

        foreach (OfferPriceItemViewModel item in price.Items)
        {
            items.Add($"{item.Resource.Value} {item.Resource.Name.ToLowerInvariant()}");
        }

        return string.Join(", ", items);
    }

    [Test]
    public async Task ExportTest()
    {
        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        ScenarioConfiguration configuration = new([new ScenarioPlayerConfiguration(WorldRace.Human, LordCategory.Warrior, new WorldObjectVariant(1), null, LeaderName: "")], WorldDifficulty.Hard, Leader: null, ModId: null);
        (GameSession session, IGameTextProvider texts) = gameLoader.CreateScenario(scenarioModId: null, "S107SC0000", customScenario: null, configuration, Language.English);
        GameModel gameModel = new(session, texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        LeaderExportScreenViewModel screen = new(gameModel, gameViewModel);
        gameViewModel.ShowScreen(screen);

        Assert.That(screen.Instruction, Is.EqualTo("Select a leader and up to 5 items to bring to the next quest."));
        Assert.That(FormatLeaders(screen.Leaders), Is.EqualTo([
            "S107KC0000 Hatton Lv. 1 | 0 battles won | items=0"
        ]));
        Assert.That(screen.SelectedLeader, Is.EqualTo(screen.Leaders[0]));
        Assert.That(FormatItems(screen.Items), Is.EqualTo([
            "G000IG0001 Life Potion | Available: 1 | 400 gold | selected=0 add=True remove=False",
            "G000IG0006 Potion of Restoration | Available: 3 | 300 gold | selected=0 add=True remove=False"
        ]));
        Assert.That(screen.ItemsTitle, Is.EqualTo("Items (0 / 5)"));

        screen.Items[1].AddCommand.Execute(null);
        screen.Items[1].AddCommand.Execute(null);
        screen.Items[1].AddCommand.Execute(null);
        screen.Items[0].AddCommand.Execute(null);

        Assert.That(FormatItems(screen.Items), Is.EqualTo([
            "G000IG0001 Life Potion | Available: 1 | 400 gold | selected=1 add=False remove=True",
            "G000IG0006 Potion of Restoration | Available: 3 | 300 gold | selected=3 add=False remove=True"
        ]));
        Assert.That(screen.ItemsTitle, Is.EqualTo("Items (4 / 5)"));

        screen.Items[1].RemoveCommand.Execute(null);

        Assert.That(FormatItems(screen.Items), Is.EqualTo([
            "G000IG0001 Life Potion | Available: 1 | 400 gold | selected=1 add=False remove=True",
            "G000IG0006 Potion of Restoration | Available: 3 | 300 gold | selected=2 add=True remove=True"
        ]));

        await screen.ExportCommand.ExecuteAsync(null);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        Assert.That(prompt.Message, Is.EqualTo(TextSpans.FromText("Continue with only 3 items?")));

        await prompt.ConfirmCommand.ExecuteAsync(null);

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        await briefing.ContinueCommand.ExecuteAsync(null);

        WorldScreenViewModel world = Assert.IsOfType<WorldScreenViewModel>(gameViewModel.RootScreen);
        GameSnapshot snapshot = world.GameModel.Snapshot;
        WorldPlayer player = snapshot.WorldState.Players[snapshot.ViewPlayerId];

        Assert.That(world.GameModel.ScenarioId, Is.EqualTo("S108SC0000"));
        Assert.That(world.GameModel.Scenario.Definition.NextScenarioId, Is.EqualTo(new ScenarioId("S095SC0000")));
        Assert.That(snapshot.WorldState.Difficulty, Is.EqualTo(WorldDifficulty.Hard));
        Assert.That(player.LordId, Is.EqualTo(new LordDefinitionId("G000LR0001")));
        Assert.That(player.FaceVariant, Is.EqualTo(new WorldObjectVariant(1)));
        Assert.That(snapshot.WorldState.Stacks[new WorldStackId("S108KC0000")], Is.EqualTo(new WorldStack(
            new WorldStackId("S108KC0000"),
            new WorldPlayerId(2),
            new WorldPosition(11, 63),
            WorldStackDirection.SouthWest,
            new UnitGrid<WorldUnit>.Builder()
                .Place(new WorldUnit(new WorldUnitId("S108UN0001"), new UnitDefinitionId("G000UU0019"), 150, 0, 1, [UnitModifier.FromFortification(new UnitModifierDefinitionId("g000um6001"))], Name: new LiteralUnitName("Hatton"), IsTypeLocked: false), GridPosition.FrontCenter, false)
                .Build(),
            MovementPoints: 20,
            new WorldInventory([
                new WorldItem(new WorldItemId("Exported1"), new ItemDefinitionId("G000IG0006"), Charges: null),
                new WorldItem(new WorldItemId("Exported2"), new ItemDefinitionId("G000IG0006"), Charges: null),
                new WorldItem(new WorldItemId("Exported3"), new ItemDefinitionId("G000IG0001"), Charges: null)
            ]),
            LeaderEquipment.Empty,
            new WorldSubraceId("S108SR0001"),
            AiPriority: 3,
            AiIgnore: false,
            Concealed: false,
            WorldStackOrder.Normal.Instance,
            ExpirationTurn: null,
            PendingLeaderUpgrades: 0,
            BattlesWon: 0,
            SourceTemplateId: null)));
    }

    [Test]
    public void BackTest()
    {
        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (GameSession session, IGameTextProvider texts) = gameLoader.LoadScenario(scenarioModId: null, "S107SC0000", customScenario: null, worldState: null, Language.English);
        GameModel gameModel = new(session, texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        MainMenuScreenViewModel mainMenu = new(gameViewModel, saves: []);
        gameViewModel.ShowScreen(mainMenu);
        gameViewModel.OpenScreen(new LeaderExportScreenViewModel(gameModel, gameViewModel));
        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(mainMenu));
    }

    [Test]
    public void EquippedItemsTest()
    {
        ItemDefinitionId bannerId = new("G000IG1001");
        WorldItem firstBanner = new(new WorldItemId("S107IM9001"), bannerId, Charges: null);
        WorldItem secondBanner = new(new WorldItemId("S107IM9002"), bannerId, Charges: null);
        WorldItem spareBanner = new(new WorldItemId("S107IM9003"), bannerId, Charges: null);

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (GameSession startSession, _) = gameLoader.LoadScenario(scenarioModId: null, "S107SC0000", customScenario: null, worldState: null, Language.English);
        WorldState state = startSession.World.State;
        WorldStack stack = state.Stacks[new WorldStackId("S107KC0000")];
        (WorldUnit leader, _, _) = stack.GetLeader(startSession.EngineContext.Definitions);

        WorldStack first = stack with
        {
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Banner, firstBanner),
            Inventory = new WorldInventory([spareBanner]),
            BattlesWon = 2
        };
        WorldStack second = stack with
        {
            Id = new WorldStackId("S107KC9999"),
            Position = new WorldPosition(stack.Position.X + 1, stack.Position.Y),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Id = new WorldUnitId("S107UN9999"), DefinitionId = new UnitDefinitionId("G000UU0020"), Name = new LiteralUnitName("Roland") }, GridPosition.FrontCenter, false)
                .Build(),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Banner, secondBanner),
            Inventory = new WorldInventory([]),
            BattlesWon = 1
        };

        (GameSession session, IGameTextProvider texts) = gameLoader.LoadScenario(
            scenarioModId: null,
            "S107SC0000",
            customScenario: null,
            state with { Stacks = state.Stacks.SetItem(first.Id, first).SetItem(second.Id, second) },
            Language.English);
        GameModel gameModel = new(session, texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        LeaderExportScreenViewModel screen = new(gameModel, gameViewModel);

        Assert.That(screen.Leaders.Select(row => row.StackId), Is.EqualTo([first.Id, second.Id]));
        Assert.That(FormatItems(screen.Items), Is.EqualTo([
            "G000IG1001 Banner of Protection | Available: 1 | 1000 gold | selected=0 add=True remove=False | equipped by Hatton G000UU0019",
            "G000IG1001 Banner of Protection | Available: 1 | 1000 gold | selected=0 add=True remove=False | equipped by Roland G000UU0020",
            "G000IG1001 Banner of Protection | Available: 1 | 1000 gold | selected=0 add=True remove=False",
            "G000IG0001 Life Potion | Available: 1 | 400 gold | selected=0 add=True remove=False",
            "G000IG0006 Potion of Restoration | Available: 3 | 300 gold | selected=0 add=True remove=False"
        ]));

        screen.Items[0].AddCommand.Execute(null);
        screen.SelectedLeader = screen.Leaders[1];

        Assert.That(FormatItems(screen.Items), Is.EqualTo([
            "G000IG1001 Banner of Protection | Available: 1 | 1000 gold | selected=1 add=False remove=True | equipped by Hatton G000UU0019",
            "G000IG1001 Banner of Protection | Available: 1 | 1000 gold | selected=0 add=True remove=False | equipped by Roland G000UU0020",
            "G000IG1001 Banner of Protection | Available: 1 | 1000 gold | selected=0 add=True remove=False",
            "G000IG0001 Life Potion | Available: 1 | 400 gold | selected=0 add=True remove=False",
            "G000IG0006 Potion of Restoration | Available: 3 | 300 gold | selected=0 add=True remove=False"
        ]));
        Assert.That(screen.ItemsTitle, Is.EqualTo("Items (1 / 5)"));
    }

    [Test]
    public async Task ExportAllItemsTest()
    {
        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        ScenarioConfiguration configuration = new([new ScenarioPlayerConfiguration(WorldRace.Human, LordCategory.Warrior, new WorldObjectVariant(1), null, LeaderName: "")], WorldDifficulty.Hard, Leader: null, ModId: null);
        (GameSession session, IGameTextProvider texts) = gameLoader.CreateScenario(scenarioModId: null, "S107SC0000", customScenario: null, configuration, Language.English);
        GameModel gameModel = new(session, texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        LeaderExportScreenViewModel screen = new(gameModel, gameViewModel);
        gameViewModel.ShowScreen(screen);

        screen.Items[1].AddCommand.Execute(null);
        screen.Items[1].AddCommand.Execute(null);
        screen.Items[1].AddCommand.Execute(null);
        screen.Items[0].AddCommand.Execute(null);

        Assert.That(screen.ItemsTitle, Is.EqualTo("Items (4 / 5)"));

        await screen.ExportCommand.ExecuteAsync(null);

        Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);
    }
}
