using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;

namespace Gallean.Client.Tests;

public sealed class ManagementRefreshTests
{
    private static readonly WorldFortificationId CapitalId = new("capital");
    private static readonly WorldStackId StackId = new("party");

    private static GameModel CreateGame()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0)
        };
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", 100, 50, 10), 20, 3);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", 35, 50, 10);
        WorldRaceDefinition race = TestHelpers.SimpleRace(player.Race, new GlobalTextId("Human"), WorldMapTerrain.Human) with
        {
            Leaders = [leader.Id],
            Units = [soldier.Id]
        };
        WorldCapital capital = TestHelpers.SimpleCapital(CapitalId, player.Id, new WorldPosition(4, 4), UnitGrid<WorldUnit>.Empty);
        UnitGrid<WorldUnit> units = new UnitGrid<WorldUnit>.Builder()
            .Place(new WorldUnit(new WorldUnitId("hero"), leader.Id, 100, 0, leader.Level, [], null, false), GridPosition.FrontCenter, false)
            .Place(new WorldUnit(new WorldUnitId("unit"), soldier.Id, 35, 0, soldier.Level, [], null, false), GridPosition.FrontTop, false)
            .Build();
        ItemDefinition potion = new(
            new ItemDefinitionId("potion"), new GlobalTextId("Potion"), new GlobalTextId("Description"),
            ItemCategory.PotionHeal, WorldResourceSet.Empty, null, null, new HealItemEffect(10), null);
        WorldStack stack = TestHelpers.SimpleStack(StackId, player.Id, capital.Entrance, units, 20) with
        {
            Inventory = new WorldInventory([new WorldItem(new WorldItemId("potion"), potion.Id, null)])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithDefinition(potion)
            .WithRace(race)
            .WithCapital(capital)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        return new GameModel(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
    }

    [Test]
    public void AvailabilityMatchesDryRunWithoutPublishingEventsTest()
    {
        using GameModel model = CreateGame();
        WorldState before = model.World.State;
        List<WorldEvent> events = [];
        using IDisposable subscription = model.World.Events.Subscribe(step => events.Add(step.Event));
        WorldUnitGroup.Stack stack = new(StackId);
        WorldUnitGroup.Fortification city = new(CapitalId);
        WorldUnitId unit = new("unit");

        IWorldCommand<Empty>[] commands =
        [
            new WorldPurchaseUnitCommand(CapitalId, new UnitDefinitionId("soldier"), GridPosition.FrontTop),
            new WorldPurchaseLeaderCommand(CapitalId, new UnitDefinitionId("leader")),
            new WorldRepositionUnitCommand(stack, unit, GridPosition.BackBottom),
            new WorldTransferUnitCommand(stack, city, unit, GridPosition.FrontTop),
            new WorldTransferUnitCommand(stack, city, new WorldUnitId("hero"), GridPosition.FrontCenter)
        ];

        foreach (IWorldCommand<Empty> command in commands)
        {
            Assert.That(model.World.GetCommandError(command), Is.EqualTo(model.World.DryRunCommand(command).Error));
        }

        Assert.That(model.World.GetCommandError(commands[0]), Is.Null);
        Assert.That(model.World.GetCommandError(commands[1]), Is.EqualTo(WorldCommandError.TargetOccupied));
        Assert.That(model.World.State, Is.SameAs(before));
        Assert.That(events, Is.Empty);
    }

    [Test]
    public async Task HiddenTabsUseLatestSnapshotAfterDropTest()
    {
        using GameModel model = CreateGame();
        using GameViewModel game = new TestGameViewModelBuilder().Build();
        using ManagementScreenViewModel screen = ManagementScreenViewModel.CreateForFortification(model, game, CapitalId);
        CityTabViewModel city = screen.Tabs.OfType<CityTabViewModel>().Single();
        VisitingStackTabViewModel party = screen.Tabs.OfType<VisitingStackTabViewModel>().Single();
        SpellbookTabViewModel spells = screen.Tabs.OfType<SpellbookTabViewModel>().Single();
        UnitGridSlotViewModel source = city.StackGrid.Slots.Single(slot => slot.Position == GridPosition.FrontTop);
        UnitGridSlotViewModel target = city.GarrisonGrid.Slots.Single(slot => slot.Position == GridPosition.FrontBottom);
        IReadOnlyList<StatRowViewModel> stats = city.CityStats;

        await model.RunAsync(() => { });
        city.DragDrop.BeginDrag(source.Reference);
        Assert.That(target.IsHighlighted, Is.True);
        Assert.That(city.CityStats, Is.SameAs(stats));
        await city.DragDrop.DropAsync(target.Reference);

        Assert.That(city.GarrisonGrid.Slots.Single(slot => slot.Position == target.Position).IsSelected, Is.True);
        Assert.That(city.GarrisonGrid.Slots.Any(slot => slot.IsHighlighted), Is.False);
        Assert.That(party.UnitGrid.Slots, Is.Empty);
        Assert.That(spells.ResearchedCountText, Is.Empty);
        screen.SelectTabCommand.Execute(party);
        Assert.That(party.UnitGrid.Slots.Count(slot => slot.HasUnit), Is.EqualTo(1));
        screen.SelectTabCommand.Execute(spells);
        Assert.That(spells.ResearchedCountText, Is.Not.Empty);
    }

    [Test]
    public void InventoryHighlightsAndResetTest()
    {
        using GameModel model = CreateGame();
        using GameViewModel game = new TestGameViewModelBuilder().Build();
        using ManagementScreenViewModel screen = ManagementScreenViewModel.CreateForFortification(model, game, CapitalId);
        CityTabViewModel city = screen.Tabs.OfType<CityTabViewModel>().Single();
        InventoryViewModel inventory = city.InventoryTransfer.Inventory;
        InventoryItemViewModel item = inventory.Items.Single();
        WorldInventory contents = model.World.State.Stacks[StackId].Inventory;
        WorldResourceSet resources = model.World.State.CurrentPlayer.Resources;

        city.DragDrop.BeginDrag(item.Reference);
        Assert.That(city.InventoryTransfer.OtherInventory.IsHighlighted, Is.True);
        city.DragDrop.EndDrag();
        Assert.That(city.InventoryTransfer.OtherInventory.IsHighlighted, Is.False);
        inventory.Update(contents, resources, isHighlighted: true);
        Assert.That(inventory.IsHighlighted, Is.True);
        Assert.That(inventory.Items.Single(), Is.SameAs(item));

        inventory.Reset();
        Assert.That(inventory.Items, Is.Empty);
        inventory.Update(contents, resources, isHighlighted: false);
        Assert.That(inventory.Items.Single().ItemId, Is.EqualTo(item.ItemId));
    }

    [Test]
    public void StaticBackdropRequiresSameViewerMapAndFogTest()
    {
        using GameModel model = CreateGame();
        WorldRenderRequest idle = new(model.World.State, model.Snapshot.ViewPlayerId, WorldCursor.Empty,
            FogEnabled: true, Animation: null, IsPlayingEvent: false, ReachHighlightEnabled: false,
            MapGridEnabled: false, ObjectHighlightEnabled: false);
        WorldRenderRequest animated = idle with { Animation = new WorldAnimationState.Pause(TimeSpan.FromSeconds(1)) };

        Assert.That(idle.CanReuseBackdrop(idle), Is.True);
        Assert.That(idle.CanReuseBackdrop(null), Is.False);
        Assert.That(idle.CanReuseBackdrop(animated), Is.False);
        Assert.That(animated.CanReuseBackdrop(idle), Is.False);
        Assert.That(idle.CanReuseBackdrop(idle with { IsPlayingEvent = true }), Is.False);
        Assert.That(idle.CanReuseBackdrop(idle with { ViewPlayerId = new WorldPlayerId(2) }), Is.False);
        Assert.That(idle.CanReuseBackdrop(idle with { FogEnabled = false }), Is.False);
        Assert.That(idle.CanReuseBackdrop(idle with { State = idle.State with { Map = TestHelpers.SimpleMap(8, 8) } }), Is.False);
    }
}
