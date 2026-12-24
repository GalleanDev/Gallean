using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineWeakenSpellTests
{
    private static readonly WorldSpellDefinitionId WeakenSpellId = new("weaken");
    private static readonly UnitModifierDefinitionId ModifierId = new("modifier");

    private static WorldSpellDefinition WeakenSpell(int? areaRadius)
    {
        return TestHelpers.SimpleSpellDefinition(WeakenSpellId, new WorldWeakenSpellEffect(ModifierId)) with
        {
            AreaRadius = areaRadius
        };
    }

    private static WorldStack UnitStack(
        WorldUnitId leaderId,
        WorldStackId id,
        WorldPlayerId ownerId,
        UnitDefinition leader,
        WorldPosition position,
        ImmutableArray<UnitModifier> modifiers)
    {
        return TestHelpers.SimpleStack(
            id,
            ownerId,
            position,
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(leaderId, leader) with { Modifiers = modifiers }, GridPosition.BackBottom, false)
                .Build(),
            movementPoints: 6);
    }

    [Test]
    public void EnchantsEnemyUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = WeakenSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [WeakenSpellId])
        };

        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);
        WorldStack theirs = UnitStack(new WorldUnitId("theirsLeader"), new WorldStackId("Theirs"), enemy.Id, leader, new WorldPosition(0, 0), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(theirs)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(WeakenSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    WeakenSpellId,
                    new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(theirs.Id),
                    new WorldUnitId("theirsLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id))
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks.SetItem(theirs.Id, theirs with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(TestHelpers.SimpleUnit(new WorldUnitId("theirsLeader"), leader) with { Modifiers = [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)] }, GridPosition.BackBottom, false)
                        .Build()
                })
            }));
    }

    [Test]
    public void AlreadyWeakenedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = WeakenSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [WeakenSpellId])
        };

        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack theirs = UnitStack(
            new WorldUnitId("theirsLeader"),
            new WorldStackId("Theirs"),
            enemy.Id,
            leader,
            new WorldPosition(0, 0),
            [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)]);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(theirs)
            .Build();

        engine.CheckCommandError(
            new WorldCastSpellCommand(WeakenSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            WorldCommandError.SpellTargetInvalid);
    }

    [Test]
    public void OwnStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = WeakenSpell(areaRadius: 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [WeakenSpellId])
        };

        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack own = UnitStack(new WorldUnitId("ownLeader"), new WorldStackId("Own"), player.Id, leader, new WorldPosition(0, 0), []);
        WorldStack theirs = UnitStack(new WorldUnitId("theirsLeader"), new WorldStackId("Theirs"), enemy.Id, leader, new WorldPosition(1, 1), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(own)
            .WithStack(theirs)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(WeakenSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    WeakenSpellId,
                    new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(own.Id),
                    new WorldUnitId("ownLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(theirs.Id),
                    new WorldUnitId("theirsLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id))
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks
                    .SetItem(own.Id, UnitStack(new WorldUnitId("ownLeader"), own.Id, player.Id, leader, new WorldPosition(0, 0), [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)]))
                    .SetItem(theirs.Id, UnitStack(new WorldUnitId("theirsLeader"), theirs.Id, enemy.Id, leader, new WorldPosition(1, 1), [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)]))
            }));
    }

    [Test]
    public void AlliedStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = WeakenSpell(areaRadius: 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [WeakenSpellId])
        };

        WorldPlayer ally = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(3), WorldRace.Heretic, map);

        WorldRelation alliance = new(
            new WorldRelationId(WorldRace.Undead, WorldRace.Human),
            Current: 100,
            Previous: 100,
            Alliance: true,
            AllianceTurn: 1,
            PermanentWar: false,
            PermanentAlliance: false);

        WorldStack own = UnitStack(new WorldUnitId("ownLeader"), new WorldStackId("Own"), player.Id, leader, new WorldPosition(0, 0), []);
        WorldStack allied = UnitStack(new WorldUnitId("alliedLeader"), new WorldStackId("Allied"), ally.Id, leader, new WorldPosition(1, 0), []);
        WorldStack theirs = UnitStack(new WorldUnitId("theirsLeader"), new WorldStackId("Theirs"), enemy.Id, leader, new WorldPosition(1, 1), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(ally.LordId, ally.Race, LordCategory.Warrior))
            .WithPlayer(ally)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithRelation(alliance)
            .WithStack(own)
            .WithStack(allied)
            .WithStack(theirs)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(WeakenSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    WeakenSpellId,
                    new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(own.Id),
                    new WorldUnitId("ownLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(allied.Id),
                    new WorldUnitId("alliedLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(theirs.Id),
                    new WorldUnitId("theirsLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id))
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks
                    .SetItem(own.Id, UnitStack(new WorldUnitId("ownLeader"), own.Id, player.Id, leader, new WorldPosition(0, 0), [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)]))
                    .SetItem(allied.Id, UnitStack(new WorldUnitId("alliedLeader"), allied.Id, ally.Id, leader, new WorldPosition(1, 0), [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)]))
                    .SetItem(theirs.Id, UnitStack(new WorldUnitId("theirsLeader"), theirs.Id, enemy.Id, leader, new WorldPosition(1, 1), [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)]))
            }));
    }

    [Test]
    public void GlobalCastTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = WeakenSpell(areaRadius: null);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [WeakenSpellId])
        };

        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack near = UnitStack(new WorldUnitId("nearLeader"), new WorldStackId("Near"), enemy.Id, leader, new WorldPosition(0, 0), []);
        WorldStack own = UnitStack(new WorldUnitId("ownLeader"), new WorldStackId("Own"), player.Id, leader, new WorldPosition(1, 1), []);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), new WorldStackId("Far"), enemy.Id, leader, new WorldPosition(2, 2), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(near)
            .WithStack(own)
            .WithStack(far)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(WeakenSpellId, Target: null),
            [
                new WorldSpellCastEvent(player.Id, WeakenSpellId, Target: null, WorldResourceSet.Empty, WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(near.Id),
                    new WorldUnitId("nearLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(far.Id),
                    new WorldUnitId("farLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id))
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks
                    .SetItem(near.Id, near with
                    {
                        Units = new UnitGrid<WorldUnit>.Builder()
                            .Place(TestHelpers.SimpleUnit(new WorldUnitId("nearLeader"), leader) with { Modifiers = [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)] }, GridPosition.BackBottom, false)
                            .Build()
                    })
                    .SetItem(far.Id, far with
                    {
                        Units = new UnitGrid<WorldUnit>.Builder()
                            .Place(TestHelpers.SimpleUnit(new WorldUnitId("farLeader"), leader) with { Modifiers = [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)] }, GridPosition.BackBottom, false)
                            .Build()
                    })
            }));
    }

    [Test]
    public void MovementLimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = WeakenSpell(areaRadius: 0);

        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                MaxMovement = new UnitStatModifier(0, -100, 0)
            }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [WeakenSpellId])
        };

        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);
        WorldStack theirs = UnitStack(new WorldUnitId("theirsLeader"), new WorldStackId("Theirs"), enemy.Id, leader, new WorldPosition(0, 0), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(modifier)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(theirs)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(WeakenSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    WeakenSpellId,
                    new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(theirs.Id),
                    new WorldUnitId("theirsLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)),
                new WorldStackMovementConsumedEvent(theirs.Id, 0)
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks.SetItem(theirs.Id, theirs with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(TestHelpers.SimpleUnit(new WorldUnitId("theirsLeader"), leader) with { Modifiers = [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)] }, GridPosition.BackBottom, false)
                        .Build(),
                    MovementPoints = 0
                })
            }));
    }

    [Test]
    public void DurationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = WeakenSpell(areaRadius: 0);

        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                MaxMovement = new UnitStatModifier(0, -100, 0)
            }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [WeakenSpellId])
        };

        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);
        WorldStack theirs = UnitStack(new WorldUnitId("theirsLeader"), new WorldStackId("Theirs"), enemy.Id, leader, new WorldPosition(0, 0), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(modifier)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(theirs)
            .Build();

        engine.DispatchCommand(new WorldCastSpellCommand(WeakenSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)));

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(player.Id),
            new WorldTurnStartingEvent(enemy.Id),
            new WorldTurnStartedEvent(enemy.Id),
            new WorldStackMovementRestoredEvent(theirs.Id, 0),
            new WorldTurnResourcesGeneratedEvent(enemy.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0))
        ]);

        Assert.That(engine.State.Stacks[theirs.Id], Is.EqualTo(theirs with
        {
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(
                    TestHelpers.SimpleUnit(new WorldUnitId("theirsLeader"), leader) with
                    {
                        Modifiers = [UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)]
                    },
                    GridPosition.BackBottom,
                    false)
                .Build(),
            MovementPoints = 0
        }));

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(enemy.Id),
            new WorldRoundEndedEvent(),
            new WorldRoundStartedEvent(),
            new WorldTurnStartingEvent(player.Id),
            new WorldUnitModifierExpiredEvent(new WorldUnitGroup.Stack(theirs.Id), new WorldUnitId("theirsLeader"), ModifierId),
            new WorldTurnStartedEvent(player.Id),
            new WorldTurnResourcesGeneratedEvent(player.Id, new WorldResourceSet(100, 25, 0, 0, 0, 0))
        ]);

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(player.Id),
            new WorldTurnStartingEvent(enemy.Id),
            new WorldTurnStartedEvent(enemy.Id),
            new WorldStackMovementRestoredEvent(theirs.Id, 6),
            new WorldTurnResourcesGeneratedEvent(enemy.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0))
        ]);

        Assert.That(engine.State.Stacks[theirs.Id], Is.EqualTo(theirs));
    }

    [Test]
    public void WeakerBoostSpellHitpointsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = WeakenSpell(areaRadius: 0);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = -60 }
        };
        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(50, 0, 0) }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [WeakenSpellId])
        };

        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);
        WorldStack theirs = TestHelpers.SimpleStack(
            new WorldStackId("Theirs"),
            enemy.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(
                    TestHelpers.SimpleUnit(new WorldUnitId("theirsLeader"), leader) with
                    {
                        Hitpoints = 150,
                        Modifiers = [UnitModifier.FromSpell(blessing.Id, 1, enemy.Id)]
                    },
                    GridPosition.BackBottom,
                    false)
                .Build(),
            movementPoints: 6);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(modifier)
            .WithDefinition(blessing)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(theirs)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(WeakenSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    WeakenSpellId,
                    new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(theirs.Id),
                    new WorldUnitId("theirsLeader"),
                    UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id))
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(WeakenSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks.SetItem(theirs.Id, theirs with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(
                            TestHelpers.SimpleUnit(new WorldUnitId("theirsLeader"), leader) with
                            {
                                Hitpoints = 120,
                                Modifiers = [UnitModifier.FromSpell(blessing.Id, 1, enemy.Id), UnitModifier.FromWeakenSpell(ModifierId, 1, player.Id)]
                            },
                            GridPosition.BackBottom,
                            false)
                        .Build()
                })
            }));
    }
}
