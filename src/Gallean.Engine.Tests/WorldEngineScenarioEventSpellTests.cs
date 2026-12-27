using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineScenarioEventSpellTests
{
    private static WorldSpellDefinition AttackSpell(WorldSpellDefinitionId id, int areaRadius)
    {
        return TestHelpers.SimpleSpellDefinition(id, new WorldAttackSpellEffect(UnitAttackSource.Fire, Damage: 200)) with
        {
            AreaRadius = areaRadius
        };
    }

    [Test]
    public void ChainedSpellTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition storm = AttackSpell(new WorldSpellDefinitionId("storm"), areaRadius: 2);
        WorldSpellDefinition bolt = AttackSpell(new WorldSpellDefinitionId("bolt"), areaRadius: 0);

        WorldStack first = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            enemy.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader1"), leader),
            movementPoints: 6);
        WorldStack second = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            enemy.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 6);
        WorldStack bystander = TestHelpers.SimpleStack(
            new WorldStackId("Stack3"),
            enemy.Id,
            new WorldPosition(6, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader3"), leader),
            movementPoints: 6);

        ScenarioLocationDefinition stormLocation = new(new ScenarioLocationId("Zone1"), new ScenarioTextId("Storm"), new WorldPosition(1, 1), 0);
        ScenarioLocationDefinition boltLocation = new(new ScenarioLocationId("Zone2"), new ScenarioTextId("Bolt"), second.Position, 0);

        ScenarioEventDefinition boltEvent = new(
            new ScenarioEventId("Event2"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventStackExistenceCondition(new ScenarioStackReference.Stack(bystander.Id), MustExist: true)],
            [new ScenarioEventCastSpellMapEffect(bolt.Id, boltLocation.Id, CasterId: null)],
            Enabled: false,
            OccurOnce: true,
            Chance: 100,
            Order: 1);
        ScenarioEventDefinition stormEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventFrequencyCondition(1)],
            [
                new ScenarioEventCastSpellMapEffect(storm.Id, stormLocation.Id, CasterId: null),
                new ScenarioEventEnableEventEffect(boltEvent.Id, Enabled: true)
            ],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(storm)
            .WithDefinition(bolt)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(first)
            .WithStack(second)
            .WithStack(bystander)
            .WithScenarioLocation(stormLocation)
            .WithScenarioLocation(boltLocation)
            .WithScenarioEvent(stormEvent)
            .WithScenarioEvent(boltEvent)
            .Build();

        engine.CheckCommand(new WorldStartGameCommand(), [
            new WorldTurnStartingEvent(player.Id),
            new WorldTurnStartedEvent(player.Id),
            new WorldTurnResourcesGeneratedEvent(player.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0)),
            new WorldScenarioEventTriggeringEvent(stormEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id)),
            new WorldSpellCastEvent(CasterId: null, storm.Id, new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0), WorldResourceSet.Empty, WorldSpellCastSource.Scenario),
            new WorldUnitDamagedEvent(new WorldUnitGroup.Stack(first.Id), new WorldUnitId("leader1"), 0, SourcePlayerId: null),
            new WorldStackDestroyedEvent(first.Id, Destroyer: null, DestroyerPlayerId: null),
            new WorldScenarioEventTriggeringEvent(boltEvent.Id, player.Id, new ScenarioEventStackDestroyedTrigger(null)),
            new WorldSpellCastEvent(CasterId: null, bolt.Id, new WorldSpellTarget(new WorldPosition(2, 0), Radius: 0), WorldResourceSet.Empty, WorldSpellCastSource.Scenario),
            new WorldUnitDamagedEvent(new WorldUnitGroup.Stack(second.Id), new WorldUnitId("leader2"), 0, SourcePlayerId: null),
            new WorldStackDestroyedEvent(second.Id, Destroyer: null, DestroyerPlayerId: null),
            new WorldScenarioEventTriggeredEvent(boltEvent.Id, player.Id, new ScenarioEventStackDestroyedTrigger(null)),
            new WorldScenarioEventTriggeredEvent(stormEvent.Id, player.Id, new ScenarioEventTurnStartedTrigger(player.Id))
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Stacks = ImmutableSortedDictionary<WorldStackId, WorldStack>.Empty.Add(bystander.Id, bystander),
                ScenarioState = WorldScenarioState.Empty with
                {
                    EventStates = ImmutableSortedDictionary<ScenarioEventId, bool>.Empty
                        .Add(stormEvent.Id, false)
                        .Add(boltEvent.Id, false),
                    DestroyedStacks =
                    [
                        new ScenarioDestroyedStack(first.Id, DestroyerPlayerId: null, SourceTemplateId: null),
                        new ScenarioDestroyedStack(second.Id, DestroyerPlayerId: null, SourceTemplateId: null)
                    ]
                }
            }));
    }

    [Test]
    public void PlayerSpellTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldSpellDefinition storm = AttackSpell(new WorldSpellDefinitionId("storm"), areaRadius: 2);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [storm.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldStack first = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            enemy.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader1"), leader),
            movementPoints: 6);
        WorldStack second = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            enemy.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 6);

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventStackExistenceCondition(new ScenarioStackReference.Stack(first.Id), MustExist: false)],
            [new ScenarioEventRemoveStackEffect(new ScenarioStackReference.Stack(second.Id), FirstOnly: true)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(storm)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(first)
            .WithStack(second)
            .WithScenarioEvent(scenarioEvent)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldCastSpellCommand(storm.Id, new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0)),
            [
                new WorldSpellCastEvent(player.Id, storm.Id, new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0), WorldResourceSet.Empty, WorldSpellCastSource.Player),
                new WorldUnitDamagedEvent(new WorldUnitGroup.Stack(first.Id), new WorldUnitId("leader1"), 0, player.Id),
                new WorldStackDestroyedEvent(first.Id, Destroyer: null, player.Id),
                new WorldScenarioEventTriggeringEvent(scenarioEvent.Id, player.Id, new ScenarioEventStackDestroyedTrigger(null)),
                new WorldStackRemovedEvent(second.Id),
                new WorldScenarioEventTriggeredEvent(scenarioEvent.Id, player.Id, new ScenarioEventStackDestroyedTrigger(null))
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Stacks = ImmutableSortedDictionary<WorldStackId, WorldStack>.Empty,
                ScenarioState = WorldScenarioState.Empty with
                {
                    EventStates = ImmutableSortedDictionary<ScenarioEventId, bool>.Empty.Add(scenarioEvent.Id, false),
                    DestroyedStacks =
                    [
                        new ScenarioDestroyedStack(first.Id, player.Id, SourceTemplateId: null),
                        new ScenarioDestroyedStack(second.Id, DestroyerPlayerId: null, SourceTemplateId: null)
                    ]
                }
            }));
    }

    [Test]
    public void SpellBeforeBattleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition bolt = AttackSpell(new WorldSpellDefinitionId("bolt"), areaRadius: 0);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader1"), leader),
            movementPoints: 6);
        WorldStack ambush = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            enemy.Id,
            new WorldPosition(4, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 6);
        WorldStack victim = TestHelpers.SimpleStack(
            new WorldStackId("Stack3"),
            enemy.Id,
            new WorldPosition(4, 2),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader3"), leader),
            movementPoints: 6);

        ScenarioLocationDefinition zone = new(new ScenarioLocationId("Zone1"), new ScenarioTextId("Ambush"), new WorldPosition(0, 1), 0);
        ScenarioLocationDefinition boltLocation = new(new ScenarioLocationId("Zone2"), new ScenarioTextId("Bolt"), victim.Position, 0);

        ScenarioEventDefinition ambushEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventEnteringZoneCondition(zone.Id)],
            [
                new ScenarioEventCastSpellMapEffect(bolt.Id, boltLocation.Id, CasterId: null),
                new ScenarioEventBattleEffect(new ScenarioStackReference.Stack(ambush.Id))
            ],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);
        ScenarioEventDefinition removeEvent = new(
            new ScenarioEventId("Event2"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventStackExistenceCondition(new ScenarioStackReference.Stack(victim.Id), MustExist: false)],
            [new ScenarioEventRemoveStackEffect(new ScenarioStackReference.Stack(ambush.Id), FirstOnly: true)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 1);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(bolt)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithStack(ambush)
            .WithStack(victim)
            .WithScenarioLocation(zone)
            .WithScenarioLocation(boltLocation)
            .WithScenarioEvent(ambushEvent)
            .WithScenarioEvent(removeEvent)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldMoveStackCommand(stack.Id, new WorldPosition(0, 1), AvoidBattles: false),
            [
                new WorldStackMovingEvent(stack.Id, new WorldPosition(0, 0), new WorldPosition(0, 1), WorldStackDirection.SouthWest, 4, [], null),
                new WorldStackMovedEvent(stack.Id, new WorldPosition(0, 0), new WorldPosition(0, 1), WorldStackDirection.SouthWest, 4, [], null),
                new WorldScenarioEventTriggeringEvent(ambushEvent.Id, player.Id, new ScenarioEventStackMovedTrigger(stack.Id)),
                new WorldSpellCastEvent(CasterId: null, bolt.Id, new WorldSpellTarget(new WorldPosition(4, 2), Radius: 0), WorldResourceSet.Empty, WorldSpellCastSource.Scenario),
                new WorldUnitDamagedEvent(new WorldUnitGroup.Stack(victim.Id), new WorldUnitId("leader3"), 0, SourcePlayerId: null),
                new WorldStackDestroyedEvent(victim.Id, Destroyer: null, DestroyerPlayerId: null),
                new WorldScenarioEventTriggeringEvent(removeEvent.Id, player.Id, new ScenarioEventStackDestroyedTrigger(null)),
                new WorldStackRemovedEvent(ambush.Id),
                new WorldScenarioEventTriggeredEvent(removeEvent.Id, player.Id, new ScenarioEventStackDestroyedTrigger(null)),
                new WorldScenarioEventTriggeredEvent(ambushEvent.Id, player.Id, new ScenarioEventStackMovedTrigger(stack.Id))
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Stacks = ImmutableSortedDictionary<WorldStackId, WorldStack>.Empty.Add(stack.Id, stack with
                {
                    Position = new WorldPosition(0, 1),
                    Direction = WorldStackDirection.SouthWest,
                    MovementPoints = 4
                }),
                ScenarioState = WorldScenarioState.Empty with
                {
                    EventStates = ImmutableSortedDictionary<ScenarioEventId, bool>.Empty
                        .Add(ambushEvent.Id, false)
                        .Add(removeEvent.Id, false),
                    DestroyedStacks =
                    [
                        new ScenarioDestroyedStack(victim.Id, DestroyerPlayerId: null, SourceTemplateId: null),
                        new ScenarioDestroyedStack(ambush.Id, DestroyerPlayerId: null, SourceTemplateId: null)
                    ]
                }
            }));
    }
}
