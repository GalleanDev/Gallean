namespace Gallean.Engine.Tests;

public sealed class WorldEngineGetSpellInfoTests
{
    private static readonly WorldSpellDefinitionId FogSpellId = new("fog");

    [Test]
    public void AreaTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 5);
        WorldSpellDefinition spell = TestHelpers.SimpleSpellDefinition(FogSpellId, new WorldFogSpellEffect()) with
        {
            AreaRadius = 1
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        WorldGetSpellInfoCommand.Result result = engine.CheckCommand(new WorldGetSpellInfoCommand(FogSpellId, new WorldPosition(2, 3)), []);

        Assert.That(result.Area, Is.EqualTo([
            new WorldPosition(1, 2),
            new WorldPosition(2, 2),
            new WorldPosition(3, 2),
            new WorldPosition(1, 3),
            new WorldPosition(2, 3),
            new WorldPosition(3, 3),
            new WorldPosition(1, 4),
            new WorldPosition(2, 4),
            new WorldPosition(3, 4)
        ]));
    }

    [Test]
    public void MapEdgeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 5);
        WorldSpellDefinition spell = TestHelpers.SimpleSpellDefinition(FogSpellId, new WorldFogSpellEffect()) with
        {
            AreaRadius = 2
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        WorldGetSpellInfoCommand.Result result = engine.CheckCommand(new WorldGetSpellInfoCommand(FogSpellId, new WorldPosition(0, 1)), []);

        Assert.That(result.Area, Is.EqualTo([
            new WorldPosition(0, 0),
            new WorldPosition(1, 0),
            new WorldPosition(2, 0),
            new WorldPosition(0, 1),
            new WorldPosition(1, 1),
            new WorldPosition(2, 1),
            new WorldPosition(0, 2),
            new WorldPosition(1, 2),
            new WorldPosition(2, 2),
            new WorldPosition(0, 3),
            new WorldPosition(1, 3),
            new WorldPosition(2, 3)
        ]));
    }

    [Test]
    public void SingleTileTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);
        WorldSpellDefinition spell = TestHelpers.SimpleSpellDefinition(FogSpellId, new WorldFogSpellEffect()) with
        {
            AreaRadius = 0
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        WorldGetSpellInfoCommand.Result result = engine.CheckCommand(new WorldGetSpellInfoCommand(FogSpellId, new WorldPosition(1, 1)), []);

        Assert.That(result.Area, Is.EqualTo([new WorldPosition(1, 1)]));
    }

    [Test]
    public void GlobalSpellTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);
        WorldSpellDefinition spell = TestHelpers.SimpleSpellDefinition(FogSpellId, new WorldFogSpellEffect()) with
        {
            AreaRadius = null
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommandError(new WorldGetSpellInfoCommand(FogSpellId, new WorldPosition(1, 1)), WorldCommandError.SpellTargetInvalid);
    }

    [Test]
    public void FoggedTargetTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);
        WorldSpellDefinition spell = TestHelpers.SimpleSpellDefinition(FogSpellId, new WorldFogSpellEffect()) with
        {
            AreaRadius = 1
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar([
                "...",
                "..?",
                "..."
            ])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommandError(new WorldGetSpellInfoCommand(FogSpellId, new WorldPosition(2, 1)), WorldCommandError.SpellTargetInvalid);
    }

    [Test]
    public void OutsideMapTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);
        WorldSpellDefinition spell = TestHelpers.SimpleSpellDefinition(FogSpellId, new WorldFogSpellEffect()) with
        {
            AreaRadius = 1
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommandError(new WorldGetSpellInfoCommand(FogSpellId, new WorldPosition(3, 1)), WorldCommandError.SpellTargetInvalid);
    }
}
