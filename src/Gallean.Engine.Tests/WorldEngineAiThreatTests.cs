using Gallean.Common;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineAiThreatTests
{
    private static UnitDefinition Leader(string id, int hitpoints, int damage)
    {
        return TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition(id, maxHitpoints: hitpoints, initiative: 50, damage: damage),
            movementPoints: 6, leadership: 6);
    }

    private static WorldStack LeaderStack(WorldUnitId leaderId, string id, WorldPlayerId ownerId, WorldPosition position, UnitDefinition leader, int hitpoints)
    {
        return TestHelpers.SimpleStack(
            new WorldStackId(id),
            ownerId,
            position,
            new UnitGrid<WorldUnit>.Builder().Place(TestHelpers.SimpleUnit(leaderId, leader) with { Hitpoints = hitpoints }, GridPosition.FrontBottom, false).Build(),
            movementPoints: 6);
    }

    private static WorldBag Bag(WorldPosition position)
    {
        return new WorldBag(
            Id: new WorldBagId("Bag"),
            Position: position,
            Variant: new WorldObjectVariant(0),
            Inventory: new WorldInventory([new WorldItem(new WorldItemId("BagItem"), new ItemDefinitionId("item"), Charges: null)]),
            AiPriority: 3);
    }

    [Test]
    public void RouteTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(6, 0), foe, hitpoints: 100);
        WorldBag bag = Bag(new WorldPosition(11, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.Empty);
    }

    [Test]
    public void TargetTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(6, 0), foe, hitpoints: 100);
        WorldBag bag = Bag(new WorldPosition(9, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.Empty);
    }

    [Test]
    public void MatchedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 100, damage: 50);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 100);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(6, 0), foe, hitpoints: 100);
        WorldBag bag = Bag(new WorldPosition(11, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.EqualTo(["[P1 1000] Move Own -> (3, 0)"]));
    }

    [Test]
    public void AiTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(6, 0), foe, hitpoints: 100);
        WorldBag bag = Bag(new WorldPosition(11, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.EqualTo(["[P1 1000] Move Own -> (3, 2)"]));
    }

    [Test]
    public void UnreachableTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "............",
            "^^^^^^^^^^^^",
            "............"
        ]);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(6, 0), foe, hitpoints: 100);
        WorldBag bag = Bag(new WorldPosition(11, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.EqualTo(["[P1 1000] Move Own -> (3, 2)"]));
    }

    [Test]
    public void HealTest()
    {
        WorldMap map = TestHelpers.SimpleMap(14, 6);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(8, 5), own, hitpoints: 5);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(8, 1), foe, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player1.Id, new WorldPosition(4, 4), UnitGrid<WorldUnit>.Empty))
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.EqualTo(["[P1 1000] Move Own -> (4, 4)", "[P3 1000] AutoFit Own"]));
    }

    [Test]
    public void ExploreTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true, FogOfWar = TestHelpers.BuildFogOfWar(["..........??", "..........??", "..........??"]) };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(6, 0), foe, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.Empty);
    }

    [Test]
    public void RodTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 100, damage: 10) with
        {
            LeaderCategory = UnitLeaderCategory.Rod,
            LeaderAbilities = LeaderAbility.Rod
        };
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 1), own, hitpoints: 100);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(6, 1), foe, hitpoints: 100);
        WorldResourceNode node = new(new WorldResourceNodeId("node"), new WorldPosition(4, 1), WorldResourceType.Gold, AiPriority: 3);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithResourceNode(node)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.Empty);
    }

    [Test]
    public void LaterTurnTest()
    {
        WorldMap map = TestHelpers.SimpleMap(18, 3);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(10, 0), foe, hitpoints: 100);
        WorldBag bag = Bag(new WorldPosition(17, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.Empty);
    }

    [Test]
    public void BagTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(5, 0), foe, hitpoints: 100);
        WorldBag bag = Bag(new WorldPosition(2, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.Empty);
    }

    [Test]
    public void LeaveTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(3, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(6, 0), foe, hitpoints: 100);
        WorldBag bag = Bag(new WorldPosition(0, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleItemDefinition(new ItemDefinitionId("item"), ItemCategory.Valuable))
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.EqualTo(["[P2 760] Move Own -> (0, 2)"]));
    }

    [Test]
    public void RetreatTest()
    {
        WorldMap map = TestHelpers.SimpleMap(14, 6);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(8, 5), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(8, 1), foe, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player1.Id, new WorldPosition(4, 4), UnitGrid<WorldUnit>.Empty))
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.EqualTo(["[P1 1000] Move Own -> (4, 4)", "[P3 1000] AutoFit Own"]));
    }

    [Test]
    public void DistantTest()
    {
        WorldMap map = TestHelpers.SimpleMap(20, 6);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(16, 5), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(8, 1), foe, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player1.Id, new WorldPosition(4, 4), UnitGrid<WorldUnit>.Empty))
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.Empty);
    }

    [Test]
    public void GuardTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map) with { IsAi = true };

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(5, 0), foe, hitpoints: 100) with { Order = WorldStackOrder.Guard.Instance };
        WorldBag bag = Bag(new WorldPosition(3, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleItemDefinition(new ItemDefinitionId("item"), ItemCategory.Valuable))
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.Empty);
    }

    [Test]
    public void StandTest()
    {
        WorldMap map = TestHelpers.SimpleMap(12, 3);

        UnitDefinition own = Leader("own", hitpoints: 10, damage: 5);
        UnitDefinition foe = Leader("foe", hitpoints: 100, damage: 50);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map) with { IsAi = true };

        WorldStack ownStack = LeaderStack(new WorldUnitId("ownLeader"), "Own", player1.Id, new WorldPosition(0, 2), own, hitpoints: 10);
        WorldStack foeStack = LeaderStack(new WorldUnitId("foeLeader"), "Foe", player2.Id, new WorldPosition(5, 0), foe, hitpoints: 100) with { Order = WorldStackOrder.Stand.Instance };
        WorldBag bag = Bag(new WorldPosition(3, 2));

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(own)
            .WithDefinition(foe)
            .WithDefinition(TestHelpers.SimpleItemDefinition(new ItemDefinitionId("item"), ItemCategory.Valuable))
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(ownStack)
            .WithStack(foeStack)
            .WithBag(bag)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.EqualTo(["[P2 760] Move Own -> (3, 2)"]));
    }
}
