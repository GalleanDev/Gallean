using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class WorldFortificationInfoViewModelTests
{
    private static IReadOnlyList<string> FormatLines(IReadOnlyList<TextSpans> lines)
    {
        List<string> rows = [];

        foreach (TextSpans line in lines)
        {
            rows.Add(line.Text);
        }

        return rows;
    }

    [Test]
    public void CapitalTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 5);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldCapital capital = new(
            Id: new WorldFortificationId("capital"),
            NameTextId: new ScenarioTextId("Trent"),
            OwnerId: player.Id,
            Footprint: new WorldFootprint(new WorldPosition(0, 0), 5, 5),
            Garrison: UnitGrid<WorldUnit>.Empty,
            Inventory: WorldInventory.Empty,
            AiPriority: 1,
            CapturedById: null);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .BuildSession();

        WorldFortificationInfoViewModel info = WorldFortificationInfoViewModel.CreateCapital(
            session.World.State,
            player.Id,
            capital,
            null,
            engine.Definitions,
            TestGameTextProvider.Instance,
            engine.UnitStats);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Title, Is.EqualTo("Trent"));
            Assert.That(FormatLines(info.Lines), Is.EqualTo(["City level: Capital", "Owner: Empire", "Hit point regeneration per turn: 35%"]));
            Assert.That(info.VisitingStackTitle, Is.Null);
            Assert.That(info.VisitingStack.Units, Is.Empty);
            Assert.That(info.Note, Is.Null);
            Assert.That(info.Defenses.Units, Is.Empty);
        }
    }

    [Test]
    public void CityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map);

        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10) with
        {
            NameTextId = new GlobalTextId("Squire")
        };

        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 20, 0, soldierDefinition.Level, [], null, false);

        WorldCity city = new(
            Id: new WorldFortificationId("city"),
            NameTextId: new ScenarioTextId("Hemwyk Court"),
            DefinitionId: new WorldCityDefinitionId(WorldRace.Dwarf, 2),
            OwnerId: player.Id,
            SubraceId: TestHelpers.NeutralSubrace.Id,
            Footprint: new WorldFootprint(new WorldPosition(0, 0), 4, 4),
            Garrison: new UnitGrid<WorldUnit>.Builder().Place(soldier, GridPosition.BackCenter, isLarge: false).Build(),
            Inventory: WorldInventory.Empty,
            AiPriority: 1,
            RiotTurns: 0,
            GrowthTurn: 0);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(soldierDefinition)
            .WithDefinition(TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Dwarf, 2), WorldResourceSet.Empty))
            .WithCity(city)
            .BuildSession();

        WorldFortificationInfoViewModel info = WorldFortificationInfoViewModel.CreateCity(
            session.World.State,
            player.Id,
            city,
            null,
            engine.Definitions,
            TestGameTextProvider.Instance,
            engine.UnitStats);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Title, Is.EqualTo("Hemwyk Court"));
            Assert.That(FormatLines(info.Lines), Is.EqualTo(["City level: 2", "Owner: Mountain Clans", "Hit point regeneration per turn: 15%"]));
            Assert.That(info.VisitingStackTitle, Is.Null);
            Assert.That(info.VisitingStack.Units, Is.Empty);
            Assert.That(info.Note, Is.Null);
            Assert.That(info.Defenses.Units, Is.EqualTo(new List<WorldUnitGroupInfoUnitViewModel>
            {
                new(
                    new AssetSpriteKey.UnitFace(soldierDefinition.Id) { ModId = null },
                    "Squire",
                    20,
                    35,
                    IsAlive: true,
                    HighLevelRank: 0,
                    Row: 1,
                    Column: 1,
                    ColumnSpan: 1,
                    Statuses: [])
            }));
            Assert.That(info.Defenses.IsFacingLeft, Is.True);
        }
    }

    [Test]
    public void RiotCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 5);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map);

        WorldCity city = new(
            Id: new WorldFortificationId("city"),
            NameTextId: new ScenarioTextId("Hemwyk Court"),
            DefinitionId: new WorldCityDefinitionId(WorldRace.Dwarf, 2),
            OwnerId: player.Id,
            SubraceId: TestHelpers.NeutralSubrace.Id,
            Footprint: new WorldFootprint(new WorldPosition(0, 0), 4, 4),
            Garrison: UnitGrid<WorldUnit>.Empty,
            Inventory: WorldInventory.Empty,
            AiPriority: 1,
            RiotTurns: 3,
            GrowthTurn: 0);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Dwarf, 2), WorldResourceSet.Empty))
            .WithCity(city)
            .BuildSession();

        WorldFortificationInfoViewModel info = WorldFortificationInfoViewModel.CreateCity(
            session.World.State,
            player.Id,
            city,
            null,
            engine.Definitions,
            TestGameTextProvider.Instance,
            engine.UnitStats);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Title, Is.EqualTo("Hemwyk Court (RIOT)"));
            Assert.That(FormatLines(info.Lines), Is.EqualTo(["City level: 2", "Owner: Mountain Clans", "Hit point regeneration per turn: 15%"]));
            Assert.That(info.VisitingStackTitle, Is.Null);
            Assert.That(info.VisitingStack.Units, Is.Empty);
            Assert.That(info.Note, Is.Null);
            Assert.That(info.Defenses.Units, Is.Empty);
        }
    }

    [Test]
    public void UnspiedEnemyCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Dwarf, map);

        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10) with
        {
            NameTextId = new GlobalTextId("Squire")
        };

        WorldCity city = new(
            Id: new WorldFortificationId("city"),
            NameTextId: new ScenarioTextId("Hemwyk Court"),
            DefinitionId: new WorldCityDefinitionId(WorldRace.Dwarf, 1),
            OwnerId: enemy.Id,
            SubraceId: TestHelpers.NeutralSubrace.Id,
            Footprint: new WorldFootprint(new WorldPosition(0, 0), 4, 4),
            Garrison: TestHelpers.SingleUnitGrid(new WorldUnitId("soldier"), soldierDefinition),
            Inventory: WorldInventory.Empty,
            AiPriority: 1,
            RiotTurns: 0,
            GrowthTurn: 0);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithDefinition(soldierDefinition)
            .WithDefinition(TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Dwarf, 1), WorldResourceSet.Empty))
            .WithCity(city)
            .BuildSession();

        WorldFortificationInfoViewModel info = WorldFortificationInfoViewModel.CreateCity(
            session.World.State,
            player.Id,
            city,
            null,
            engine.Definitions,
            TestGameTextProvider.Instance,
            engine.UnitStats);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Title, Is.EqualTo("Hemwyk Court"));
            Assert.That(FormatLines(info.Lines), Is.EqualTo(["City level: 1", "Owner: Mountain Clans", "Hit point regeneration per turn: 10%"]));
            Assert.That(info.VisitingStackTitle, Is.Null);
            Assert.That(info.VisitingStack.Units, Is.Empty);
            Assert.That(info.Note, Is.EqualTo("A thief must spy on this city to gain information about it."));
            Assert.That(info.Defenses.Units, Is.Empty);
        }
    }

    [Test]
    public void SpiedEnemyCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            SpiedPlayers = [new WorldPlayerId(2)]
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Dwarf, map);

        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10) with
        {
            NameTextId = new GlobalTextId("Squire")
        };

        WorldCity city = new(
            Id: new WorldFortificationId("city"),
            NameTextId: new ScenarioTextId("Hemwyk Court"),
            DefinitionId: new WorldCityDefinitionId(WorldRace.Dwarf, 1),
            OwnerId: enemy.Id,
            SubraceId: TestHelpers.NeutralSubrace.Id,
            Footprint: new WorldFootprint(new WorldPosition(0, 0), 4, 4),
            Garrison: TestHelpers.SingleUnitGrid(new WorldUnitId("soldier"), soldierDefinition),
            Inventory: WorldInventory.Empty,
            AiPriority: 1,
            RiotTurns: 0,
            GrowthTurn: 0);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithDefinition(soldierDefinition)
            .WithDefinition(TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Dwarf, 1), WorldResourceSet.Empty))
            .WithCity(city)
            .BuildSession();

        WorldFortificationInfoViewModel info = WorldFortificationInfoViewModel.CreateCity(
            session.World.State,
            player.Id,
            city,
            null,
            engine.Definitions,
            TestGameTextProvider.Instance,
            engine.UnitStats);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Title, Is.EqualTo("Hemwyk Court"));
            Assert.That(FormatLines(info.Lines), Is.EqualTo(["City level: 1", "Owner: Mountain Clans", "Hit point regeneration per turn: 10%"]));
            Assert.That(info.VisitingStackTitle, Is.Null);
            Assert.That(info.VisitingStack.Units, Is.Empty);
            Assert.That(info.VisitingStackExperienceLine, Is.Null);
            Assert.That(info.DefensesExperienceLine, Is.Null);
            Assert.That(info.Note, Is.Null);
            Assert.That(info.Defenses.Units, Is.EqualTo(new List<WorldUnitGroupInfoUnitViewModel>
            {
                new(
                    new AssetSpriteKey.UnitFace(soldierDefinition.Id) { ModId = null },
                    "Squire",
                    35,
                    35,
                    IsAlive: true,
                    HighLevelRank: 0,
                    Row: 2,
                    Column: 0,
                    ColumnSpan: 1,
                    Statuses: [])
            }));
        }
    }

    [Test]
    public void NeutralCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer neutral = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                NameTextId = new GlobalTextId("Ogre"),
                ExperienceKilled = 40
            };
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10) with
        {
            NameTextId = new GlobalTextId("Goblin"),
            ExperienceKilled = 25
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);
        WorldUnit deadSoldier = new(new WorldUnitId("dead"), soldierDefinition.Id, 0, 0, soldierDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldCity city = new(
            Id: new WorldFortificationId("city"),
            NameTextId: new ScenarioTextId("Hemwyk Court"),
            DefinitionId: new WorldCityDefinitionId(WorldRace.Neutral, 1),
            OwnerId: neutral.Id,
            SubraceId: TestHelpers.NeutralSubrace.Id,
            Footprint: new WorldFootprint(new WorldPosition(0, 0), 4, 4),
            Garrison: new UnitGrid<WorldUnit>.Builder()
                .Place(soldier, GridPosition.FrontCenter, isLarge: false)
                .Place(deadSoldier, GridPosition.FrontTop, isLarge: false)
                .Build(),
            Inventory: WorldInventory.Empty,
            AiPriority: 1,
            RiotTurns: 0,
            GrowthTurn: 0);

        WorldStack visitingStack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            neutral.Id,
            city.Entrance,
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(neutral.LordId, neutral.Race, LordCategory.Warrior))
            .WithPlayer(neutral)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Neutral, 1), WorldResourceSet.Empty))
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithCity(city)
            .WithStack(visitingStack)
            .BuildSession();

        WorldFortificationInfoViewModel info = WorldFortificationInfoViewModel.CreateCity(
            session.World.State,
            player.Id,
            city,
            visitingStack,
            engine.Definitions,
            TestGameTextProvider.Instance,
            engine.UnitStats);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Title, Is.EqualTo("Hemwyk Court"));
            Assert.That(FormatLines(info.Lines), Is.EqualTo(["City level: 1", "Owner: Neutral", "Hit point regeneration per turn: 10%"]));
            Assert.That(info.VisitingStackTitle, Is.EqualTo("Ogre's party"));
            Assert.That(Assert.NotNull(info.VisitingStackExperienceLine).Text, Is.EqualTo("Experience for victory: 40"));
            Assert.That(Assert.NotNull(info.DefensesExperienceLine).Text, Is.EqualTo("Experience for victory: 25"));
            Assert.That(info.Note, Is.Null);
        }
    }
}
