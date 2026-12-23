namespace Gallean.Engine.Tests;

public sealed class WorldEngineGetPlayerInfoTests
{
    [Test]
    public void SimpleTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".UU",
            "...",
            ".R."
        ]);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithResourceNode(new WorldResourceNode(
                new WorldResourceNodeId("node1"),
                new WorldPosition(1, 0),
                WorldResourceType.Gold,
                AiPriority: 3))
            .WithResourceNode(new WorldResourceNode(
                new WorldResourceNodeId("node2"),
                new WorldPosition(2, 0),
                WorldResourceType.RuneMana,
                AiPriority: 3))
            .WithResourceNode(new WorldResourceNode(
                new WorldResourceNodeId("node3"),
                new WorldPosition(1, 2),
                WorldResourceType.InfernalMana,
                AiPriority: 3))
            .WithResourceNode(new WorldResourceNode(
                new WorldResourceNodeId("node4"),
                new WorldPosition(0, 0),
                WorldResourceType.LifeMana,
                AiPriority: 3))
            .Build();

        WorldGetPlayerInfoCommand.Result result = engine.CheckCommand(new WorldGetPlayerInfoCommand(player1.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetPlayerInfoCommand.Result(
            TotalIncome: new WorldResourceSet(150, 25, 50, 0, 0, 0),
            CapitalIncome: new WorldResourceSet(100, 25, 0, 0, 0, 0),
            CitiesIncome: WorldResourceSet.Empty,
            ResourceNodesIncome: new WorldResourceSet(50, 0, 50, 0, 0, 0),
            PurchasableUnitIds: [])));
    }

    [Test]
    public void EasyTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".U.",
            "...",
            ".R."
        ]);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Easy)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithResourceNode(new WorldResourceNode(
                new WorldResourceNodeId("node1"),
                new WorldPosition(1, 0),
                WorldResourceType.Gold,
                AiPriority: 3))
            .Build();

        WorldGetPlayerInfoCommand.Result result = engine.CheckCommand(new WorldGetPlayerInfoCommand(player1.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetPlayerInfoCommand.Result(
            TotalIncome: new WorldResourceSet(195, 32, 0, 0, 0, 0),
            CapitalIncome: new WorldResourceSet(130, 32, 0, 0, 0, 0),
            CitiesIncome: WorldResourceSet.Empty,
            ResourceNodesIncome: new WorldResourceSet(65, 0, 0, 0, 0, 0),
            PurchasableUnitIds: [])));
    }

    [Test]
    public void ScenarioVariablesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Neutral, 2), WorldResourceSet.Empty);
        WorldCity city1 = TestHelpers.SimpleCity(new WorldFortificationId("city1"), cityDefinition, player1.Id, new WorldPosition(3, 3), UnitGrid<WorldUnit>.Empty);
        WorldCity city2 = TestHelpers.SimpleCity(new WorldFortificationId("city2"), cityDefinition, player1.Id, new WorldPosition(8, 3), UnitGrid<WorldUnit>.Empty);
        WorldCity city3 = TestHelpers.SimpleCity(new WorldFortificationId("city3"), cityDefinition, player2.Id, new WorldPosition(3, 8), UnitGrid<WorldUnit>.Empty);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Easy)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithDefinition(cityDefinition)
            .WithCity(city1)
            .WithCity(city2)
            .WithCity(city3)
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(1), "HORDES_TIER_0_CITY_INCOME", 600))
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(2), "TIER_2_CITY_INCOME", 10))
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(3), "HORDES_TIER_2_CITY_INCOME", 5))
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(4), "LEGIONS_TIER_0_CITY_INCOME", -500))
            .Build();

        WorldGetPlayerInfoCommand.Result result1 = engine.CheckCommand(new WorldGetPlayerInfoCommand(player1.Id), []);
        WorldGetPlayerInfoCommand.Result result2 = engine.CheckCommand(new WorldGetPlayerInfoCommand(player2.Id), []);

        Assert.That(result1, Is.EqualTo(new WorldGetPlayerInfoCommand.Result(
            TotalIncome: new WorldResourceSet(760, 32, 0, 0, 0, 0),
            CapitalIncome: new WorldResourceSet(730, 32, 0, 0, 0, 0),
            CitiesIncome: new WorldResourceSet(30, 0, 0, 0, 0, 0),
            ResourceNodesIncome: WorldResourceSet.Empty,
            PurchasableUnitIds: [])));
        Assert.That(result2, Is.EqualTo(new WorldGetPlayerInfoCommand.Result(
            TotalIncome: new WorldResourceSet(0, 0, 0, 0, 32, 0),
            CapitalIncome: new WorldResourceSet(-370, 0, 0, 0, 32, 0),
            CitiesIncome: new WorldResourceSet(10, 0, 0, 0, 0, 0),
            ResourceNodesIncome: WorldResourceSet.Empty,
            PurchasableUnitIds: [])));
    }
}
