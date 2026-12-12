using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineThiefStealMarketTests
{
    private static WorldStack ThiefStack(WorldUnitId thiefId, WorldPlayerId ownerId, WorldPosition position, UnitDefinition thief)
    {
        return TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            ownerId,
            position,
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(thiefId, thief), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);
    }

    private static WorldMarketSite Site(WorldResourceSet resources, ImmutableSortedSet<WorldResourceType> infiniteResources)
    {
        return new WorldMarketSite(
            new WorldSiteId("site"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            resources,
            infiniteResources,
            VisitorIds: [],
            AiPriority: 3);
    }

    [Test]
    public void SuccessTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(10, 0, 0, 20, 0, 0)
        };

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(1, 41, 0, 0))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 70))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.StealMarket, null, null),
                new WorldMarketResourcesStolenEvent(thiefStack.Id, site.Id, new WorldResourceSet(0, 0, 0, 42, 0, 0)),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Players = before.Players.SetItem(player.Id, player with { Resources = new WorldResourceSet(10, 0, 0, 62, 0, 0) }),
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 }),
                Sites = before.Sites.SetItem(site.Id, site with { Resources = new WorldResourceSet(500, 0, 0, 58, 0, 0) })
            }));
    }

    [Test]
    public void LimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(5000, 0, 0, 0, 0, 0), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSeedRandomProvider(7))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 100))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.StealMarket, null, null),
                new WorldMarketResourcesStolenEvent(thiefStack.Id, site.Id, new WorldResourceSet(610, 0, 0, 0, 0, 0)),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Players = before.Players.SetItem(player.Id, player with { Resources = new WorldResourceSet(610, 0, 0, 0, 0, 0) }),
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 }),
                Sites = before.Sites.SetItem(site.Id, site with { Resources = new WorldResourceSet(4390, 0, 0, 0, 0, 0) })
            }));
    }

    [Test]
    public void ResourceAmountLimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(0, 0, 40, 0, 0, 0), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSeedRandomProvider(7))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 100))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.StealMarket, null, null),
                new WorldMarketResourcesStolenEvent(thiefStack.Id, site.Id, new WorldResourceSet(0, 0, 35, 0, 0, 0)),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Players = before.Players.SetItem(player.Id, player with { Resources = new WorldResourceSet(0, 0, 35, 0, 0, 0) }),
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 }),
                Sites = before.Sites.SetItem(site.Id, site with { Resources = new WorldResourceSet(0, 0, 5, 0, 0, 0) })
            }));
    }

    [Test]
    public void LastResourceTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(0, 0, 0, 0, 0, 1), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSeedRandomProvider(7))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 100))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.StealMarket, null, null),
                new WorldMarketResourcesStolenEvent(thiefStack.Id, site.Id, new WorldResourceSet(0, 0, 0, 0, 0, 1)),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Players = before.Players.SetItem(player.Id, player with { Resources = new WorldResourceSet(0, 0, 0, 0, 0, 1) }),
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 }),
                Sites = before.Sites.SetItem(site.Id, site with { Resources = WorldResourceSet.Empty })
            }));
    }

    [Test]
    public void InfiniteResourceTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(WorldResourceSet.Empty, infiniteResources: [WorldResourceType.DeathMana]);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(0, 699, 0, 0))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 70))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.StealMarket, null, null),
                new WorldMarketResourcesStolenEvent(thiefStack.Id, site.Id, new WorldResourceSet(0, 700, 0, 0, 0, 0)),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Players = before.Players.SetItem(player.Id, player with { Resources = new WorldResourceSet(0, 700, 0, 0, 0, 0) }),
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 })
            }));
    }

    [Test]
    public void InfiniteResourceAmountTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(0, 5, 0, 0, 0, 0), infiniteResources: [WorldResourceType.DeathMana]);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSeedRandomProvider(7))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 100))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.StealMarket, null, null),
                new WorldMarketResourcesStolenEvent(thiefStack.Id, site.Id, new WorldResourceSet(0, 610, 0, 0, 0, 0)),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Players = before.Players.SetItem(player.Id, player with { Resources = new WorldResourceSet(0, 610, 0, 0, 0, 0) }),
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 })
            }));
    }

    [Test]
    public void DefaultLimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 0, 0, 0), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSeedRandomProvider(7))
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 100))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.StealMarket, null, null),
                new WorldMarketResourcesStolenEvent(thiefStack.Id, site.Id, new WorldResourceSet(1, 0, 0, 0, 0, 0)),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Players = before.Players.SetItem(player.Id, player with { Resources = new WorldResourceSet(1, 0, 0, 0, 0, 0) }),
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 }),
                Sites = before.Sites.SetItem(site.Id, site with { Resources = new WorldResourceSet(499, 0, 0, 0, 0, 0) })
            }));
    }

    [Test]
    public void MaxResourceAmountTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(9990, 0, 0, 0, 0, 0)
        };

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 0, 0, 0), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(0, 41, 0, 0))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 70))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.StealMarket, null, null),
                new WorldMarketResourcesStolenEvent(thiefStack.Id, site.Id, new WorldResourceSet(42, 0, 0, 0, 0, 0)),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Players = before.Players.SetItem(player.Id, player with { Resources = new WorldResourceSet(9999, 0, 0, 0, 0, 0) }),
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 }),
                Sites = before.Sites.SetItem(site.Id, site with { Resources = new WorldResourceSet(458, 0, 0, 0, 0, 0) })
            }));
    }

    [Test]
    public void FailedRollTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(1, 41, 70, 72))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 70))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionFailedEvent(thiefStack.Id, WorldThiefActionType.StealMarket, null, null),
                new WorldStackDestroyedEvent(thiefStack.Id, null, null)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Stacks = before.Stacks.Remove(thiefStack.Id),
                ScenarioState = before.ScenarioState with
                {
                    DestroyedStacks = before.ScenarioState.DestroyedStacks.Add(new ScenarioDestroyedStack(thiefStack.Id, DestroyerPlayerId: null, SourceTemplateId: null))
                }
            }));
    }

    [Test]
    public void NoResourcesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(WorldResourceSet.Empty, infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 70))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        engine.CheckCommandError(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            WorldCommandError.ThiefNothingToSteal);
    }

    [Test]
    public void NoActionDefinitionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        engine.CheckCommandError(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            WorldCommandError.ThiefTargetInvalid);
    }

    [Test]
    public void NotAdjacentTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(6, 6), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 70))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        engine.CheckCommandError(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            WorldCommandError.ThiefTargetInvalid);
    }

    [Test]
    public void SabotageDefinitionOnlyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0), infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.SabotageMarket, 80))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        engine.CheckCommandError(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefStealMarketAction(new WorldPosition(4, 4))),
            WorldCommandError.ThiefTargetInvalid);
    }
}
