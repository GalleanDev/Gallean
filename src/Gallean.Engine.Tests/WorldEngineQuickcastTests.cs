using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineQuickcastTests
{
    private static WorldSpellDefinition Spell(WorldSpellDefinitionId id, int level)
    {
        return TestHelpers.SimpleSpellDefinition(id, new WorldRestoreMovementSpellEffect(10)) with
        {
            Race = WorldRace.Undead,
            Level = level
        };
    }

    [Test]
    public void PinTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");
        WorldSpellDefinitionId restoreId = new("restore");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(Spell(hasteId, level: 1))
            .WithDefinition(Spell(plagueId, level: 1))
            .WithDefinition(Spell(restoreId, level: 1))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommand(
            new WorldPinQuickcastSpellCommand(player.Id, 2, hasteId),
            [
                new WorldQuickcastSpellPinnedEvent(player.Id, 2, hasteId)
            ]);

        engine.CheckCommand(
            new WorldPinQuickcastSpellCommand(player.Id, 0, plagueId),
            [
                new WorldQuickcastSpellPinnedEvent(player.Id, 0, plagueId)
            ]);

        engine.CheckCommand(
            new WorldPinQuickcastSpellCommand(player.Id, 2, hasteId),
            [
                new WorldQuickcastSpellPinnedEvent(player.Id, 2, hasteId)
            ]);

        Assert.That(engine.State.Players[player.Id].Spellbook, Is.EqualTo(new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
        {
            QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                .Add(0, plagueId)
                .Add(2, hasteId)
        }));
    }

    [Test]
    public void ReplaceTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");
        WorldSpellDefinitionId restoreId = new("restore");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
            {
                QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                    .Add(0, plagueId)
                    .Add(2, hasteId)
            }
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(Spell(hasteId, level: 1))
            .WithDefinition(Spell(plagueId, level: 1))
            .WithDefinition(Spell(restoreId, level: 1))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommand(
            new WorldPinQuickcastSpellCommand(player.Id, 0, restoreId),
            [
                new WorldQuickcastSpellPinnedEvent(player.Id, 0, restoreId)
            ]);

        Assert.That(engine.State.Players[player.Id].Spellbook, Is.EqualTo(new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
        {
            QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                .Add(0, restoreId)
                .Add(2, hasteId)
        }));
    }

    [Test]
    public void MoveTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");
        WorldSpellDefinitionId restoreId = new("restore");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
            {
                QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                    .Add(0, plagueId)
                    .Add(2, hasteId)
            }
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(Spell(hasteId, level: 1))
            .WithDefinition(Spell(plagueId, level: 1))
            .WithDefinition(Spell(restoreId, level: 1))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommand(
            new WorldPinQuickcastSpellCommand(player.Id, 4, hasteId),
            [
                new WorldQuickcastSpellPinnedEvent(player.Id, 4, hasteId)
            ]);

        Assert.That(engine.State.Players[player.Id].Spellbook, Is.EqualTo(new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
        {
            QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                .Add(0, plagueId)
                .Add(4, hasteId)
        }));
    }

    [Test]
    public void SwapTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");
        WorldSpellDefinitionId restoreId = new("restore");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
            {
                QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                    .Add(0, plagueId)
                    .Add(2, hasteId)
            }
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(Spell(hasteId, level: 1))
            .WithDefinition(Spell(plagueId, level: 1))
            .WithDefinition(Spell(restoreId, level: 1))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommand(
            new WorldPinQuickcastSpellCommand(player.Id, 0, hasteId),
            [
                new WorldQuickcastSpellPinnedEvent(player.Id, 0, hasteId)
            ]);

        Assert.That(engine.State.Players[player.Id].Spellbook, Is.EqualTo(new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
        {
            QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                .Add(0, hasteId)
                .Add(2, plagueId)
        }));
    }

    [Test]
    public void UnpinTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");
        WorldSpellDefinitionId restoreId = new("restore");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
            {
                QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                    .Add(0, plagueId)
                    .Add(2, hasteId)
            }
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(Spell(hasteId, level: 1))
            .WithDefinition(Spell(plagueId, level: 1))
            .WithDefinition(Spell(restoreId, level: 1))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommand(
            new WorldUnpinQuickcastSpellCommand(player.Id, plagueId),
            [
                new WorldQuickcastSpellUnpinnedEvent(player.Id, plagueId)
            ]);

        Assert.That(engine.State.Players[player.Id].Spellbook, Is.EqualTo(new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId])
        {
            QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                .Add(2, hasteId)
        }));

        engine.CheckCommandError(new WorldUnpinQuickcastSpellCommand(player.Id, plagueId), WorldCommandError.QuickcastSpellNotPinned);
    }

    [Test]
    public void InvalidTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");
        WorldSpellDefinitionId restoreId = new("restore");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([plagueId], [hasteId, restoreId])
        };

        WorldPlayer other = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(Spell(hasteId, level: 1))
            .WithDefinition(Spell(plagueId, level: 1))
            .WithDefinition(Spell(restoreId, level: 1))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(other.LordId, other.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithPlayer(other)
            .Build();

        engine.CheckCommandError(new WorldPinQuickcastSpellCommand(player.Id, -1, hasteId), WorldCommandError.QuickcastSlotInvalid);
        engine.CheckCommandError(new WorldPinQuickcastSpellCommand(player.Id, 5, hasteId), WorldCommandError.QuickcastSlotInvalid);
        engine.CheckCommandError(new WorldPinQuickcastSpellCommand(player.Id, 0, plagueId), WorldCommandError.SpellNotKnown);
        engine.CheckCommandError(new WorldPinQuickcastSpellCommand(other.Id, 0, hasteId), WorldCommandError.NotPlayerTurn);
        engine.CheckCommandError(new WorldUnpinQuickcastSpellCommand(other.Id, hasteId), WorldCommandError.NotPlayerTurn);
    }

    [Test]
    public void InfoTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");
        WorldSpellDefinitionId restoreId = new("restore");
        WorldSpellDefinitionId stormId = new("storm");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(Gold: 0, DeathMana: 20, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
            Spellbook = new WorldPlayerSpellbook([], [hasteId, plagueId, restoreId, stormId])
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty
                    .Add(stormId, 3),
                QuickcastPins = ImmutableSortedDictionary<int, WorldSpellDefinitionId>.Empty
                    .Add(0, restoreId)
                    .Add(3, hasteId)
            }
        };

        WorldPlayer other = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [hasteId])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(Spell(hasteId, level: 1))
            .WithDefinition(Spell(plagueId, level: 1) with { CastingCost = new WorldResourceSet(Gold: 0, DeathMana: 50, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0) })
            .WithDefinition(Spell(restoreId, level: 1))
            .WithDefinition(Spell(stormId, level: 2) with { CastingCost = new WorldResourceSet(Gold: 0, DeathMana: 10, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0) })
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(other.LordId, other.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithPlayer(other)
            .Build();

        WorldGetQuickcastInfoCommand.Result result = engine.CheckCommand(new WorldGetQuickcastInfoCommand(player.Id), []);

        Assert.That(result, Is.EqualTo(new WorldGetQuickcastInfoCommand.Result(
        [
            new WorldGetQuickcastInfoCommand.Spell(restoreId, WorldResourceSet.Empty, Error: null, IsPinned: true),
            new WorldGetQuickcastInfoCommand.Spell(stormId, new WorldResourceSet(Gold: 0, DeathMana: 10, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0), Error: null, IsPinned: false),
            new WorldGetQuickcastInfoCommand.Spell(plagueId, new WorldResourceSet(Gold: 0, DeathMana: 50, RuneMana: 0, LifeMana: 0, InfernalMana: 0, GroveMana: 0), WorldCommandError.InsufficientResources, IsPinned: false),
            new WorldGetQuickcastInfoCommand.Spell(hasteId, WorldResourceSet.Empty, Error: null, IsPinned: true),
            null
        ])));

        WorldGetQuickcastInfoCommand.Result waiting = engine.CheckCommand(new WorldGetQuickcastInfoCommand(other.Id), []);

        Assert.That(waiting, Is.EqualTo(new WorldGetQuickcastInfoCommand.Result(
        [
            new WorldGetQuickcastInfoCommand.Spell(hasteId, WorldResourceSet.Empty, WorldCommandError.NotPlayerTurn, IsPinned: false),
            null,
            null,
            null,
            null
        ])));
    }
}
