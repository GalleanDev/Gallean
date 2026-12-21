using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineAiSpellTests
{
    private static WorldSpellDefinition Spell(string id, int level, WorldAbstractSpellEffect effect)
    {
        return TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId(id), effect) with
        {
            Race = WorldRace.Undead,
            Level = level,
            CastingCost = new WorldResourceSet(0, 50, 0, 0, 0, 0)
        };
    }

    private static WorldSpellDefinition GlobalSpell(string id, int level, WorldAbstractSpellEffect effect)
    {
        return Spell(id, level, effect) with
        {
            AreaRadius = null
        };
    }

    private static WorldPlayerBuildingDefinition MageGuild()
    {
        return TestHelpers.SimpleBuildingDefinition(new WorldPlayerBuildingDefinitionId("MageGuild"), WorldPlayerBuildingCategory.Spell);
    }

    private static WorldStack UnitStack(WorldUnitId leaderId, string id, WorldPlayerId ownerId, WorldPosition position, UnitDefinition leader, int hitpoints)
    {
        return TestHelpers.SimpleStack(
            new WorldStackId(id),
            ownerId,
            position,
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(leaderId, leader) with { Hitpoints = hitpoints }, GridPosition.BackCenter, false)
                .Build(),
            movementPoints: 0);
    }

    [Test]
    public void ResearchTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);

        WorldSpellDefinition heal = Spell("heal", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition boost = Spell("boost", level: 1, new WorldBoostSpellEffect(new UnitModifierDefinitionId("modifier")));
        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40));
        WorldSpellDefinition strongAttack = Spell("strongAttack", level: 2, new WorldAttackSpellEffect(UnitAttackSource.Fire, 80));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([MageGuild().Id], [MageGuild().Id]),
            Spellbook = new WorldPlayerSpellbook([heal.Id, boost.Id, attack.Id, strongAttack.Id], [])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(5, player.Id))
            .WithDefinition(MageGuild())
            .WithDefinition(heal)
            .WithDefinition(boost)
            .WithDefinition(attack)
            .WithDefinition(strongAttack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, heal.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, boost.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, attack.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, strongAttack.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P3 1000] Research attack"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(400, 0, 0, 0, 0, 0),
            Spellbook = player.Spellbook with { Acquired = [attack.Id] },
            TurnActions = new WorldPlayerTurnActions { SpellResearched = true }
        }));
    }

    [Test]
    public void ResearchOffTurnTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);

        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([MageGuild().Id], [MageGuild().Id]),
            Spellbook = new WorldPlayerSpellbook([attack.Id], [])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(4, player.Id))
            .WithDefinition(MageGuild())
            .WithDefinition(attack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, attack.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
    }

    [Test]
    public void CastAttackNearCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([attack.Id], [attack.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack near = UnitStack(new WorldUnitId("nearLeader"), "Near", enemy.Id, new WorldPosition(10, 10), leader, hitpoints: 100);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(attack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithStack(far)
            .WithStack(near)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast attack -> (10, 10)"
        ]));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(far.Id, far with { MovementPoints = 6 }),
            new KeyValuePair<WorldStackId, WorldStack>(near.Id, UnitStack(new WorldUnitId("nearLeader"), "Near", enemy.Id, new WorldPosition(10, 10), leader, hitpoints: 80) with { MovementPoints = 6 })
        ])));
    }

    [Test]
    public void DefendedCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([attack.Id], [attack.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack defender = UnitStack(new WorldUnitId("defenderLeader"), "Defender", player.Id, new WorldPosition(5, 5), leader, hitpoints: 100);
        WorldStack near = UnitStack(new WorldUnitId("nearLeader"), "Near", enemy.Id, new WorldPosition(10, 10), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(attack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(defender)
            .WithStack(near)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(defender.Id, defender),
            new KeyValuePair<WorldStackId, WorldStack>(near.Id, near with { MovementPoints = 6 })
        ])));
    }

    [Test]
    public void StandOrderStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([attack.Id], [attack.Id])
        };
        WorldPlayer neutral = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map);

        WorldStack guard = UnitStack(new WorldUnitId("guardLeader"), "Guard", neutral.Id, new WorldPosition(10, 10), leader, hitpoints: 100) with
        {
            Order = WorldStackOrder.Stand.Instance
        };

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(attack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(neutral.LordId, neutral.Race, LordCategory.Warrior))
            .WithPlayer(neutral)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithStack(guard)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(guard.Id, guard with { MovementPoints = 6 })
        ])));
    }

    [Test]
    public void CastHealTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition heal = Spell("heal", level: 1, new WorldHealSpellEffect(30));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([heal.Id], [heal.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack scratched = UnitStack(new WorldUnitId("scratchedLeader"), "Scratched", player.Id, new WorldPosition(0, 0), leader, hitpoints: 60);
        WorldStack wounded = UnitStack(new WorldUnitId("woundedLeader"), "Wounded", player.Id, new WorldPosition(5, 5), leader, hitpoints: 40);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(heal)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(scratched)
            .WithStack(wounded)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast heal -> (5, 5)"
        ]));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(scratched.Id, scratched),
            new KeyValuePair<WorldStackId, WorldStack>(wounded.Id, UnitStack(new WorldUnitId("woundedLeader"), "Wounded", player.Id, new WorldPosition(5, 5), leader, hitpoints: 70))
        ])));
    }

    [Test]
    public void AreaSpellTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40)) with
        {
            AreaRadius = 1
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([attack.Id], [attack.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack own = UnitStack(new WorldUnitId("ownLeader"), "Own", player.Id, new WorldPosition(11, 10), leader, hitpoints: 100);
        WorldStack near = UnitStack(new WorldUnitId("nearLeader"), "Near", enemy.Id, new WorldPosition(10, 10), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(attack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(own)
            .WithStack(near)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(near.Id, near with { MovementPoints = 6 }),
            new KeyValuePair<WorldStackId, WorldStack>(own.Id, own)
        ])));
    }

    [Test]
    public void ResearchSkipsNonAiSpellTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);

        WorldSpellDefinition illusion = Spell("illusion", level: 1, new WorldSummonStackSpellEffect(new UnitDefinitionId("illusion"))) with
        {
            AiType = WorldAiSpellType.None
        };
        WorldSpellDefinition summon = Spell("summon", level: 1, new WorldSummonStackSpellEffect(new UnitDefinitionId("summon")));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([MageGuild().Id], [MageGuild().Id]),
            Spellbook = new WorldPlayerSpellbook([illusion.Id, summon.Id], [])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(5, player.Id))
            .WithDefinition(MageGuild())
            .WithDefinition(illusion)
            .WithDefinition(summon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, illusion.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, summon.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P3 1000] Research summon"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(400, 0, 0, 0, 0, 0),
            Spellbook = player.Spellbook with { Acquired = [summon.Id] },
            TurnActions = new WorldPlayerTurnActions { SpellResearched = true }
        }));
    }

    [Test]
    public void CastGlobalHealTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition heal = GlobalSpell("heal", level: 5, new WorldHealSpellEffect(30));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1001, 1001, 1001, 1001, 0),
            Spellbook = new WorldPlayerSpellbook([heal.Id], [heal.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack scratched = UnitStack(new WorldUnitId("scratchedLeader"), "Scratched", player.Id, new WorldPosition(5, 5), leader, hitpoints: 90);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(10)
            .WithDefinition(leader)
            .WithDefinition(heal)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(scratched)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast heal"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 951, 1001, 1001, 1001, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(heal.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(heal.Id, 1)
            }
        }));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(scratched.Id, UnitStack(new WorldUnitId("scratchedLeader"), "Scratched", player.Id, new WorldPosition(5, 5), leader, hitpoints: 100))
        ])));
    }

    [Test]
    public void GlobalHealLowSuggestedLevelTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition heal = GlobalSpell("heal", level: 5, new WorldHealSpellEffect(30));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1001, 1001, 1001, 1001, 0),
            Spellbook = new WorldPlayerSpellbook([heal.Id], [heal.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack scratched = UnitStack(new WorldUnitId("scratchedLeader"), "Scratched", player.Id, new WorldPosition(5, 5), leader, hitpoints: 90);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(9)
            .WithDefinition(leader)
            .WithDefinition(heal)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(scratched)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(scratched.Id, scratched)
        ])));
    }

    [Test]
    public void GlobalHealLowManaTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition heal = GlobalSpell("heal", level: 5, new WorldHealSpellEffect(30));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(5000, 1001, 1000, 1001, 1001, 5000),
            Spellbook = new WorldPlayerSpellbook([heal.Id], [heal.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack scratched = UnitStack(new WorldUnitId("scratchedLeader"), "Scratched", player.Id, new WorldPosition(5, 5), leader, hitpoints: 90);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(10)
            .WithDefinition(leader)
            .WithDefinition(heal)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(scratched)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(scratched.Id, scratched)
        ])));
    }

    [Test]
    public void GlobalHealUnwoundedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition heal = GlobalSpell("heal", level: 5, new WorldHealSpellEffect(30));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1001, 1001, 1001, 1001, 0),
            Spellbook = new WorldPlayerSpellbook([heal.Id], [heal.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack healthy = UnitStack(new WorldUnitId("healthyLeader"), "Healthy", player.Id, new WorldPosition(9, 9), leader, hitpoints: 100);
        WorldStack garrisoned = UnitStack(new WorldUnitId("garrisonedLeader"), "Garrisoned", player.Id, new WorldPosition(5, 5), leader, hitpoints: 10);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(10)
            .WithDefinition(leader)
            .WithDefinition(heal)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(healthy)
            .WithStack(garrisoned)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(garrisoned.Id, garrisoned),
            new KeyValuePair<WorldStackId, WorldStack>(healthy.Id, healthy)
        ])));
    }

    [Test]
    public void CastGlobalInvisibilityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition invisibility = GlobalSpell("invisibility", level: 5, new WorldInvisibilitySpellEffect());

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1001, 1001, 1001, 1001, 0),
            Spellbook = new WorldPlayerSpellbook([invisibility.Id], [invisibility.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack first = UnitStack(new WorldUnitId("firstLeader"), "First", player.Id, new WorldPosition(0, 5), leader, hitpoints: 100);
        WorldStack second = UnitStack(new WorldUnitId("secondLeader"), "Second", player.Id, new WorldPosition(5, 5), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(10)
            .WithDefinition(leader)
            .WithDefinition(invisibility)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(first)
            .WithStack(second)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast invisibility"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 951, 1001, 1001, 1001, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(invisibility.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(invisibility.Id, 1)
            }
        }));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(first.Id, first with { Concealed = true }),
            new KeyValuePair<WorldStackId, WorldStack>(second.Id, second with { Concealed = true })
        ])));
    }

    [Test]
    public void GlobalInvisibilitySingleStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition invisibility = GlobalSpell("invisibility", level: 5, new WorldInvisibilitySpellEffect());

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1001, 1001, 1001, 1001, 0),
            Spellbook = new WorldPlayerSpellbook([invisibility.Id], [invisibility.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack field = UnitStack(new WorldUnitId("fieldLeader"), "Field", player.Id, new WorldPosition(9, 9), leader, hitpoints: 100);
        WorldStack garrisoned = UnitStack(new WorldUnitId("garrisonedLeader"), "Garrisoned", player.Id, new WorldPosition(5, 5), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(10)
            .WithDefinition(leader)
            .WithDefinition(invisibility)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(field)
            .WithStack(garrisoned)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(field.Id, field),
            new KeyValuePair<WorldStackId, WorldStack>(garrisoned.Id, garrisoned)
        ])));
    }

    [Test]
    public void GlobalOncePerTurnTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition heal = GlobalSpell("heal", level: 4, new WorldHealSpellEffect(30));
        WorldSpellDefinition invisibility = GlobalSpell("invisibility", level: 5, new WorldInvisibilitySpellEffect());

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1001, 1001, 1001, 1001, 0),
            Spellbook = new WorldPlayerSpellbook([heal.Id, invisibility.Id], [heal.Id, invisibility.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack first = UnitStack(new WorldUnitId("firstLeader"), "First", player.Id, new WorldPosition(0, 5), leader, hitpoints: 90);
        WorldStack second = UnitStack(new WorldUnitId("secondLeader"), "Second", player.Id, new WorldPosition(5, 5), leader, hitpoints: 90);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(10)
            .WithDefinition(leader)
            .WithDefinition(heal)
            .WithDefinition(invisibility)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(first)
            .WithStack(second)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast invisibility"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 951, 1001, 1001, 1001, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(invisibility.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(invisibility.Id, 1)
            }
        }));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(first.Id, first with { Concealed = true }),
            new KeyValuePair<WorldStackId, WorldStack>(second.Id, second with { Concealed = true })
        ])));
    }

    [Test]
    public void TargetedSpellWithoutAiTypeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition unfog = Spell("unfog", level: 1, new WorldUnfogSpellEffect());

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([unfog.Id], [unfog.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack wounded = UnitStack(new WorldUnitId("woundedLeader"), "Wounded", player.Id, new WorldPosition(5, 5), leader, hitpoints: 40);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(unfog)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(wounded)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(wounded.Id, wounded)
        ])));
    }

    [Test]
    public void GlobalSpellWithoutAiTypeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition fog = GlobalSpell("fog", level: 5, new WorldFogSpellEffect());

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1001, 1001, 1001, 1001, 0),
            Spellbook = new WorldPlayerSpellbook([fog.Id], [fog.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack first = UnitStack(new WorldUnitId("firstLeader"), "First", player.Id, new WorldPosition(0, 0), leader, hitpoints: 100);
        WorldStack second = UnitStack(new WorldUnitId("secondLeader"), "Second", player.Id, new WorldPosition(9, 9), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(10)
            .WithDefinition(leader)
            .WithDefinition(fog)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(first)
            .WithStack(second)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(first.Id, first),
            new KeyValuePair<WorldStackId, WorldStack>(second.Id, second)
        ])));
    }

    [Test]
    public void CastLimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 1000, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition fire = Spell("fire", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 15));
        WorldSpellDefinition mind = Spell("mind", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Mind, 15));
        WorldSpellDefinition death = Spell("death", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Death, 15));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1000, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([fire.Id, mind.Id, death.Id], [fire.Id, mind.Id, death.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack threat = UnitStack(new WorldUnitId("threatLeader"), "Threat", enemy.Id, new WorldPosition(11, 5), leader, hitpoints: 1000);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(fire)
            .WithDefinition(mind)
            .WithDefinition(death)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithStack(threat)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast death -> (11, 5)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 950, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(death.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(death.Id, 1)
            }
        }));
    }

    [Test]
    public void RandomCastTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([attack.Id], [attack.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSeedRandomProvider(146))
            .WithDefinition(leader)
            .WithDefinition(attack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithStack(far)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast attack -> (15, 15)"
        ]));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(far.Id, UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 80) with { MovementPoints = 6 })
        ])));
    }

    [Test]
    public void RandomCastNeutralTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([attack.Id], [attack.Id])
        };
        WorldPlayer neutral = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map);

        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", neutral.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSeedRandomProvider(146))
            .WithDefinition(leader)
            .WithDefinition(attack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(neutral.LordId, neutral.Race, LordCategory.Warrior))
            .WithPlayer(neutral)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithStack(far)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
    }

    [Test]
    public void CastWeakenTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier");
        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(modifier.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([weaken.Id], [weaken.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 100);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(modifier)
            .WithDefinition(weaken)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(far)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 500] Cast weaken -> (6, 6)",
            "[P2 500] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 50, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken.Id, 1)
            }
        }));
    }

    [Test]
    public void CastRestoreMovementTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition restore = Spell("restore", level: 1, new WorldRestoreMovementSpellEffect(50));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([restore.Id], [restore.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack stopped = UnitStack(new WorldUnitId("stoppedLeader"), "Stopped", player.Id, new WorldPosition(0, 0), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(restore)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(stopped)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast restore -> (0, 0)"
        ]));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(stopped.Id, stopped with { MovementPoints = 3 })
        ])));
    }

    [Test]
    public void CastGlobalRestoreMovementTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition restore = GlobalSpell("restore", level: 4, new WorldRestoreMovementSpellEffect(100));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1001, 1001, 1001, 1001, 0),
            Spellbook = new WorldPlayerSpellbook([restore.Id], [restore.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);
        WorldSubrace subrace = new(new WorldSubraceId("undead"), player.Id, WorldSubraceType.Undead, new WorldObjectVariant(1));

        WorldStack first = UnitStack(new WorldUnitId("firstLeader"), "First", player.Id, new WorldPosition(0, 5), leader, hitpoints: 100) with
        {
            SubraceId = subrace.Id
        };
        WorldStack second = UnitStack(new WorldUnitId("secondLeader"), "Second", player.Id, new WorldPosition(5, 5), leader, hitpoints: 100) with
        {
            SubraceId = subrace.Id
        };

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithSuggestedLevel(10)
            .WithDefinition(leader)
            .WithDefinition(restore)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(subrace)
            .WithStack(first)
            .WithStack(second)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast restore"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 951, 1001, 1001, 1001, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(restore.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(restore.Id, 1)
            }
        }));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(first.Id, first with { MovementPoints = 6 }),
            new KeyValuePair<WorldStackId, WorldStack>(second.Id, second with { MovementPoints = 6 })
        ])));
    }

    [Test]
    public void RandomCastWeakenTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier");
        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(modifier.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([weaken.Id], [weaken.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSeedRandomProvider(146))
            .WithDefinition(leader)
            .WithDefinition(modifier)
            .WithDefinition(weaken)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithStack(far)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast weaken -> (15, 15)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 50, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken.Id, 1)
            }
        }));
    }

    [Test]
    public void WeakenCastLimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 1000, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier");
        WorldSpellDefinition attack = Spell("attack", level: 2, new WorldAttackSpellEffect(UnitAttackSource.Fire, 15));
        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(modifier.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1000, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([attack.Id, weaken.Id], [attack.Id, weaken.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(12, 9), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack threat = UnitStack(new WorldUnitId("threatLeader"), "Threat", enemy.Id, new WorldPosition(11, 5), leader, hitpoints: 1000);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(modifier)
            .WithDefinition(attack)
            .WithDefinition(weaken)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(threat)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P4 1000] Cast attack -> (11, 5)",
            "[P1 1000] Move Attacker -> (9, 6)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 950, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(attack.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(attack.Id, 1)
            }
        }));
    }

    [Test]
    public void WeakenNoAttackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition paralysis = TestHelpers.SimpleModifier("paralysis") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                MaxMovement = new UnitStatModifier(0, -100, 0)
            }
        };
        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(paralysis.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1000, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([weaken.Id], [weaken.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack guard = UnitStack(new WorldUnitId("guardLeader"), "Guard", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with
        {
            MovementPoints = 6,
            Order = WorldStackOrder.Stand.Instance
        };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 100) with { MovementPoints = 6 };

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(paralysis)
            .WithDefinition(weaken)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithStack(guard)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.EqualTo(Array.Empty<string>()));

        WorldCommandResult endTurnResult = session.World.DispatchCommand(new WorldEndTurnCommand());
        Assert.That(endTurnResult.Error, Is.Null);

        Assert.That(TestWorldAiTraceFormatter.Format(runner.PlayTurn()), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(100, 1025, 0, 0, 0, 0)
        }));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(guard.Id, guard),
            new KeyValuePair<WorldStackId, WorldStack>(target.Id, target)
        ])));
    }
    [Test]
    public void CastSummonTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitDefinition creature = TestHelpers.SimpleUnitDefinition("creature", maxHitpoints: 50, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Summon,
            Leadership = 1,
            MovementPoints = 20,
            Lifetime = 1
        };
        WorldSpellDefinition summon = Spell("summon", level: 1, new WorldSummonStackSpellEffect(creature.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([summon.Id], [summon.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 100);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(creature)
            .WithDefinition(summon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(far)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 500] Cast summon -> (7, 5)",
            "[P2 500] Move Stack0001 -> (6, 6) (Defender wins)",
            "[P2 581] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 50, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(summon.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(summon.Id, 1)
            }
        }));
    }

    [Test]
    public void CastWeakenAndSummonTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitDefinition creature = TestHelpers.SimpleUnitDefinition("creature", maxHitpoints: 50, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Summon,
            Leadership = 1,
            MovementPoints = 20,
            Lifetime = 1
        };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier");
        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(modifier.Id));
        WorldSpellDefinition summon = Spell("summon", level: 2, new WorldSummonStackSpellEffect(creature.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([summon.Id, weaken.Id], [summon.Id, weaken.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 100);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(creature)
            .WithDefinition(modifier)
            .WithDefinition(weaken)
            .WithDefinition(summon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(far)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 500] Cast weaken -> (6, 6)",
            "[P2 500] Cast summon -> (7, 5)",
            "[P2 500] Move Stack0001 -> (6, 6) (Defender wins)",
            "[P2 581] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 0, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(summon.Id, 1).Add(weaken.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(summon.Id, 1).Add(weaken.Id, 1)
            }
        }));
    }

    [Test]
    public void SummonNeutralTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitDefinition creature = TestHelpers.SimpleUnitDefinition("creature", maxHitpoints: 50, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Summon,
            Leadership = 1,
            MovementPoints = 20,
            Lifetime = 1
        };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier");
        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(modifier.Id));
        WorldSpellDefinition summon = Spell("summon", level: 2, new WorldSummonStackSpellEffect(creature.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([summon.Id, weaken.Id], [summon.Id, weaken.Id])
        };
        WorldPlayer neutral = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", neutral.Id, new WorldPosition(6, 6), leader, hitpoints: 80);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(creature)
            .WithDefinition(modifier)
            .WithDefinition(weaken)
            .WithDefinition(summon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(neutral.LordId, neutral.Race, LordCategory.Warrior))
            .WithPlayer(neutral)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 34] Cast weaken -> (6, 6)",
            "[P2 34] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 50, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken.Id, 1)
            }
        }));
    }

    [Test]
    public void SummonNearCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitDefinition creature = TestHelpers.SimpleUnitDefinition("creature", maxHitpoints: 50, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Summon,
            Leadership = 1,
            MovementPoints = 20,
            Lifetime = 1
        };
        WorldSpellDefinition summon = Spell("summon", level: 1, new WorldSummonStackSpellEffect(creature.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([summon.Id], [summon.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack near = UnitStack(new WorldUnitId("nearLeader"), "Near", enemy.Id, new WorldPosition(10, 10), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(creature)
            .WithDefinition(summon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("Capital"), player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithStack(near)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
        Assert.That(session.World.State.Stacks, Is.EqualTo(ImmutableSortedDictionary.CreateRange([
            new KeyValuePair<WorldStackId, WorldStack>(near.Id, near with { MovementPoints = 6 })
        ])));
    }

    [Test]
    public void SummonWeakTargetTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitDefinition creature = TestHelpers.SimpleUnitDefinition("creature", maxHitpoints: 50, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Summon,
            Leadership = 1,
            MovementPoints = 20,
            Lifetime = 1
        };
        WorldSpellDefinition summon = Spell("summon", level: 1, new WorldSummonStackSpellEffect(creature.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([summon.Id], [summon.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 30);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(creature)
            .WithDefinition(summon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 653] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
    }

    [Test]
    public void CastWeakenEasyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition modifier1 = TestHelpers.SimpleModifier("modifier1");
        UnitModifierDefinition modifier2 = TestHelpers.SimpleModifier("modifier2");
        UnitModifierDefinition modifier3 = TestHelpers.SimpleModifier("modifier3");
        UnitModifierDefinition modifier4 = TestHelpers.SimpleModifier("modifier4");
        WorldSpellDefinition weaken1 = Spell("weaken1", level: 1, new WorldWeakenSpellEffect(modifier1.Id));
        WorldSpellDefinition weaken2 = Spell("weaken2", level: 2, new WorldWeakenSpellEffect(modifier2.Id));
        WorldSpellDefinition weaken3 = Spell("weaken3", level: 3, new WorldWeakenSpellEffect(modifier3.Id));
        WorldSpellDefinition weaken4 = Spell("weaken4", level: 4, new WorldWeakenSpellEffect(modifier4.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1000, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook(
                [weaken1.Id, weaken2.Id, weaken3.Id, weaken4.Id],
                [weaken1.Id, weaken2.Id, weaken3.Id, weaken4.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 20);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Easy)
            .WithDefinition(leader)
            .WithDefinition(modifier1)
            .WithDefinition(modifier2)
            .WithDefinition(modifier3)
            .WithDefinition(modifier4)
            .WithDefinition(weaken1)
            .WithDefinition(weaken2)
            .WithDefinition(weaken3)
            .WithDefinition(weaken4)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 695] Cast weaken4 -> (6, 6)",
            "[P2 695] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 950, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken4.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken4.Id, 1)
            }
        }));
    }

    [Test]
    public void CastWeakenAverageTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition modifier1 = TestHelpers.SimpleModifier("modifier1");
        UnitModifierDefinition modifier2 = TestHelpers.SimpleModifier("modifier2");
        UnitModifierDefinition modifier3 = TestHelpers.SimpleModifier("modifier3");
        UnitModifierDefinition modifier4 = TestHelpers.SimpleModifier("modifier4");
        WorldSpellDefinition weaken1 = Spell("weaken1", level: 1, new WorldWeakenSpellEffect(modifier1.Id));
        WorldSpellDefinition weaken2 = Spell("weaken2", level: 2, new WorldWeakenSpellEffect(modifier2.Id));
        WorldSpellDefinition weaken3 = Spell("weaken3", level: 3, new WorldWeakenSpellEffect(modifier3.Id));
        WorldSpellDefinition weaken4 = Spell("weaken4", level: 4, new WorldWeakenSpellEffect(modifier4.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1000, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook(
                [weaken1.Id, weaken2.Id, weaken3.Id, weaken4.Id],
                [weaken1.Id, weaken2.Id, weaken3.Id, weaken4.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 20);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Average)
            .WithDefinition(leader)
            .WithDefinition(modifier1)
            .WithDefinition(modifier2)
            .WithDefinition(modifier3)
            .WithDefinition(modifier4)
            .WithDefinition(weaken1)
            .WithDefinition(weaken2)
            .WithDefinition(weaken3)
            .WithDefinition(weaken4)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 695] Cast weaken4 -> (6, 6)",
            "[P2 695] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 950, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken4.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(weaken4.Id, 1)
            }
        }));
    }

    [Test]
    public void CastWeakenHardTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition modifier1 = TestHelpers.SimpleModifier("modifier1");
        UnitModifierDefinition modifier2 = TestHelpers.SimpleModifier("modifier2");
        UnitModifierDefinition modifier3 = TestHelpers.SimpleModifier("modifier3");
        UnitModifierDefinition modifier4 = TestHelpers.SimpleModifier("modifier4");
        WorldSpellDefinition weaken1 = Spell("weaken1", level: 1, new WorldWeakenSpellEffect(modifier1.Id));
        WorldSpellDefinition weaken2 = Spell("weaken2", level: 2, new WorldWeakenSpellEffect(modifier2.Id));
        WorldSpellDefinition weaken3 = Spell("weaken3", level: 3, new WorldWeakenSpellEffect(modifier3.Id));
        WorldSpellDefinition weaken4 = Spell("weaken4", level: 4, new WorldWeakenSpellEffect(modifier4.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1000, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook(
                [weaken1.Id, weaken2.Id, weaken3.Id, weaken4.Id],
                [weaken1.Id, weaken2.Id, weaken3.Id, weaken4.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 20);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Hard)
            .WithDefinition(leader)
            .WithDefinition(modifier1)
            .WithDefinition(modifier2)
            .WithDefinition(modifier3)
            .WithDefinition(modifier4)
            .WithDefinition(weaken1)
            .WithDefinition(weaken2)
            .WithDefinition(weaken3)
            .WithDefinition(weaken4)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 148] Cast weaken4 -> (6, 6)",
            "[P2 148] Cast weaken3 -> (6, 6)",
            "[P2 148] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 900, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty
                    .Add(weaken3.Id, 1)
                    .Add(weaken4.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty
                    .Add(weaken3.Id, 1)
                    .Add(weaken4.Id, 1)
            }
        }));
    }

    [Test]
    public void CastWeakenVeryHardTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition modifier1 = TestHelpers.SimpleModifier("modifier1");
        UnitModifierDefinition modifier2 = TestHelpers.SimpleModifier("modifier2");
        UnitModifierDefinition modifier3 = TestHelpers.SimpleModifier("modifier3");
        UnitModifierDefinition modifier4 = TestHelpers.SimpleModifier("modifier4");
        WorldSpellDefinition weaken1 = Spell("weaken1", level: 1, new WorldWeakenSpellEffect(modifier1.Id));
        WorldSpellDefinition weaken2 = Spell("weaken2", level: 2, new WorldWeakenSpellEffect(modifier2.Id));
        WorldSpellDefinition weaken3 = Spell("weaken3", level: 3, new WorldWeakenSpellEffect(modifier3.Id));
        WorldSpellDefinition weaken4 = Spell("weaken4", level: 4, new WorldWeakenSpellEffect(modifier4.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 1000, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook(
                [weaken1.Id, weaken2.Id, weaken3.Id, weaken4.Id],
                [weaken1.Id, weaken2.Id, weaken3.Id, weaken4.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 20);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.VeryHard)
            .WithDefinition(leader)
            .WithDefinition(modifier1)
            .WithDefinition(modifier2)
            .WithDefinition(modifier3)
            .WithDefinition(modifier4)
            .WithDefinition(weaken1)
            .WithDefinition(weaken2)
            .WithDefinition(weaken3)
            .WithDefinition(weaken4)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 148] Cast weaken4 -> (6, 6)",
            "[P2 148] Cast weaken3 -> (6, 6)",
            "[P2 148] Cast weaken2 -> (6, 6)",
            "[P2 148] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 850, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty
                    .Add(weaken2.Id, 1)
                    .Add(weaken3.Id, 1)
                    .Add(weaken4.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty
                    .Add(weaken2.Id, 1)
                    .Add(weaken3.Id, 1)
                    .Add(weaken4.Id, 1)
            }
        }));
    }

    [Test]
    public void DefeatedWeakenTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier");
        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(modifier.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([weaken.Id], [weaken.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldCapital capturedCapital = TestHelpers.SimpleCapital(
                new WorldFortificationId("capital"),
                player.Id,
                new WorldPosition(14, 6),
                UnitGrid<WorldUnit>.Empty) with
            {
                CapturedById = enemy.Id
            };

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with
        {
            MovementPoints = 6,
            Order = WorldStackOrder.Berserk.Instance
        };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 100);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(modifier)
            .WithDefinition(weaken)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCapital(capturedCapital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(far)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 500] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
    }

    [Test]
    public void RodPlanterTargetTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitDefinition targetLeaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("rodPlanter", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6) with
        {
            LeaderCategory = UnitLeaderCategory.Rod
        };
        UnitDefinition creature = TestHelpers.SimpleUnitDefinition("creature", maxHitpoints: 50, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Summon,
            Leadership = 1,
            MovementPoints = 20,
            Lifetime = 1
        };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier");
        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(modifier.Id));
        WorldSpellDefinition summon = Spell("summon", level: 2, new WorldSummonStackSpellEffect(creature.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([summon.Id, weaken.Id], [summon.Id, weaken.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), targetLeaderDefinition, hitpoints: 100);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(targetLeaderDefinition)
            .WithDefinition(creature)
            .WithDefinition(modifier)
            .WithDefinition(weaken)
            .WithDefinition(summon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(far)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 500] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
    }

    [Test]
    public void ThiefTargetTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitDefinition targetLeaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("thief", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6) with
        {
            LeaderCategory = UnitLeaderCategory.Thief
        };
        UnitDefinition creature = TestHelpers.SimpleUnitDefinition("creature", maxHitpoints: 50, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Summon,
            Leadership = 1,
            MovementPoints = 20,
            Lifetime = 1
        };
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier");
        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(modifier.Id));
        WorldSpellDefinition summon = Spell("summon", level: 2, new WorldSummonStackSpellEffect(creature.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([summon.Id, weaken.Id], [summon.Id, weaken.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), targetLeaderDefinition, hitpoints: 100);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(targetLeaderDefinition)
            .WithDefinition(creature)
            .WithDefinition(modifier)
            .WithDefinition(weaken)
            .WithDefinition(summon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(far)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 500] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
    }

    [Test]
    public void ResearchBoostTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);

        WorldSpellDefinition weaken = Spell("weaken", level: 1, new WorldWeakenSpellEffect(new UnitModifierDefinitionId("weakenModifier")));
        WorldSpellDefinition boost = Spell("boost", level: 1, new WorldBoostSpellEffect(new UnitModifierDefinitionId("boostModifier")));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([MageGuild().Id], [MageGuild().Id]),
            Spellbook = new WorldPlayerSpellbook([weaken.Id, boost.Id], [])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(5, player.Id))
            .WithDefinition(MageGuild())
            .WithDefinition(weaken)
            .WithDefinition(boost)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, weaken.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, boost.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P3 1000] Research boost"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(400, 0, 0, 0, 0, 0),
            Spellbook = player.Spellbook with { Acquired = [boost.Id] },
            TurnActions = new WorldPlayerTurnActions { SpellResearched = true }
        }));
    }

    [Test]
    public void CastBoostTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 16);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier");
        WorldSpellDefinition boost = Spell("boost", level: 1, new WorldBoostSpellEffect(modifier.Id));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(0, 100, 0, 0, 0, 0),
            Spellbook = new WorldPlayerSpellbook([boost.Id], [boost.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldStack attacker = UnitStack(new WorldUnitId("attackerLeader"), "Attacker", player.Id, new WorldPosition(2, 2), leader, hitpoints: 100) with { MovementPoints = 6 };
        WorldStack target = UnitStack(new WorldUnitId("targetLeader"), "Target", enemy.Id, new WorldPosition(6, 6), leader, hitpoints: 100);
        WorldStack far = UnitStack(new WorldUnitId("farLeader"), "Far", enemy.Id, new WorldPosition(15, 15), leader, hitpoints: 100);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(modifier)
            .WithDefinition(boost)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(attacker)
            .WithStack(far)
            .WithStack(target)
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P2 500] Cast boost -> (2, 2)",
            "[P2 500] Move Attacker -> (6, 6) (Attacker wins)"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(0, 50, 0, 0, 0, 0),
            Spellbook = player.Spellbook with
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(boost.Id, 1)
            },
            TurnActions = new WorldPlayerTurnActions
            {
                SpellCasts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty.Add(boost.Id, 1)
            }
        }));
    }

    [Test]
    public void ResearchMageKnownSpellLimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);

        WorldSpellDefinition known1 = Spell("known1", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known2 = Spell("known2", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known3 = Spell("known3", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known4 = Spell("known4", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known5 = Spell("known5", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known6 = Spell("known6", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known7 = Spell("known7", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known8 = Spell("known8", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known9 = Spell("known9", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known10 = Spell("known10", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known11 = Spell("known11", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known12 = Spell("known12", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([MageGuild().Id], [MageGuild().Id]),
            Spellbook = new WorldPlayerSpellbook([attack.Id], [known1.Id, known2.Id, known3.Id, known4.Id, known5.Id, known6.Id, known7.Id, known8.Id, known9.Id, known10.Id, known11.Id, known12.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(5, player.Id))
            .WithDefinition(MageGuild())
            .WithDefinition(known1)
            .WithDefinition(known2)
            .WithDefinition(known3)
            .WithDefinition(known4)
            .WithDefinition(known5)
            .WithDefinition(known6)
            .WithDefinition(known7)
            .WithDefinition(known8)
            .WithDefinition(known9)
            .WithDefinition(known10)
            .WithDefinition(known11)
            .WithDefinition(known12)
            .WithDefinition(attack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Mage))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, attack.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo([
            "[P3 1000] Research attack"
        ]));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player with
        {
            Resources = new WorldResourceSet(450, 0, 0, 0, 0, 0),
            Spellbook = player.Spellbook with { Acquired = [known1.Id, known2.Id, known3.Id, known4.Id, known5.Id, known6.Id, known7.Id, known8.Id, known9.Id, known10.Id, known11.Id, known12.Id, attack.Id] },
            TurnActions = new WorldPlayerTurnActions { SpellResearched = true }
        }));
    }

    [Test]
    public void ResearchKnownSpellLimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);

        WorldSpellDefinition known1 = Spell("known1", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known2 = Spell("known2", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known3 = Spell("known3", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known4 = Spell("known4", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known5 = Spell("known5", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known6 = Spell("known6", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known7 = Spell("known7", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known8 = Spell("known8", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known9 = Spell("known9", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known10 = Spell("known10", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known11 = Spell("known11", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition known12 = Spell("known12", level: 1, new WorldHealSpellEffect(50));
        WorldSpellDefinition attack = Spell("attack", level: 1, new WorldAttackSpellEffect(UnitAttackSource.Fire, 40));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([MageGuild().Id], [MageGuild().Id]),
            Spellbook = new WorldPlayerSpellbook([attack.Id], [known1.Id, known2.Id, known3.Id, known4.Id, known5.Id, known6.Id, known7.Id, known8.Id, known9.Id, known10.Id, known11.Id, known12.Id])
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        (GameSession session, IEngineContext engine) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(5, player.Id))
            .WithDefinition(MageGuild())
            .WithDefinition(known1)
            .WithDefinition(known2)
            .WithDefinition(known3)
            .WithDefinition(known4)
            .WithDefinition(known5)
            .WithDefinition(known6)
            .WithDefinition(known7)
            .WithDefinition(known8)
            .WithDefinition(known9)
            .WithDefinition(known10)
            .WithDefinition(known11)
            .WithDefinition(known12)
            .WithDefinition(attack)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithResearchableSpell(new WorldSpellResearchCost(WorldRace.Undead, attack.Id, new WorldResourceSet(100, 0, 0, 0, 0, 0)))
            .BuildSession();

        TestWorldAiRunner runner = new(session, engine);

        IReadOnlyList<TestWorldAiRunner.Trace> report = runner.PlayTurn();

        Assert.That(TestWorldAiTraceFormatter.Format(report), Is.EqualTo(Array.Empty<string>()));
        Assert.That(session.World.State.Players[player.Id], Is.EqualTo(player));
    }
}
