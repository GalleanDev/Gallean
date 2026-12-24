using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineBoostSpellTests
{
    private static readonly WorldSpellDefinitionId BoostSpellId = new("boost");
    private static readonly UnitModifierDefinitionId ModifierId = new("modifier");

    private static WorldSpellDefinition BoostSpell(int? areaRadius)
    {
        return TestHelpers.SimpleSpellDefinition(BoostSpellId, new WorldBoostSpellEffect(ModifierId)) with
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
    public void EnchantsOwnUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldStack stack = UnitStack(new WorldUnitId("stack1Leader"), new WorldStackId("Stack1"), player.Id, leader, new WorldPosition(0, 0), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    BoostSpellId,
                    new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(stack.Id),
                    new WorldUnitId("stack1Leader"),
                    UnitModifier.FromSpell(ModifierId, 1, player.Id))
            ]);
    }

    [Test]
    public void AlreadyBoostedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldStack stack = UnitStack(
            new WorldUnitId("stack1Leader"),
            new WorldStackId("Stack1"),
            player.Id,
            leader,
            new WorldPosition(0, 0),
            [UnitModifier.FromSpell(ModifierId, 1, player.Id)]);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        engine.CheckCommandError(
            new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            WorldCommandError.SpellTargetInvalid);
    }

    [Test]
    public void EnemyStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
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
            new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    BoostSpellId,
                    new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(own.Id),
                    new WorldUnitId("ownLeader"),
                    UnitModifier.FromSpell(ModifierId, 1, player.Id)),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(theirs.Id),
                    new WorldUnitId("theirsLeader"),
                    UnitModifier.FromSpell(ModifierId, 1, player.Id))
            ]);
    }

    [Test]
    public void GlobalCastTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: null);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldStack near = UnitStack(new WorldUnitId("nearLeader"), new WorldStackId("Near"), player.Id, leader, new WorldPosition(0, 0), []);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), new WorldStackId("Far"), player.Id, leader, new WorldPosition(2, 2), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(near)
            .WithStack(far)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(BoostSpellId, Target: null),
            [
                new WorldSpellCastEvent(player.Id, BoostSpellId, Target: null, WorldResourceSet.Empty, WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(near.Id),
                    new WorldUnitId("nearLeader"),
                    UnitModifier.FromSpell(ModifierId, 1, player.Id)),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(far.Id),
                    new WorldUnitId("farLeader"),
                    UnitModifier.FromSpell(ModifierId, 1, player.Id))
            ]);
    }

    [Test]
    public void LargeUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                IsLarge = true
            };

        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader), GridPosition.FrontBottom, true)
                .Build(),
            movementPoints: 6);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    BoostSpellId,
                    new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(stack.Id),
                    new WorldUnitId("leader"),
                    UnitModifier.FromSpell(ModifierId, 1, player.Id))
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks.SetItem(stack.Id, stack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Modifiers = [UnitModifier.FromSpell(ModifierId, 1, player.Id)] }, GridPosition.FrontBottom, true)
                        .Build()
                })
            }));
    }

    [Test]
    public void ModifierLimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldStack stack = UnitStack(
            new WorldUnitId("stack1Leader"),
            new WorldStackId("Stack1"),
            player.Id,
            leader,
            new WorldPosition(0, 0),
            [
                UnitModifier.Permanent(new UnitModifierDefinitionId("carried1")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("carried2")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("carried3")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("carried4")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("carried5")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("carried6")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("carried7")),
                UnitModifier.Permanent(new UnitModifierDefinitionId("carried8"))
            ]);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleModifier("carried1"))
            .WithDefinition(TestHelpers.SimpleModifier("carried2"))
            .WithDefinition(TestHelpers.SimpleModifier("carried3"))
            .WithDefinition(TestHelpers.SimpleModifier("carried4"))
            .WithDefinition(TestHelpers.SimpleModifier("carried5"))
            .WithDefinition(TestHelpers.SimpleModifier("carried6"))
            .WithDefinition(TestHelpers.SimpleModifier("carried7"))
            .WithDefinition(TestHelpers.SimpleModifier("carried8"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    BoostSpellId,
                    new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(stack.Id),
                    new WorldUnitId("stack1Leader"),
                    UnitModifier.FromSpell(ModifierId, 1, player.Id))
            ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks.SetItem(stack.Id, stack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(
                            TestHelpers.SimpleUnit(new WorldUnitId("stack1Leader"), leader) with
                            {
                                Modifiers =
                                [
                                    UnitModifier.Permanent(new UnitModifierDefinitionId("carried1")),
                                    UnitModifier.Permanent(new UnitModifierDefinitionId("carried2")),
                                    UnitModifier.Permanent(new UnitModifierDefinitionId("carried3")),
                                    UnitModifier.Permanent(new UnitModifierDefinitionId("carried4")),
                                    UnitModifier.Permanent(new UnitModifierDefinitionId("carried5")),
                                    UnitModifier.Permanent(new UnitModifierDefinitionId("carried6")),
                                    UnitModifier.Permanent(new UnitModifierDefinitionId("carried7")),
                                    UnitModifier.Permanent(new UnitModifierDefinitionId("carried8")),
                                    UnitModifier.FromSpell(ModifierId, 1, player.Id)
                                ]
                            },
                            GridPosition.BackBottom,
                            false)
                        .Build()
                })
            }));
    }

    [Test]
    public void AlliedStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldPlayer ally = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldRelation alliance = new(
            new WorldRelationId(WorldRace.Undead, WorldRace.Human),
            Current: 100,
            Previous: 100,
            Alliance: true,
            AllianceTurn: 1,
            PermanentWar: false,
            PermanentAlliance: false);

        WorldStack own = UnitStack(new WorldUnitId("ownLeader"), new WorldStackId("Own"), player.Id, leader, new WorldPosition(0, 0), []);
        WorldStack allied = UnitStack(new WorldUnitId("alliedLeader"), new WorldStackId("Allied"), ally.Id, leader, new WorldPosition(1, 1), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(ally.LordId, ally.Race, LordCategory.Warrior))
            .WithPlayer(ally)
            .WithRelation(alliance)
            .WithStack(own)
            .WithStack(allied)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    BoostSpellId,
                    new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(allied.Id),
                    new WorldUnitId("alliedLeader"),
                    UnitModifier.FromSpell(ModifierId, 1, player.Id))
            ]);
    }

    [Test]
    public void GlobalCastAlliedStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: null);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldPlayer ally = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldRelation alliance = new(
            new WorldRelationId(WorldRace.Undead, WorldRace.Human),
            Current: 100,
            Previous: 100,
            Alliance: true,
            AllianceTurn: 1,
            PermanentWar: false,
            PermanentAlliance: false);

        WorldStack own = UnitStack(new WorldUnitId("ownLeader"), new WorldStackId("Own"), player.Id, leader, new WorldPosition(0, 0), []);
        WorldStack allied = UnitStack(new WorldUnitId("alliedLeader"), new WorldStackId("Allied"), ally.Id, leader, new WorldPosition(1, 1), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(ally.LordId, ally.Race, LordCategory.Warrior))
            .WithPlayer(ally)
            .WithRelation(alliance)
            .WithStack(own)
            .WithStack(allied)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(BoostSpellId, Target: null),
            [
                new WorldSpellCastEvent(player.Id, BoostSpellId, Target: null, WorldResourceSet.Empty, WorldSpellCastSource.Player),
                new WorldUnitModifierAppliedEvent(
                    new WorldUnitGroup.Stack(own.Id),
                    new WorldUnitId("ownLeader"),
                    UnitModifier.FromSpell(ModifierId, 1, player.Id))
            ]);
    }

    [Test]
    public void StackInCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldStack inside = UnitStack(new WorldUnitId("insideLeader"), new WorldStackId("Inside"), player.Id, leader, new WorldPosition(5, 5), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier"))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithStack(inside)
            .Build();

        engine.CheckCommandError(
            new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(5, 5), Radius: 0)),
            WorldCommandError.SpellTargetInCity);
    }

    [Test]
    public void FlatHitpointsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Hitpoints = 60 }, GridPosition.BackBottom, false)
                .Build(),
            movementPoints: 6);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier") with { Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(Flat: 50, Percent: 0, 0) } })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        engine.DispatchCommand(new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)));

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks.SetItem(stack.Id, stack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(
                            TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with
                            {
                                Hitpoints = 110,
                                Modifiers = [UnitModifier.FromSpell(ModifierId, 1, player.Id)]
                            },
                            GridPosition.BackBottom,
                            false)
                        .Build()
                })
            }));
    }

    [Test]
    public void PercentHitpointsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Hitpoints = 60 }, GridPosition.BackBottom, false)
                .Build(),
            movementPoints: 6);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleModifier("modifier") with { Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(Flat: 0, Percent: 50, 0) } })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        engine.DispatchCommand(new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)));

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks.SetItem(stack.Id, stack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(
                            TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with
                            {
                                Hitpoints = 60,
                                Modifiers = [UnitModifier.FromSpell(ModifierId, 1, player.Id)]
                            },
                            GridPosition.BackBottom,
                            false)
                        .Build()
                })
            }));
    }

    [Test]
    public void DurationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);

        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                MaxMovement = new UnitStatModifier(0, 30, 0)
            }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);
        WorldStack stack = UnitStack(new WorldUnitId("stack1Leader"), new WorldStackId("Stack1"), player.Id, leader, new WorldPosition(0, 0), []);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(modifier)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(stack)
            .Build();

        engine.DispatchCommand(new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)));

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(player.Id),
            new WorldTurnStartingEvent(enemy.Id),
            new WorldTurnStartedEvent(enemy.Id),
            new WorldTurnResourcesGeneratedEvent(enemy.Id, new WorldResourceSet(100, 0, 0, 25, 0, 0))
        ]);

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(enemy.Id),
            new WorldRoundEndedEvent(),
            new WorldRoundStartedEvent(),
            new WorldTurnStartingEvent(player.Id),
            new WorldUnitModifierExpiredEvent(new WorldUnitGroup.Stack(stack.Id), new WorldUnitId("stack1Leader"), ModifierId),
            new WorldTurnStartedEvent(player.Id),
            new WorldStackMovementRestoredEvent(stack.Id, 20),
            new WorldTurnResourcesGeneratedEvent(player.Id, new WorldResourceSet(100, 25, 0, 0, 0, 0))
        ]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with { MovementPoints = 20 }));
    }

    [Test]
    public void WeakerFlatHitpointsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition spell = BoostSpell(areaRadius: 0);
        UnitModifierDefinition weaker = TestHelpers.SimpleModifier("weaker") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = -60 }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [BoostSpellId])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with { Hitpoints = 60, Modifiers = [UnitModifier.Permanent(weaker.Id)] }, GridPosition.BackBottom, false)
                .Build(),
            movementPoints: 6);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(spell)
            .WithDefinition(weaker)
            .WithDefinition(TestHelpers.SimpleModifier("modifier") with { Effects = TestHelpers.SimpleModifierEffects() with { Hitpoints = new UnitStatModifier(Flat: 50, Percent: 0, 0) } })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        engine.DispatchCommand(new WorldCastSpellCommand(BoostSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)));

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Players = engine.State.Players.SetItem(player.Id, player with
                {
                    Spellbook = player.Spellbook with
                    {
                        CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    },
                    TurnActions = new WorldPlayerTurnActions
                    {
                        SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(BoostSpellId, 1)
                    }
                }),
                Stacks = engine.State.Stacks.SetItem(stack.Id, stack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(
                            TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader) with
                            {
                                Hitpoints = 80,
                                Modifiers = [UnitModifier.Permanent(weaker.Id), UnitModifier.FromSpell(ModifierId, 1, player.Id)]
                            },
                            GridPosition.BackBottom,
                            false)
                        .Build()
                })
            }));
    }
}
