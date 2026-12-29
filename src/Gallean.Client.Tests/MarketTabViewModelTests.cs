using System.Collections.Immutable;
using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class MarketTabViewModelTests
{
    private static WorldStack Stack(WorldUnitId leaderId, WorldPlayerId ownerId, WorldPosition position, UnitDefinition leader)
    {
        return TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            ownerId,
            position,
            new UnitGrid<WorldUnit>.Builder()
                .Place(new WorldUnit(leaderId, leader.Id, leader.MaxHitpoints, 0, leader.Level, [], null, false), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);
    }

    private static WorldMarketSite Site(
        WorldResourceSet resources,
        ImmutableSortedSet<WorldResourceType> infiniteResources)
    {
        return new WorldMarketSite(
            new WorldSiteId("market"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Crossroads Market"),
            GreetingTextId: new ScenarioTextId("Everything has its price, traveller."),
            resources,
            infiniteResources,
            VisitorIds: [],
            AiPriority: 3);
    }

    private static IReadOnlyList<string> FormatResources(IReadOnlyList<MarketResourceItemViewModel> resources)
    {
        List<string> rows = [];

        foreach (MarketResourceItemViewModel resource in resources)
        {
            rows.Add($"{resource.Resource.Value} {resource.Resource.Name.ToLowerInvariant()} | {FormatSelection(resource.IsSelected)}");
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatExchanges(IReadOnlyList<MarketExchangeItemViewModel> exchanges)
    {
        List<string> rows = [];

        foreach (MarketExchangeItemViewModel exchange in exchanges)
        {
            rows.Add($"{FormatPrice(Assert.NotNull(exchange.Status.Price))} -> {FormatPrice(exchange.Resources)} | {exchange.StockText.Text} | {FormatAvailability(exchange.Status)} | {FormatSelection(exchange.IsSelected)}");
        }

        return rows;
    }

    private static string FormatOffer(MarketOfferViewModel offer)
    {
        return $"{FormatPrice(Assert.NotNull(offer.Status.Price))} -> {FormatPrice(offer.Resources)} | {FormatAvailability(offer.Status)}";
    }

    private static string FormatEnabled(bool isEnabled)
    {
        if (isEnabled)
        {
            return "enabled";
        }
        else
        {
            return "disabled";
        }
    }

    private static string FormatPrice(OfferPriceViewModel price)
    {
        List<string> items = [];

        foreach (OfferPriceItemViewModel item in price.Items)
        {
            if (item.IsUnaffordable)
            {
                items.Add($"{item.Resource.Value} {item.Resource.Name.ToLowerInvariant()} (unaffordable)");
            }
            else
            {
                items.Add($"{item.Resource.Value} {item.Resource.Name.ToLowerInvariant()}");
            }
        }

        return string.Join(", ", items);
    }

    private static string FormatAvailability(OfferStatusViewModel status)
    {
        if (status.IsAvailable)
        {
            return "available";
        }
        else if (status.UnavailableReason is null)
        {
            return "unavailable";
        }
        else
        {
            return $"unavailable: {status.UnavailableReason}";
        }
    }

    private static string FormatSelection(bool isSelected)
    {
        if (isSelected)
        {
            return "selected";
        }
        else
        {
            return "not selected";
        }
    }

    private static MarketTabViewModel BuildScreen(GameSession session, IEngineContext engine, WorldSiteId siteId, WorldStackId stackId)
    {
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Site, null, ScreenMusic.Keep, null, owner => new MarketTabViewModel(gameModel, gameViewModel, owner, siteId, stackId));

        return Assert.IsOfType<MarketTabViewModel>(management.Tab);
    }

    [Test]
    public async Task ExchangeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.LifeMana, 30, WorldResourceType.Gold, 20)
                ]
            })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MarketTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(screen.SiteTitle, Is.EqualTo("Crossroads Market"));
        Assert.That(screen.SiteGreeting, Is.EqualTo("Everything has its price, traveller."));
        Assert.That(FormatResources(screen.Resources), Is.EqualTo([
            "300 gold | selected",
            "0 life mana | not selected"
        ]));
        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "75 gold -> 25 life mana | In stock: 100 | available | not selected"
        ]));
        Assert.That(screen.Offer, Is.Null);

        screen.Exchanges[0].SelectCommand.Execute(null);

        Assert.That(screen.CountText, Is.EqualTo("1"));
        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("75 gold -> 25 life mana | available"));
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("enabled"));
        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "75 gold -> 25 life mana | In stock: 100 | available | selected"
        ]));

        screen.IncreaseCountCommand.Execute(null);

        Assert.That(screen.CountText, Is.EqualTo("2"));
        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("150 gold -> 50 life mana | available"));

        await screen.ExchangeCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Players[player.Id].Resources, Is.EqualTo(new WorldResourceSet(150, 0, 0, 50, 0, 0)));
        Assert.That(session.World.State.Sites[site.Id], Is.EqualTo(site with
        {
            Resources = new WorldResourceSet(650, 0, 0, 50, 0, 0)
        }));
        Assert.That(screen.CountText, Is.EqualTo("2"));
        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("150 gold -> 50 life mana | available"));
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("enabled"));
        Assert.That(FormatResources(screen.Resources), Is.EqualTo([
            "150 gold | selected",
            "50 life mana | not selected"
        ]));
        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "75 gold -> 25 life mana | In stock: 50 | available | selected"
        ]));
    }

    [Test]
    public void SelectionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 90, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.LifeMana, 30, WorldResourceType.Gold, 20)
                ]
            })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MarketTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        screen.Exchanges[0].SelectCommand.Execute(null);
        screen.CountText = "3";

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("225 gold -> 75 life mana | available"));
        Assert.That(FormatEnabled(screen.DecreaseCountCommand.CanExecute(null)), Is.EqualTo("enabled"));

        screen.DecreaseCountCommand.Execute(null);

        Assert.That(screen.CountText, Is.EqualTo("2"));
        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("150 gold -> 50 life mana | available"));

        screen.Resources[1].SelectCommand.Execute(null);

        Assert.That(screen.CountText, Is.EqualTo("1"));
        Assert.That(screen.Offer, Is.Null);
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));
        Assert.That(FormatResources(screen.Resources), Is.EqualTo([
            "300 gold | not selected",
            "90 life mana | selected"
        ]));
        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "30 life mana -> 20 gold | In stock: 500 | available | not selected"
        ]));

        screen.Exchanges[0].SelectCommand.Execute(null);
        screen.Resources[1].SelectCommand.Execute(null);

        Assert.That(screen.CountText, Is.EqualTo("1"));
        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("30 life mana -> 20 gold | available"));
        Assert.That(FormatEnabled(screen.DecreaseCountCommand.CanExecute(null)), Is.EqualTo("disabled"));
        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "30 life mana -> 20 gold | In stock: 500 | available | selected"
        ]));

        screen.Exchanges[0].SelectCommand.Execute(null);

        Assert.That(screen.Offer, Is.Null);
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));
        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "30 life mana -> 20 gold | In stock: 500 | available | not selected"
        ]));
    }

    [Test]
    public void InsufficientResourcesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(100, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25)
                ]
            })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MarketTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        screen.Exchanges[0].SelectCommand.Execute(null);

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("75 gold -> 25 life mana | available"));

        screen.IncreaseCountCommand.Execute(null);

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("150 gold (unaffordable) -> 50 life mana | unavailable: Not enough resources"));
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));
        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "75 gold -> 25 life mana | In stock: 100 | available | selected"
        ]));
    }

    [Test]
    public void MarketInsufficientResourcesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 10, 0, 30, 0, 0),
            infiniteResources: []);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25),
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 50, WorldResourceType.DeathMana, 40)
                ]
            })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MarketTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "75 gold -> 25 life mana | In stock: 30 | available | not selected",
            "50 gold -> 40 death mana | In stock: 10 | unavailable: The market does not have enough of this resource | not selected"
        ]));

        screen.Exchanges[0].SelectCommand.Execute(null);
        screen.IncreaseCountCommand.Execute(null);

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("150 gold -> 50 life mana | unavailable: The market does not have enough of this resource"));
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));
    }

    [Test]
    public async Task UnlimitedStockTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 0, 0, 0),
            infiniteResources: [WorldResourceType.LifeMana]);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25)
                ]
            })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MarketTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "75 gold -> 25 life mana | In stock: unlimited | available | not selected"
        ]));

        screen.Exchanges[0].SelectCommand.Execute(null);
        screen.CountText = "4";

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("300 gold -> 100 life mana | available"));

        await screen.ExchangeCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Players[player.Id].Resources, Is.EqualTo(new WorldResourceSet(0, 0, 0, 100, 0, 0)));
        Assert.That(session.World.State.Sites[site.Id], Is.EqualTo(site with
        {
            Resources = new WorldResourceSet(800, 0, 0, 0, 0, 0)
        }));

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("300 gold (unaffordable) -> 100 life mana | unavailable: Not enough resources"));
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));
        Assert.That(FormatExchanges(screen.Exchanges), Is.EqualTo([
            "75 gold (unaffordable) -> 25 life mana | In stock: unlimited | unavailable | selected"
        ]));
    }

    [Test]
    public void InvalidCountTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25)
                ]
            })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MarketTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        screen.Exchanges[0].SelectCommand.Execute(null);
        screen.CountText = "0";

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("0 gold -> 0 gold | unavailable: This amount cannot be exchanged"));
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));
        Assert.That(FormatEnabled(screen.DecreaseCountCommand.CanExecute(null)), Is.EqualTo("disabled"));

        screen.IncreaseCountCommand.Execute(null);

        Assert.That(screen.CountText, Is.EqualTo("1"));
        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("75 gold -> 25 life mana | available"));

        screen.CountText = "10000";

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("0 gold -> 0 gold | unavailable: This amount cannot be exchanged"));
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));

        screen.CountText = "2-";

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("0 gold -> 0 gold | unavailable: This amount cannot be exchanged"));
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));
        Assert.That(FormatEnabled(screen.DecreaseCountCommand.CanExecute(null)), Is.EqualTo("disabled"));

        screen.CountText = string.Empty;

        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("0 gold -> 0 gold | unavailable: This amount cannot be exchanged"));
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));

        screen.IncreaseCountCommand.Execute(null);

        Assert.That(screen.CountText, Is.EqualTo("1"));
        Assert.That(FormatOffer(Assert.NotNull(screen.Offer)), Is.EqualTo("75 gold -> 25 life mana | available"));
    }

    [Test]
    public void NoExchangesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MarketTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(FormatResources(screen.Resources), Is.Empty);
        Assert.That(FormatExchanges(screen.Exchanges), Is.Empty);
        Assert.That(screen.ExchangesHint, Is.EqualTo("The market offers no exchanges."));
        Assert.That(screen.Offer, Is.Null);
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));
    }

    [Test]
    public void SabotagedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 4);

        WorldStack stack = Stack(new WorldUnitId("leader"), player.Id, new WorldPosition(4, 4), leaderDefinition);
        WorldMarketSite site = Site(
            new WorldResourceSet(500, 0, 0, 100, 0, 0),
            infiniteResources: []) with
        {
            SabotageTurns = 2
        };

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(new GlobalVariables
            {
                MarketExchangeRates =
                [
                    new WorldResourceExchangeRate(WorldResourceType.Gold, 75, WorldResourceType.LifeMana, 25)
                ]
            })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRace(TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human))
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        MarketTabViewModel screen = BuildScreen(session, engine, site.Id, stack.Id);

        Assert.That(FormatResources(screen.Resources), Is.Empty);
        Assert.That(FormatExchanges(screen.Exchanges), Is.Empty);
        Assert.That(screen.ExchangesHint, Is.EqualTo("The market is closed due to sabotage"));
        Assert.That(screen.Offer, Is.Null);
        Assert.That(FormatEnabled(screen.ExchangeCommand.CanExecute(null)), Is.EqualTo("disabled"));
    }
}
