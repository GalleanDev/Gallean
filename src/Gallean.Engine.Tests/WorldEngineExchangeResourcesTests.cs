using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineExchangeResourcesTests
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
    public void SuccessTest()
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

        engine.CheckCommand(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 2),
            [
                new WorldResourcesExchangedEvent(
                    site.Id,
                    stack.Id,
                    new WorldResourceSet(150, 0, 0, 0, 0, 0),
                    new WorldResourceSet(0, 0, 0, 50, 0, 0))
            ]
        );

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Resources = new WorldResourceSet(150, 0, 0, 50, 0, 0)
                }),
                Sites = engine.State.Sites.SetItem(site.Id, site with
                {
                    Resources = new WorldResourceSet(650, 0, 0, 50, 0, 0)
                })
            }));
    }

    [Test]
    public void InfiniteMarketResourceTest()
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
            new WorldResourceSet(500, 0, 0, 0, 0, 0),
            infiniteResources: [WorldResourceType.LifeMana]);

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

        engine.CheckCommand(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 2),
            [
                new WorldResourcesExchangedEvent(
                    site.Id,
                    stack.Id,
                    new WorldResourceSet(150, 0, 0, 0, 0, 0),
                    new WorldResourceSet(0, 0, 0, 50, 0, 0))
            ]
        );

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Resources = new WorldResourceSet(150, 0, 0, 50, 0, 0)
                }),
                Sites = engine.State.Sites.SetItem(site.Id, site with
                {
                    Resources = new WorldResourceSet(650, 0, 0, 0, 0, 0)
                })
            }));
    }

    [Test]
    public void InfinitePlayerResourceTest()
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
            infiniteResources: [WorldResourceType.Gold]);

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

        engine.CheckCommand(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 2),
            [
                new WorldResourcesExchangedEvent(
                    site.Id,
                    stack.Id,
                    new WorldResourceSet(150, 0, 0, 0, 0, 0),
                    new WorldResourceSet(0, 0, 0, 50, 0, 0))
            ]
        );

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Resources = new WorldResourceSet(150, 0, 0, 50, 0, 0)
                }),
                Sites = engine.State.Sites.SetItem(site.Id, site with
                {
                    Resources = new WorldResourceSet(500, 0, 0, 50, 0, 0)
                })
            }));
    }

    [Test]
    public void ResourceLimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(9999, 0, 0, 9990, 0, 0)
        };

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(9990, 0, 0, 100, 0, 0),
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

        engine.CheckCommand(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 1),
            [
                new WorldResourcesExchangedEvent(
                    site.Id,
                    stack.Id,
                    new WorldResourceSet(75, 0, 0, 0, 0, 0),
                    new WorldResourceSet(0, 0, 0, 25, 0, 0))
            ]
        );

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Resources = new WorldResourceSet(9924, 0, 0, 9999, 0, 0)
                }),
                Sites = engine.State.Sites.SetItem(site.Id, site with
                {
                    Resources = new WorldResourceSet(9999, 0, 0, 75, 0, 0)
                })
            }));
    }

    [Test]
    public void DiscountTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);
        UnitModifierDefinition discount = TestHelpers.SimpleModifier("discount") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { PurchaseDiscountPercent = 10 }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(
                    TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(discount.Id)] },
                    GridPosition.FrontBottom,
                    false)
                .Build(),
            movementPoints: 6);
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
            .WithDefinition(discount)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Undead, new GlobalTextId("Undead Hordes"), WorldMapTerrain.Undead))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithSite(site)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 1),
            [
                new WorldResourcesExchangedEvent(
                    site.Id,
                    stack.Id,
                    new WorldResourceSet(75, 0, 0, 0, 0, 0),
                    new WorldResourceSet(0, 0, 0, 25, 0, 0))
            ]
        );

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Resources = new WorldResourceSet(225, 0, 0, 25, 0, 0)
                }),
                Sites = engine.State.Sites.SetItem(site.Id, site with
                {
                    Resources = new WorldResourceSet(575, 0, 0, 75, 0, 0)
                })
            }));
    }

    [Test]
    public void NotAvailableTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 100, 0, 0)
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
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.LifeMana, WorldResourceType.Gold, Count: 1),
            WorldCommandError.MarketExchangeNotAvailable
        );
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

        engine.CheckCommandError(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 1),
            WorldCommandError.MarketExchangeNotAvailable
        );
    }

    [Test]
    public void InsufficientResourcesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(149, 0, 0, 0, 0, 0)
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
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 2),
            WorldCommandError.InsufficientResources
        );
    }

    [Test]
    public void MarketInsufficientResourcesTest()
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
            new WorldResourceSet(500, 0, 0, 49, 0, 0),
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
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 2),
            WorldCommandError.MarketInsufficientResources
        );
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
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 0),
            WorldCommandError.MarketExchangeInvalid
        );

        engine.CheckCommandError(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: -1),
            WorldCommandError.MarketExchangeInvalid
        );

        engine.CheckCommandError(
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 10000),
            WorldCommandError.MarketExchangeInvalid
        );
    }

    [Test]
    public void SiteNotFoundTest()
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
            new WorldExchangeResourcesCommand(stack.Id, new WorldSiteId("missing"), WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 1),
            WorldCommandError.SiteNotFound
        );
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
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 1),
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
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 1),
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
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 1),
            WorldCommandError.ThiefSiteVisitForbidden
        );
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
            new WorldExchangeResourcesCommand(stack.Id, site.Id, WorldResourceType.Gold, WorldResourceType.LifeMana, Count: 2),
            WorldCommandError.MarketSabotaged
        );
    }

}
