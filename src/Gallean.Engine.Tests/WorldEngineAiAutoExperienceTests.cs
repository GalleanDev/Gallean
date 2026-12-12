namespace Gallean.Engine.Tests;

public sealed class WorldEngineAiAutoExperienceTests
{
    [Test]
    public void StackSimpleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true
        };

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 100 }, GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier), GridPosition.FrontTop, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("dead"), soldier) with { Hitpoints = 0 }, GridPosition.BackBottom, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0)),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), 20),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("soldier"), 20)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 120 }, GridPosition.FrontBottom, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Experience = 20 }, GridPosition.FrontTop, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("dead"), soldier) with { Hitpoints = 0 }, GridPosition.BackBottom, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits }));
    }

    [Test]
    public void StackExploredTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar([".......?"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true
        };

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0))
        ]);

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack));
    }

    [Test]
    public void GarrisonTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 5);

        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["..??????", "..??????", "..??????", "..??????", "..??????"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true
        };

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("capital"),
            ai.Id,
            new WorldPosition(7, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier), GridPosition.FrontBottom, false)
                .Build());

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(soldier)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithCapital(capital)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0)),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Fortification(capital.Id), new WorldUnitId("soldier"), 40)
        ]);

        UnitGrid<WorldUnit> expectedGarrison = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Experience = 40 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State.Fortifications[capital.Id], Is.EqualTo(capital with { Garrison = expectedGarrison }));
    }

    [Test]
    public void DifficultyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true
        };

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.VeryHard)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(145, 0, 0, 0, 36, 0)),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), 60)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 60 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits }));
    }

    [Test]
    public void NeutralTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer neutral = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map) with
        {
            IsAi = true
        };

        WorldStack neutralStack = TestHelpers.SimpleStack(
            new WorldStackId("Neutral"),
            neutral.Id,
            new WorldPosition(7, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(9)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(neutral.LordId, neutral.Race, LordCategory.Warrior))
            .WithPlayer(neutral)
            .WithStack(neutralStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(neutral.Id),
            new WorldTurnStartedEvent(neutral.Id),
            new WorldStackMovementRestoredEvent(neutralStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(neutral.Id, WorldResourceSet.Empty),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(neutralStack.Id), new WorldUnitId("leader"), 20)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 20 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State.Stacks[neutralStack.Id], Is.EqualTo(neutralStack with { Units = expectedUnits }));
    }

    [Test]
    public void NeutralCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 5);

        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["..??????", "..??????", "..??????", "..??????", "..??????"])
        };
        WorldPlayer neutral = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map) with
        {
            IsAi = true
        };

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Neutral, 1), WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDefinition,
            neutral.Id,
            new WorldPosition(7, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier), GridPosition.FrontBottom, false)
                .Build());

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(9)
            .WithDefinition(soldier)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(neutral.LordId, neutral.Race, LordCategory.Warrior))
            .WithPlayer(neutral)
            .WithCity(city)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(neutral.Id),
            new WorldTurnStartedEvent(neutral.Id),
            new WorldTurnResourcesGeneratedEvent(neutral.Id, WorldResourceSet.Empty),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Fortification(city.Id), new WorldUnitId("soldier"), 40)
        ]);

        UnitGrid<WorldUnit> expectedGarrison = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Experience = 40 }, GridPosition.FrontBottom, false)
            .Build();

        Assert.That(engine.State.Fortifications[city.Id], Is.EqualTo(city with { Garrison = expectedGarrison }));
    }

    [Test]
    public void UpgradeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true
        };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("Human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanSoldier"), soldier) with { Level = 4 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);
        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 990 }, GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Hitpoints = 20, Experience = 990 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Average)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 200 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 }))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                soldier.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 5, ExperienceNextLevel = 50 }))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0)),
            new WorldUnitUpgradedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), leader.Id, 2, 120),
            new WorldUnitUpgradedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("soldier"), soldier.Id, 2, 60),
            new WorldLeaderUpgradeGrantedEvent(aiStack.Id)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Hitpoints = 120, Level = 2 }, GridPosition.FrontBottom, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Hitpoints = 60, Level = 2 }, GridPosition.FrontTop, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits, PendingLeaderUpgrades = 1 }));
    }

    [Test]
    public void UpgradeBlockedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);
        UnitDefinition knight = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 80, initiative: 60, damage: 10) with { Level = 2 };
        WorldPlayerBuildingDefinitionId barracksId = new("barracks");

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true,
            Buildings = new WorldPlayerBuildings([barracksId], [])
        };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("Human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanSoldier"), soldier), GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);
        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Experience = 990 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Average)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithDefinition(knight)
            .WithUnitUpgrade(new UnitUpgradeDefinition(soldier.Id, knight.Id, barracksId))
            .WithDefinition(TestHelpers.SimpleBuildingDefinition(barracksId, WorldPlayerBuildingCategory.Unit))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 200 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 }))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                soldier.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 5, ExperienceNextLevel = 50 }))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0)),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), 20),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("soldier"), 9)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 20 }, GridPosition.FrontBottom, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Experience = 999 }, GridPosition.FrontTop, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits }));
    }

    [Test]
    public void UpgradeLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true
        };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("Human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leader) with { Level = 3 }, GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanSoldier"), soldier), GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);
        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 990 }, GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Experience = 990 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.VeryHard)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 200 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 }))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                soldier.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 5, ExperienceNextLevel = 50 }))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(145, 0, 0, 0, 36, 0)),
            new WorldUnitUpgradedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), leader.Id, 2, 120),
            new WorldUnitUpgradedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("soldier"), soldier.Id, 2, 60),
            new WorldLeaderUpgradeGrantedEvent(aiStack.Id)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Hitpoints = 120, Level = 2 }, GridPosition.FrontBottom, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Hitpoints = 60, Level = 2 }, GridPosition.FrontTop, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits, PendingLeaderUpgrades = 1 }));
    }

    [Test]
    public void UpgradeNeutralTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map) with
        {
            IsAi = true
        };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("Human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leader) with { Level = 3 }, GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanSoldier"), soldier) with { Level = 4 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);
        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 990 }, GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Experience = 990 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.VeryHard)
            .WithSuggestedLevel(9)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 200 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 }))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                soldier.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 5, ExperienceNextLevel = 50 }))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, WorldResourceSet.Empty),
            new WorldUnitUpgradedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), leader.Id, 2, 120),
            new WorldUnitUpgradedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("soldier"), soldier.Id, 2, 60),
            new WorldLeaderUpgradeGrantedEvent(aiStack.Id)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Hitpoints = 120, Level = 2 }, GridPosition.FrontBottom, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Hitpoints = 60, Level = 2 }, GridPosition.FrontTop, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits, PendingLeaderUpgrades = 1 }));
    }

    [Test]
    public void UpgradePaceTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true
        };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("Human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanSoldier"), soldier) with { Level = 4 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);
        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier), GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Average)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 200 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 }))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                soldier.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 5, ExperienceNextLevel = 50 }))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0)),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), 20),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("soldier"), 40)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 20 }, GridPosition.FrontBottom, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Experience = 40 }, GridPosition.FrontTop, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits }));
    }

    [Test]
    public void UpgradeBuildingTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);
        UnitDefinition knight = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 80, initiative: 60, damage: 10) with { Level = 2 };
        WorldPlayerBuildingDefinitionId barracksId = new("barracks");

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true,
            Buildings = new WorldPlayerBuildings([barracksId], [])
        };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("Human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanSoldier"), soldier) with { Level = 4 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);
        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Hitpoints = 20, Experience = 990 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Average)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithDefinition(knight)
            .WithUnitUpgrade(new UnitUpgradeDefinition(soldier.Id, knight.Id, barracksId))
            .WithDefinition(TestHelpers.SimpleBuildingDefinition(barracksId, WorldPlayerBuildingCategory.Unit))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 200 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 }))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                soldier.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 5, ExperienceNextLevel = 50 }))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0)),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), 20),
            new WorldUnitUpgradedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("soldier"), knight.Id, 2, 80)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 20 }, GridPosition.FrontBottom, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), knight), GridPosition.FrontTop, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits }));
    }

    [Test]
    public void UpgradeTargetReachedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true
        };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("Human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanSoldier"), soldier) with { Level = 4 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);
        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Hitpoints = 60, Level = 2, Experience = 1000 }, GridPosition.FrontTop, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("recruit"), soldier) with { Experience = 900 }, GridPosition.BackTop, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Average)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 200 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 }))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                soldier.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 5, ExperienceNextLevel = 50 }))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0)),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), 20),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("soldier"), 22),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("recruit"), 20)
        ]);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 20 }, GridPosition.FrontBottom, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with { Hitpoints = 60, Level = 2, Experience = 1022 }, GridPosition.FrontTop, false)
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("recruit"), soldier) with { Experience = 920 }, GridPosition.BackTop, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits }));
    }

    [Test]
    public void NativeModifiersTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitModifierDefinition soldierModifier = TestHelpers.SimpleModifier("soldier-native");
        UnitModifierDefinition knightModifier = TestHelpers.SimpleModifier("knight-native") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(20, 0, 0) }
        };
        UnitModifierDefinition potionModifier = TestHelpers.SimpleModifier("potion");

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition soldier = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5) with
        {
            NativeModifierIds = [soldierModifier.Id]
        };
        UnitDefinition knight = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 80, initiative: 60, damage: 10) with
        {
            Level = 2,
            NativeModifierIds = [knightModifier.Id]
        };
        WorldPlayerBuildingDefinitionId barracksId = new("barracks");

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true,
            Buildings = new WorldPlayerBuildings([barracksId], [])
        };

        WorldUnit aiSoldier = TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldier) with
        {
            Hitpoints = 20,
            Experience = 990,
            Modifiers = [UnitModifier.Native(soldierModifier.Id), UnitModifier.Permanent(potionModifier.Id)]
        };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("Human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanSoldier"), soldier) with { Level = 4 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);
        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader), GridPosition.FrontBottom, false)
                .Place(aiSoldier, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Average)
            .WithDefinition(leader)
            .WithDefinition(soldier)
            .WithDefinition(knight)
            .WithDefinition(soldierModifier)
            .WithDefinition(knightModifier)
            .WithDefinition(potionModifier)
            .WithUnitUpgrade(new UnitUpgradeDefinition(soldier.Id, knight.Id, barracksId))
            .WithDefinition(TestHelpers.SimpleBuildingDefinition(barracksId, WorldPlayerBuildingCategory.Unit))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 20, ExperienceNextLevel = 200 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 }))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                soldier.Id,
                UpgradeChangeLevel: 3,
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, ExperienceNextLevel = 100 },
                UnitDynamicUpgrade.Empty with { MaxHitpoints = 5, ExperienceNextLevel = 50 }))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0)),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("leader"), 20),
            new WorldUnitUpgradedEvent(new WorldUnitGroup.Stack(aiStack.Id), new WorldUnitId("soldier"), knight.Id, 2, 100)
        ]);

        WorldUnit upgradedSoldier = TestHelpers.SimpleUnit(new WorldUnitId("soldier"), knight) with
        {
            Hitpoints = 100,
            Modifiers = [UnitModifier.Native(knightModifier.Id), UnitModifier.Permanent(potionModifier.Id)]
        };

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Experience = 20 }, GridPosition.FrontBottom, false)
            .Place(upgradedSoldier, GridPosition.FrontTop, false)
            .Build();

        Assert.That(engine.State.Stacks[aiStack.Id], Is.EqualTo(aiStack with { Units = expectedUnits }));
    }
}
