namespace Gallean.Engine.Tests;

public sealed class WorldEngineGetRodInfoTests
{
    private static UnitDefinition RodLeaderDefinition()
    {
        return TestHelpers.SimpleUnitDefinition("rod-leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Rod,
            LeaderAbilities = LeaderAbility.Rod,
            Leadership = 1,
            MovementPoints = 20
        };
    }

    [Test]
    public void PositionsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 4);

        UnitDefinition rodLeaderDefinition = RodLeaderDefinition();
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("rod-leader"),
            player.Id,
            new WorldPosition(0, 1),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("rodLeader"), rodLeaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(rodLeaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        WorldGetRodInfoCommand.Result result = engine.CheckCommand(new WorldGetRodInfoCommand(stack.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetRodInfoCommand.Result(
            new WorldResourceSet(150, 0, 0, 0, 0, 0),
            null,
            [
                new WorldPosition(0, 0),
                new WorldPosition(1, 0),
                new WorldPosition(1, 1),
                new WorldPosition(0, 2),
                new WorldPosition(1, 2),
                new WorldPosition(2, 0),
                new WorldPosition(2, 1),
                new WorldPosition(2, 2),
                new WorldPosition(0, 3),
                new WorldPosition(1, 3),
                new WorldPosition(2, 3)
            ],
            [])));
    }

    [Test]
    public void UnaffordableTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 4);

        UnitDefinition rodLeaderDefinition = RodLeaderDefinition();
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = WorldResourceSet.Empty
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("rod-leader"),
            player.Id,
            new WorldPosition(0, 1),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("rodLeader"), rodLeaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(rodLeaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        WorldGetRodInfoCommand.Result result = engine.CheckCommand(new WorldGetRodInfoCommand(stack.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetRodInfoCommand.Result(new WorldResourceSet(150, 0, 0, 0, 0, 0), WorldCommandError.InsufficientResources, [], [])));
    }

    [Test]
    public void RemovePositionsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 3);

        UnitDefinition rodLeaderDefinition = RodLeaderDefinition();
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("rod-leader"),
            player1.Id,
            new WorldPosition(0, 1),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("rodLeader"), rodLeaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(rodLeaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithRod(new WorldRod(new WorldRodId("Rod0001"), player2.Id, new WorldPosition(1, 0)))
            .WithRod(new WorldRod(new WorldRodId("Rod0002"), player2.Id, new WorldPosition(3, 1)))
            .Build();

        WorldGetRodInfoCommand.Result result = engine.CheckCommand(new WorldGetRodInfoCommand(stack.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetRodInfoCommand.Result(
            new WorldResourceSet(150, 0, 0, 0, 0, 0),
            WorldCommandError.InsufficientResources,
            [],
            [new WorldPosition(1, 0)])));
    }

    [Test]
    public void NoMovementTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 3);

        UnitDefinition rodLeaderDefinition = RodLeaderDefinition();
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("rod-leader"),
            player1.Id,
            new WorldPosition(0, 1),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("rodLeader"), rodLeaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(rodLeaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithRod(new WorldRod(new WorldRodId("Rod0001"), player2.Id, new WorldPosition(1, 0)))
            .Build();

        WorldGetRodInfoCommand.Result result = engine.CheckCommand(new WorldGetRodInfoCommand(stack.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetRodInfoCommand.Result(new WorldResourceSet(150, 0, 0, 0, 0, 0), null, [], [])));
    }

    [Test]
    public void LeaderRequiredTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 4);

        UnitDefinition leaderDefinition = RodLeaderDefinition() with
        {
            LeaderCategory = UnitLeaderCategory.Fighter,
            LeaderAbilities = LeaderAbility.None
        };
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("leader"),
            player.Id,
            new WorldPosition(0, 1),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        WorldGetRodInfoCommand.Result result = engine.CheckCommand(new WorldGetRodInfoCommand(stack.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetRodInfoCommand.Result(new WorldResourceSet(150, 0, 0, 0, 0, 0), null, [], [])));
    }

    [Test]
    public void LeaderDeadTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 4);

        UnitDefinition rodLeaderDefinition = RodLeaderDefinition();
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("rod-leader"),
            player.Id,
            new WorldPosition(0, 1),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("rodLeader"), rodLeaderDefinition) with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(rodLeaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        WorldGetRodInfoCommand.Result result = engine.CheckCommand(new WorldGetRodInfoCommand(stack.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetRodInfoCommand.Result(new WorldResourceSet(150, 0, 0, 0, 0, 0), null, [], [])));
    }

    [Test]
    public void SpacingTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 1);

        UnitDefinition rodLeaderDefinition = RodLeaderDefinition();
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("rod-leader"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("rodLeader"), rodLeaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(rodLeaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithRod(new WorldRod(new WorldRodId("Rod0001"), player.Id, new WorldPosition(6, 0)))
            .Build();

        WorldGetRodInfoCommand.Result result = engine.CheckCommand(new WorldGetRodInfoCommand(stack.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetRodInfoCommand.Result(
            new WorldResourceSet(150, 0, 0, 0, 0, 0),
            null,
            [new WorldPosition(1, 0), new WorldPosition(2, 0), new WorldPosition(3, 0)],
            [])));
    }
}
