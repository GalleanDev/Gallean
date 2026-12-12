using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineGetMarketInfoTests
{
    private static WorldStack Stack(WorldUnitId leaderId, WorldPlayerId ownerId, WorldPosition position, UnitDefinition leader)
    {
        return TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            ownerId,
            position,
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(leaderId, leader), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 6);
    }

    private static WorldMarketSite Site(
        WorldResourceSet resources,
        ImmutableSortedSet<WorldResourceType> infiniteResources)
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
    public void ExchangesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 100, 100, 0, 0),
            infiniteResources: [WorldResourceType.GroveMana]);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 500, WorldResourceType.RuneMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.DeathMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.GroveMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.LifeMana, 25, WorldResourceType.Gold, 25)
                ]
            })
            .WithDefinition(leaderDefinition)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        WorldGetMarketInfoCommand.Result result = engine.CheckCommand(
            new WorldGetMarketInfoCommand(stack.Id, site.Id, Count: 1),
            []);

        Assert.That(result, Is.EqualTo(new WorldGetMarketInfoCommand.Result(
        [
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.Gold,
                WorldResourceType.LifeMana,
                new WorldResourceSet(75, 0, 0, 0, 0, 0),
                new WorldResourceSet(0, 0, 0, 25, 0, 0),
                Error: null),
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.Gold,
                WorldResourceType.RuneMana,
                new WorldResourceSet(500, 0, 0, 0, 0, 0),
                new WorldResourceSet(0, 0, 25, 0, 0, 0),
                WorldCommandError.InsufficientResources),
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.Gold,
                WorldResourceType.DeathMana,
                new WorldResourceSet(75, 0, 0, 0, 0, 0),
                new WorldResourceSet(0, 25, 0, 0, 0, 0),
                WorldCommandError.MarketInsufficientResources),
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.Gold,
                WorldResourceType.GroveMana,
                new WorldResourceSet(75, 0, 0, 0, 0, 0),
                new WorldResourceSet(0, 0, 0, 0, 0, 25),
                Error: null),
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.LifeMana,
                WorldResourceType.Gold,
                new WorldResourceSet(0, 0, 0, 25, 0, 0),
                new WorldResourceSet(25, 0, 0, 0, 0, 0),
                WorldCommandError.InsufficientResources)
        ])));
    }

    [Test]
    public void NoRatesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        WorldGetMarketInfoCommand.Result result = engine.CheckCommand(
            new WorldGetMarketInfoCommand(stack.Id, site.Id, Count: 1),
            []);

        Assert.That(result, Is.EqualTo(new WorldGetMarketInfoCommand.Result([])));
    }

    [Test]
    public void OtherSiteTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldTrainerSite site = new(
            new WorldSiteId("site"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            VisitorIds: [],
            AiPriority: 3);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommandError(
            new WorldGetMarketInfoCommand(stack.Id, site.Id, Count: 1),
            WorldCommandError.SiteNotFound
        );
    }

    [Test]
    public void NotAtSiteTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(6, 6), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25)
                ]
            })
            .WithDefinition(leaderDefinition)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommandError(
            new WorldGetMarketInfoCommand(stack.Id, site.Id, Count: 1),
            WorldCommandError.StackNotAtSite
        );
    }

    [Test]
    public void ThiefTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition thiefDefinition = TestHelpers.SimpleThiefDefinition();

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack stack = Stack(new WorldUnitId("thief"), player.Id, new WorldPosition(4, 4), thiefDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25)
                ]
            })
            .WithDefinition(thiefDefinition)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommandError(
            new WorldGetMarketInfoCommand(stack.Id, site.Id, Count: 1),
            WorldCommandError.ThiefSiteVisitForbidden
        );
    }

    [Test]
    public void CountTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.LifeMana, 25, WorldResourceType.Gold, 25)
                ]
            })
            .WithDefinition(leaderDefinition)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        WorldGetMarketInfoCommand.Result result = engine.CheckCommand(
            new WorldGetMarketInfoCommand(stack.Id, site.Id, Count: 4),
            []);

        Assert.That(result, Is.EqualTo(new WorldGetMarketInfoCommand.Result(
        [
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.Gold,
                WorldResourceType.LifeMana,
                new WorldResourceSet(300, 0, 0, 0, 0, 0),
                new WorldResourceSet(0, 0, 0, 100, 0, 0),
                Error: null),
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.LifeMana,
                WorldResourceType.Gold,
                new WorldResourceSet(0, 0, 0, 100, 0, 0),
                new WorldResourceSet(100, 0, 0, 0, 0, 0),
                WorldCommandError.InsufficientResources)
        ])));
    }

    [Test]
    public void InvalidCountTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.LifeMana, 25, WorldResourceType.Gold, 25)
                ]
            })
            .WithDefinition(leaderDefinition)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        WorldGetMarketInfoCommand.Result result = engine.CheckCommand(
            new WorldGetMarketInfoCommand(stack.Id, site.Id, Count: 0),
            []);

        Assert.That(result, Is.EqualTo(new WorldGetMarketInfoCommand.Result(
        [
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.Gold,
                WorldResourceType.LifeMana,
                WorldResourceSet.Empty,
                WorldResourceSet.Empty,
                WorldCommandError.MarketExchangeInvalid),
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.LifeMana,
                WorldResourceType.Gold,
                WorldResourceSet.Empty,
                WorldResourceSet.Empty,
                WorldCommandError.MarketExchangeInvalid)
        ])));
    }

    [Test]
    public void SabotagedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []) with { SabotageTurns = 2 };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.LifeMana, 25, WorldResourceType.Gold, 25)
                ]
            })
            .WithDefinition(leaderDefinition)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        WorldGetMarketInfoCommand.Result result = engine.CheckCommand(
            new WorldGetMarketInfoCommand(stack.Id, site.Id, Count: 1),
            []);

        Assert.That(result, Is.EqualTo(new WorldGetMarketInfoCommand.Result(
        [
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.Gold,
                WorldResourceType.LifeMana,
                WorldResourceSet.Empty,
                WorldResourceSet.Empty,
                WorldCommandError.MarketSabotaged),
            new WorldGetMarketInfoCommand.Exchange(
                WorldResourceType.LifeMana,
                WorldResourceType.Gold,
                WorldResourceSet.Empty,
                WorldResourceSet.Empty,
                WorldCommandError.MarketSabotaged)
        ])));
    }
}
