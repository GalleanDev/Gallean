using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineScenarioEventScriptTests
{
    [Test]
    public void StackInLocationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        ItemDefinitionId item = new("G000IG0001");

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player.Id,
                new WorldPosition(2, 2),
                TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
                movementPoints: 6) with
            {
                Inventory = new WorldInventory([new WorldItem(new WorldItemId("Relic"), item, Charges: null)])
            };

        ScenarioLocationDefinition location = new(
            new ScenarioLocationId("S200LO0000"),
            new ScenarioTextId("Altar"),
            new WorldPosition(0, 0),
            1);

        string code = """
            local loc = scenario:getLocation('S417LO0000')
            if loc == nil then
                return false
            end
            local pos = loc.position
            local r = math.floor(loc.radius / 2)
            for x = pos.x - r, pos.x + r, 1 do
                for y = pos.y - r, pos.y + r, 1 do
                    local stack = scenario:getStack(x, y)
                    if stack ~= nil and stack.owner.race == Race.Human and stack.leader.impl.type == Unit.Leader then
                        for i = 1, #stack.inventory do
                            if stack.inventory[i].base.id == Id.new('g000ig0001') then
                                return true
                            end
                        end
                    end
                end
            end
            return false
            """;

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventScriptCondition(code, "A human leader brings the relic to the altar")],
            [new ScenarioEventPopupEffect(new ScenarioTextId("The relic is home."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: true)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithScenarioLocation(location)
            .WithScenarioEvent(scenarioEvent)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 1), AvoidBattles: false),
            [
                new WorldStackMovingEvent(stack.Id, new WorldPosition(2, 2), new WorldPosition(1, 1), WorldStackDirection.North, 4, [], null),
                new WorldStackMovedEvent(stack.Id, new WorldPosition(2, 2), new WorldPosition(1, 1), WorldStackDirection.North, 4, [], null),
                new WorldScenarioEventTriggeringEvent(scenarioEvent.Id, player.Id, new ScenarioEventStackMovedTrigger(stack.Id)),
                new WorldScenarioPopupEvent(scenarioEvent.Id, new ScenarioTextId("The relic is home."), ScenarioEventPortraitId.Unit(leader.Id), PortraitName: null, IsPortraitLeft: true, player.Id, TriggererPosition: new WorldPosition(1, 1), [player.Id]),
                new WorldScenarioEventTriggeredEvent(scenarioEvent.Id, player.Id, new ScenarioEventStackMovedTrigger(stack.Id))
            ]);

        Assert.That(engine.State.ScenarioState.EventStates, Is.EqualTo(
            ImmutableSortedDictionary<ScenarioEventId, bool>.Empty.Add(scenarioEvent.Id, false)));
    }

    [Test]
    public void FunctionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("S200KC0001"),
            player.Id,
            new WorldPosition(1, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        string code = """
            function count(list, wanted)
                local found = 0
                for index, unit in pairs(list) do
                    if unit.hp < 50 then
                        break
                    elseif unit.impl.leaderType == wanted then
                        found = found + 1
                    end
                end
                return found
            end
            local stack = scenario:getStack('S417KC0001')
            local wanted = {Leader.Mage, Leader.Fighter}
            return not stack.owner.human == false and count(stack.group.units, wanted[2]) * 2 - 1 == 1
            """;

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventScriptCondition(code, "The stack is led by a fighter")],
            [new ScenarioEventPopupEffect(new ScenarioTextId("A fighter leads."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithScenarioEvent(scenarioEvent)
            .Build();

        engine.CheckCommand(new WorldStartGameCommand(), [
            new WorldTurnStartingEvent(player.Id),
            new WorldTurnStartedEvent(player.Id),
            new WorldStackMovementRestoredEvent(stack.Id, 6),
            new WorldTurnResourcesGeneratedEvent(player.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0)),
            new WorldScenarioEventTriggeringEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id)),
            new WorldScenarioPopupEvent(scenarioEvent.Id, new ScenarioTextId("A fighter leads."), null, PortraitName: null, IsPortraitLeft: true, player.Id, TriggererPosition: null, [player.Id]),
            new WorldScenarioEventTriggeredEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id))
        ]);

        Assert.That(engine.State.ScenarioState.EventStates, Is.EqualTo(
            ImmutableSortedDictionary<ScenarioEventId, bool>.Empty.Add(scenarioEvent.Id, false)));
    }

    [Test]
    public void FortificationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition guard = TestHelpers.SimpleUnitDefinition("G000UU0001", maxHitpoints: 100, initiative: 50, damage: 10);

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 1),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City1"),
            cityDefinition,
            player.Id,
            new WorldPosition(3, 3),
            TestHelpers.SingleUnitGrid(new WorldUnitId("guard"), guard));

        string code = """
            local wanted = Id.new('g000uu0001')
            for x = 0, scenario.size - 1 do
                for y = 0, scenario.size - 1 do
                    local fort = scenario:getFort(x, y)
                    if fort ~= nil and fort.owner.human and fort.visitor == nil then
                        local units = fort.group.units
                        for j = 1, #units do
                            if units[j].type == Leader.Summon then
                                return false
                            elseif units[j].baseImpl.id == wanted then
                                return true
                            end
                        end
                    end
                end
            end
            return false
            """;

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventScriptCondition(code, "A human city is guarded")],
            [new ScenarioEventPopupEffect(new ScenarioTextId("The city is guarded."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(guard)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .WithScenarioEvent(scenarioEvent)
            .Build();

        engine.CheckCommand(new WorldStartGameCommand(), [
            new WorldTurnStartingEvent(player.Id),
            new WorldTurnStartedEvent(player.Id),
            new WorldTurnResourcesGeneratedEvent(player.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0)),
            new WorldScenarioEventTriggeringEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id)),
            new WorldScenarioPopupEvent(scenarioEvent.Id, new ScenarioTextId("The city is guarded."), null, PortraitName: null, IsPortraitLeft: true, player.Id, TriggererPosition: null, [player.Id]),
            new WorldScenarioEventTriggeredEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id))
        ]);

        Assert.That(engine.State.ScenarioState.EventStates, Is.EqualTo(
            ImmutableSortedDictionary<ScenarioEventId, bool>.Empty.Add(scenarioEvent.Id, false)));
    }

    [Test]
    public void RandomTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventScriptCondition("return math.random(100) < 34", "One time in three")],
            [new ScenarioEventPopupEffect(new ScenarioTextId("Luck."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(33))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithScenarioEvent(scenarioEvent)
            .Build();

        engine.CheckCommand(new WorldStartGameCommand(), [
            new WorldTurnStartingEvent(player.Id),
            new WorldTurnStartedEvent(player.Id),
            new WorldTurnResourcesGeneratedEvent(player.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0)),
            new WorldScenarioEventTriggeringEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id)),
            new WorldScenarioPopupEvent(scenarioEvent.Id, new ScenarioTextId("Luck."), null, PortraitName: null, IsPortraitLeft: true, player.Id, TriggererPosition: null, [player.Id]),
            new WorldScenarioEventTriggeredEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id))
        ]);

        Assert.That(engine.State.ScenarioState.EventStates, Is.EqualTo(
            ImmutableSortedDictionary<ScenarioEventId, bool>.Empty.Add(scenarioEvent.Id, false)));
    }

    [TestCase("return scenario:getLocation('S417LO0000').radius > 0")]
    [TestCase("return 1 +")]
    [TestCase("return 1 @ 2")]
    [TestCase("local helpers = require('helpers')\nreturn true")]
    [TestCase("while true do end\nreturn true")]
    [TestCase("for i = 1, 2000000 do end\nreturn true")]
    [TestCase("function loop() return loop() end\nreturn loop()")]
    [TestCase("")]
    [TestCase("return thiefInLocation(scenario, 'S417LO0000')")]
    [TestCase("require(5)\nreturn true")]
    [TestCase("scenario.size = 5\nreturn true")]
    public void FailingScriptTest(string code)
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [
                new ScenarioEventPlayerTypeCondition(IsAi: false),
                new ScenarioEventScriptCondition(code, "A script that fails")
            ],
            [new ScenarioEventPopupEffect(new ScenarioTextId("The ruler is known."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithScenarioEvent(scenarioEvent)
            .Build();

        engine.CheckCommand(new WorldStartGameCommand(), [
            new WorldTurnStartingEvent(player.Id),
            new WorldTurnStartedEvent(player.Id),
            new WorldTurnResourcesGeneratedEvent(player.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0))
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                ScenarioState = WorldScenarioState.Empty
            }));
    }

    [Test]
    public void PlayerTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(1, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        string code = """
            local human = scenario:getPlayer('S417PL0001')
            local undead = scenario:getPlayer(Id.new('s417pl0000'))
            local stack = scenario:getStack(1, 0)
            if scenario:getPlayer('S417PL0009') ~= nil then
                return false
            end
            return human.race == Race.Human and undead.race == Race.Undead
                and stack.owner.id == Id.new('S417PL0001') and stack.owner.id ~= undead.id
            """;

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventScriptCondition(code, "The stack belongs to the human player")],
            [new ScenarioEventPopupEffect(new ScenarioTextId("The owner is known."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Mage))
            .WithPlayer(player)
            .WithPlayer(enemy)
            .WithStack(stack)
            .WithScenarioPlayer(new ScenarioPlayerDefinition(new ScenarioPlayerId("S200PL0000"), enemy.Id))
            .WithScenarioPlayer(new ScenarioPlayerDefinition(new ScenarioPlayerId("S200PL0001"), player.Id))
            .WithScenarioEvent(scenarioEvent)
            .Build();

        engine.CheckCommand(new WorldStartGameCommand(), [
            new WorldTurnStartingEvent(player.Id),
            new WorldTurnStartedEvent(player.Id),
            new WorldStackMovementRestoredEvent(stack.Id, 6),
            new WorldTurnResourcesGeneratedEvent(player.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0)),
            new WorldScenarioEventTriggeringEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id)),
            new WorldScenarioPopupEvent(scenarioEvent.Id, new ScenarioTextId("The owner is known."), null, PortraitName: null, IsPortraitLeft: true, player.Id, TriggererPosition: null, [player.Id]),
            new WorldScenarioEventTriggeredEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id))
        ]);

        Assert.That(engine.State.ScenarioState.EventStates, Is.EqualTo(
            ImmutableSortedDictionary<ScenarioEventId, bool>.Empty.Add(scenarioEvent.Id, false)));
    }

    [Test]
    public void ModuleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(2, 2),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        ScenarioLocationDefinition location = new(
            new ScenarioLocationId("S200LO0000"),
            new ScenarioTextId("Camp"),
            new WorldPosition(1, 1),
            1);

        ScenarioScriptModuleDefinition module = new("Camp_Scripts", """
            local visits = {}

            function thiefInLocation(scen, locID, subrace)
                local loc = scen:getLocation(locID)
                local pos = loc.position
                local rad = math.floor(loc.radius / 2)
                for x = pos.x - rad, pos.x + rad do
                    for y = pos.y - rad, pos.y + rad do
                        local stack = scen:getStack(x, y)
                        if stack ~= nil then
                            local impl = stack.leader.impl
                            if impl.leaderType == Leader.Noble and impl.subrace == subrace then
                                return true
                            end
                        end
                    end
                end
                return false
            end

            function visitsOf(name)
                return visits[name]
            end

            function forget()
                visits = {}
                return 0
            end

            return 7
            """);

        string code = """
            package.path = ".\\Exports\\?.txt"
            local loaded = require('Camp_Scripts')
            forget()
            return loaded == 7
                and visits == nil
                and visitsOf('camp') == nil
                and thiefInLocation(scenario, 'S417LO0000', Subrace.Neutral)
                and not thiefInLocation(scenario, 'S417LO0000', Subrace.Human)
            """;

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventScriptCondition(code, "A thief stands in the camp")],
            [new ScenarioEventPopupEffect(new ScenarioTextId("A thief is here."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(module)
            .WithPlayer(player)
            .WithStack(stack)
            .WithScenarioLocation(location)
            .WithScenarioEvent(scenarioEvent)
            .Build();

        engine.CheckCommand(new WorldStartGameCommand(), [
            new WorldTurnStartingEvent(player.Id),
            new WorldTurnStartedEvent(player.Id),
            new WorldStackMovementRestoredEvent(stack.Id, 20),
            new WorldTurnResourcesGeneratedEvent(player.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0)),
            new WorldScenarioEventTriggeringEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id)),
            new WorldScenarioPopupEvent(scenarioEvent.Id, new ScenarioTextId("A thief is here."), null, PortraitName: null, IsPortraitLeft: true, player.Id, TriggererPosition: null, [player.Id]),
            new WorldScenarioEventTriggeredEvent(scenarioEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id))
        ]);

        Assert.That(engine.State.ScenarioState.EventStates, Is.EqualTo(
            ImmutableSortedDictionary<ScenarioEventId, bool>.Empty.Add(scenarioEvent.Id, false)));
    }
}
