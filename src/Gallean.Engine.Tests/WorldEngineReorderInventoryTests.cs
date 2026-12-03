namespace Gallean.Engine.Tests;

public sealed class WorldEngineReorderInventoryTests
{
    [Test]
    public void StackTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^..."
        ]);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);

        WorldItem potion = new(new WorldItemId("Potion"), new ItemDefinitionId("potion"), Charges: null);
        WorldItem scroll = new(new WorldItemId("Scroll"), new ItemDefinitionId("scroll"), Charges: null);
        WorldItem orb = new(new WorldItemId("Orb"), new ItemDefinitionId("orb"), Charges: null);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("stack1"),
                player.Id,
                new WorldPosition(3, 3),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), new GridPosition(0, 0), false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potion, scroll, orb])
            };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldReorderInventoryCommand(new WorldUnitGroup.Stack(stack.Id), [orb.Id, scroll.Id, potion.Id]),
            [new WorldInventoryReorderedEvent(new WorldUnitGroup.Stack(stack.Id), new WorldInventory([orb, scroll, potion]))]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Stacks = engine.State.Stacks.SetItem(stack.Id, stack with
                {
                    MovementPoints = 10,
                    Inventory = new WorldInventory([orb, scroll, potion])
                })
            }));

        engine.CheckCommand(
            new WorldReorderInventoryCommand(new WorldUnitGroup.Stack(stack.Id), [orb.Id, scroll.Id, potion.Id]),
            []);
    }

    [Test]
    public void CityTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^..."
        ]);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Undead, 1),
            WorldResourceSet.Empty);

        WorldItem potion = new(new WorldItemId("Potion"), new ItemDefinitionId("potion"), Charges: null);
        WorldItem scroll = new(new WorldItemId("Scroll"), new ItemDefinitionId("scroll"), Charges: null);

        WorldCity city = TestHelpers.SimpleCity(
                new WorldFortificationId("city1"),
                cityDefinition,
                player.Id,
                new WorldPosition(3, 3),
                UnitGrid<WorldUnit>.Empty) with
            {
                Inventory = new WorldInventory([potion, scroll])
            };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldReorderInventoryCommand(new WorldUnitGroup.Fortification(city.Id), [scroll.Id, potion.Id]),
            [new WorldInventoryReorderedEvent(new WorldUnitGroup.Fortification(city.Id), new WorldInventory([scroll, potion]))]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Fortifications = engine.State.Fortifications.SetItem(city.Id, city with
                {
                    Inventory = new WorldInventory([scroll, potion])
                })
            }));
    }

    [Test]
    public void ValidationTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^..."
        ]);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldPlayer otherPlayer = player with
        {
            Id = new WorldPlayerId(2)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Undead, 1),
            WorldResourceSet.Empty);

        WorldItem potion = new(new WorldItemId("Potion"), new ItemDefinitionId("potion"), Charges: null);
        WorldItem scroll = new(new WorldItemId("Scroll"), new ItemDefinitionId("scroll"), Charges: null);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("stack1"),
                player.Id,
                new WorldPosition(3, 3),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), new GridPosition(0, 0), false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potion, scroll])
            };

        WorldStack enemyStack = TestHelpers.SimpleStack(
                new WorldStackId("stack2"),
                otherPlayer.Id,
                new WorldPosition(1, 1),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(TestHelpers.SimpleUnit(new WorldUnitId("enemyLeader"), leaderDefinition), new GridPosition(0, 0), false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potion, scroll])
            };

        WorldCity enemyCity = TestHelpers.SimpleCity(
            new WorldFortificationId("city1"),
            cityDefinition,
            otherPlayer.Id,
            new WorldPosition(4, 3),
            UnitGrid<WorldUnit>.Empty);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(otherPlayer.LordId, otherPlayer.Race, LordCategory.Warrior))
            .WithPlayer(otherPlayer)
            .WithStack(stack)
            .WithStack(enemyStack)
            .WithCity(enemyCity)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommandError(
            new WorldReorderInventoryCommand(new WorldUnitGroup.Stack(new WorldStackId("missing")), [scroll.Id, potion.Id]),
            WorldCommandError.StackNotFound);

        engine.CheckCommandError(
            new WorldReorderInventoryCommand(new WorldUnitGroup.Stack(enemyStack.Id), [scroll.Id, potion.Id]),
            WorldCommandError.StackNotFound);

        engine.CheckCommandError(
            new WorldReorderInventoryCommand(new WorldUnitGroup.Fortification(enemyCity.Id), []),
            WorldCommandError.GarrisonNotFound);

        engine.CheckCommandError(
            new WorldReorderInventoryCommand(new WorldUnitGroup.Stack(stack.Id), [scroll.Id]),
            WorldCommandError.ItemNotFound);

        engine.CheckCommandError(
            new WorldReorderInventoryCommand(new WorldUnitGroup.Stack(stack.Id), [scroll.Id, scroll.Id]),
            WorldCommandError.ItemNotFound);

        engine.CheckCommandError(
            new WorldReorderInventoryCommand(new WorldUnitGroup.Stack(stack.Id), [scroll.Id, new WorldItemId("Missing")]),
            WorldCommandError.ItemNotFound);
    }
}
