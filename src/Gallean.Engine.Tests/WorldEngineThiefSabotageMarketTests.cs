namespace Gallean.Engine.Tests;

public sealed class WorldEngineThiefSabotageMarketTests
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

    private static WorldMarketSite Site(WorldResourceSet resources)
    {
        return new WorldMarketSite(
            new WorldSiteId("site"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            resources,
            InfiniteResources: [],
            VisitorIds: [],
            AiPriority: 3);
    }

    [Test]
    public void SuccessTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0));

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(1, 0, 0))
            .WithGlobals(new GlobalVariables { SabotageMarketMinTurns = 1, SabotageMarketMaxTurns = 3 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.SabotageMarket, 80))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefSabotageMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.SabotageMarket, null, null),
                new WorldMarketSabotageStartedEvent(site.Id, 2),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 }),
                Sites = before.Sites.SetItem(site.Id, site with { SabotageTurns = 2 })
            }));
    }

    [Test]
    public void DefaultTurnsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0));

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(0, 0, 0))
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.SabotageMarket, 80))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefSabotageMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.SabotageMarket, null, null),
                new WorldMarketSabotageStartedEvent(site.Id, 0),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            before with
            {
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 }),
                Sites = before.Sites.SetItem(site.Id, site with { SabotageTurns = 0 })
            }));
    }

    [Test]
    public void FailedRollTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0));

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(1, 80, 84))
            .WithGlobals(new GlobalVariables { SabotageMarketMinTurns = 1, SabotageMarketMaxTurns = 3 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.SabotageMarket, 80))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        WorldState before = engine.State;

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefSabotageMarketAction(new WorldPosition(4, 4))),
            [
                new WorldThiefActionFailedEvent(thiefStack.Id, WorldThiefActionType.SabotageMarket, null, null),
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
    public void AlreadySabotagedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0)) with { SabotageTurns = 2 };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables { SabotageMarketMinTurns = 1, SabotageMarketMaxTurns = 3 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.SabotageMarket, 80))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        engine.CheckCommandError(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefSabotageMarketAction(new WorldPosition(4, 4))),
            WorldCommandError.MarketSabotaged);
    }

    [Test]
    public void NoActionDefinitionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0));

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables { SabotageMarketMinTurns = 1, SabotageMarketMaxTurns = 3 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 70))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        engine.CheckCommandError(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefSabotageMarketAction(new WorldPosition(4, 4))),
            WorldCommandError.ThiefTargetInvalid);
    }

    [Test]
    public void NotAdjacentTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(6, 6), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0));

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables { SabotageMarketMinTurns = 1, SabotageMarketMaxTurns = 3 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.SabotageMarket, 80))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSite(site)
            .Build();

        engine.CheckCommandError(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefSabotageMarketAction(new WorldPosition(4, 4))),
            WorldCommandError.ThiefTargetInvalid);
    }

    [Test]
    public void StealTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 0, 0, 0)) with { SabotageTurns = 2 };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(0, 41, 0, 0))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700, SabotageMarketMinTurns = 1, SabotageMarketMaxTurns = 3 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 70))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.SabotageMarket, 80))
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
                Players = before.Players.SetItem(player.Id, player with { Resources = new WorldResourceSet(42, 0, 0, 0, 0, 0) }),
                Stacks = before.Stacks.SetItem(thiefStack.Id, thiefStack with { MovementPoints = 10 }),
                Sites = before.Sites.SetItem(site.Id, site with { Resources = new WorldResourceSet(458, 0, 0, 0, 0, 0) })
            }));
    }

    [Test]
    public void ReopenTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack thiefStack = ThiefStack(new WorldUnitId("thief"), player.Id, new WorldPosition(5, 4), thief);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 6);
        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0));

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(0, 0, 0))
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25)
                ],
                SabotageMarketMinTurns = 1,
                SabotageMarketMaxTurns = 3
            })
            .WithDefinition(thief)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.SabotageMarket, 80))
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(thiefStack)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldThiefActionCommand(thiefStack.Id, new WorldThiefSabotageMarketAction(new WorldPosition(4, 3))),
            [
                new WorldThiefActionSucceededEvent(thiefStack.Id, WorldThiefActionType.SabotageMarket, null, null),
                new WorldMarketSabotageStartedEvent(site.Id, 1),
                new WorldStackMovementConsumedEvent(thiefStack.Id, 10)
            ]);

        engine.CheckCommandError(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 2),
            WorldCommandError.MarketSabotaged);

        _ = engine.DispatchCommand(new WorldEndTurnCommand());

        engine.CheckCommand(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 2),
            [
                new WorldResourcesExchangedEvent(
                    site.Id,
                    stack.Id,
                    new WorldResourceSet(150, 0, 0, 0, 0, 0),
                    new WorldResourceSet(0, 0, 0, 50, 0, 0))
            ]);

        Assert.That(engine.State.Sites[site.Id], Is.EqualTo(site with
        {
            Resources = new WorldResourceSet(650, 0, 0, 50, 0, 0)
        }));
    }

    [Test]
    public void SabotageEndsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldMarketSite site = Site(new WorldResourceSet(500, 0, 0, 100, 0, 0)) with { SabotageTurns = 2 };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .Build();

        engine.CheckCommand(new WorldStartGameCommand(),
        [
            new WorldTurnStartingEvent(new WorldPlayerId(1)),
            new WorldTurnStartedEvent(new WorldPlayerId(1)),
            new WorldTurnResourcesGeneratedEvent(new WorldPlayerId(1), new WorldResourceSet(100, 25, 0, 0, 0, 0))
        ]);

        engine.CheckCommand(new WorldEndTurnCommand(),
        [
            new WorldTurnEndedEvent(new WorldPlayerId(1)),
            new WorldRoundEndedEvent(),
            new WorldRoundStartedEvent(),
            new WorldMarketSabotageTurnsDecreasedEvent(new WorldSiteId("site"), 1),
            new WorldTurnStartingEvent(new WorldPlayerId(1)),
            new WorldTurnStartedEvent(new WorldPlayerId(1)),
            new WorldTurnResourcesGeneratedEvent(new WorldPlayerId(1), new WorldResourceSet(100, 25, 0, 0, 0, 0))
        ]);

        engine.CheckCommand(new WorldEndTurnCommand(),
        [
            new WorldTurnEndedEvent(new WorldPlayerId(1)),
            new WorldRoundEndedEvent(),
            new WorldRoundStartedEvent(),
            new WorldMarketSabotageEndedEvent(new WorldSiteId("site")),
            new WorldTurnStartingEvent(new WorldPlayerId(1)),
            new WorldTurnStartedEvent(new WorldPlayerId(1)),
            new WorldTurnResourcesGeneratedEvent(new WorldPlayerId(1), new WorldResourceSet(100, 25, 0, 0, 0, 0))
        ]);

        engine.CheckCommand(new WorldEndTurnCommand(),
        [
            new WorldTurnEndedEvent(new WorldPlayerId(1)),
            new WorldRoundEndedEvent(),
            new WorldRoundStartedEvent(),
            new WorldTurnStartingEvent(new WorldPlayerId(1)),
            new WorldTurnStartedEvent(new WorldPlayerId(1)),
            new WorldTurnResourcesGeneratedEvent(new WorldPlayerId(1), new WorldResourceSet(100, 25, 0, 0, 0, 0))
        ]);

        Assert.That(engine.State.Sites[site.Id], Is.EqualTo(site with { SabotageTurns = 0 }));
    }
}
