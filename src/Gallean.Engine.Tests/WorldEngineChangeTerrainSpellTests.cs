namespace Gallean.Engine.Tests;

public sealed class WorldEngineChangeTerrainSpellTests
{
    private static readonly WorldSpellDefinitionId ChangeTerrainSpellId = new("change-terrain");

    private static WorldSpellDefinition ChangeTerrainSpell(int? areaRadius, WorldChangeTerrainSpellEffect effect)
    {
        return TestHelpers.SimpleSpellDefinition(ChangeTerrainSpellId, effect) with
        {
            AreaRadius = areaRadius
        };
    }

    [Test]
    public void GrowsForestOverFootprintTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 3);

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: 1, new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Forest));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(ChangeTerrainSpellId, new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    ChangeTerrainSpellId,
                    new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldMapChangedEvent(
                    [
                        new WorldPosition(0, 0),
                        new WorldPosition(1, 0),
                        new WorldPosition(2, 0),
                        new WorldPosition(0, 1),
                        new WorldPosition(1, 1),
                        new WorldPosition(2, 1),
                        new WorldPosition(0, 2),
                        new WorldPosition(1, 2),
                        new WorldPosition(2, 2)
                    ],
                    Terrain: null,
                    WorldMapFeature.Forest)
            ]);

        Assert.That(TestHelpers.SerializeMap(engine.State.Map), Is.EqualTo([
            "+++..",
            "+++..",
            "+++.."
        ]));
    }

    [Test]
    public void CellVariantTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 2);

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: 0, new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Forest));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map with { Cells = map.Cells.SetItem(1, map.Cells[1] with { FeatureVariant = new WorldObjectVariant(7) }) })
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(ChangeTerrainSpellId, new WorldSpellTarget(new WorldPosition(1, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    ChangeTerrainSpellId,
                    new WorldSpellTarget(new WorldPosition(1, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldMapChangedEvent([new WorldPosition(1, 0)], Terrain: null, WorldMapFeature.Forest)
            ]);

        Assert.That(engine.State.Map, Is.EqualTo(map with
        {
            Cells = map.Cells.SetItem(1, new WorldMapCell(WorldMapTerrain.Neutral, WorldMapFeature.Forest, new WorldObjectVariant(7)))
        }));
    }

    [Test]
    public void WaterMountainsAndRoadsTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "~^=",
            "..+"
        ]);

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: 2, new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Forest));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(ChangeTerrainSpellId, new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    ChangeTerrainSpellId,
                    new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldMapChangedEvent(
                    [
                        new WorldPosition(0, 1),
                        new WorldPosition(1, 1)
                    ],
                    Terrain: null,
                    WorldMapFeature.Forest)
            ]);

        Assert.That(TestHelpers.SerializeMap(engine.State.Map), Is.EqualTo([
            "~^=",
            "+++"
        ]));
    }

    [Test]
    public void ResourceNodeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 3);

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: 2, new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Forest));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldResourceNode node = new(
            new WorldResourceNodeId("node"),
            new WorldPosition(1, 1),
            WorldResourceType.Gold,
            AiPriority: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithResourceNode(node)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(ChangeTerrainSpellId, new WorldSpellTarget(new WorldPosition(2, 1), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    ChangeTerrainSpellId,
                    new WorldSpellTarget(new WorldPosition(2, 1), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldMapChangedEvent(
                    [
                        new WorldPosition(3, 0),
                        new WorldPosition(4, 0),
                        new WorldPosition(3, 1),
                        new WorldPosition(4, 1),
                        new WorldPosition(3, 2),
                        new WorldPosition(4, 2)
                    ],
                    Terrain: null,
                    WorldMapFeature.Forest)
            ]);

        Assert.That(TestHelpers.SerializeMap(engine.State.Map), Is.EqualTo([
            "...++",
            "...++",
            "...++"
        ]));
    }

    [Test]
    public void RodTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: 1, new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Forest));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldRod rod = new(new WorldRodId("rod"), player.Id, new WorldPosition(1, 1));

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRod(rod)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(ChangeTerrainSpellId, new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    ChangeTerrainSpellId,
                    new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldMapChangedEvent(
                    [
                        new WorldPosition(0, 0),
                        new WorldPosition(1, 0),
                        new WorldPosition(2, 0),
                        new WorldPosition(0, 1),
                        new WorldPosition(2, 1),
                        new WorldPosition(0, 2),
                        new WorldPosition(1, 2),
                        new WorldPosition(2, 2)
                    ],
                    Terrain: null,
                    WorldMapFeature.Forest)
            ]);

        Assert.That(TestHelpers.SerializeMap(engine.State.Map), Is.EqualTo([
            "+++",
            "+.+",
            "+++"
        ]));
    }

    [Test]
    public void GlobalCastTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "..~",
            ".+."
        ]);

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: null, new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Forest));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        _ = engine.DispatchCommand(new WorldCastSpellCommand(ChangeTerrainSpellId, Target: null));

        Assert.That(TestHelpers.SerializeMap(engine.State.Map), Is.EqualTo([
            "++~",
            "+++"
        ]));
    }

    [Test]
    public void ClearsForestTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "++",
            "+."
        ]);

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: 1, new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.None));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        _ = engine.DispatchCommand(new WorldCastSpellCommand(ChangeTerrainSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)));

        Assert.That(TestHelpers.SerializeMap(engine.State.Map), Is.EqualTo([
            "..",
            ".."
        ]));
    }

    [Test]
    public void NothingToChangeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2, '+');

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: 1, new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Forest));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommandError(
            new WorldCastSpellCommand(ChangeTerrainSpellId, new WorldSpellTarget(new WorldPosition(0, 0), Radius: 0)),
            WorldCommandError.SpellTargetInvalid);
    }

    [Test]
    public void WaterTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "+.^",
            ".~="
        ]);

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: 1, new WorldChangeTerrainSpellEffect(WorldMapTerrain.Water, WorldMapFeature.None));

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(ChangeTerrainSpellId, new WorldSpellTarget(new WorldPosition(1, 0), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    ChangeTerrainSpellId,
                    new WorldSpellTarget(new WorldPosition(1, 0), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldMapChangedEvent(
                    [
                        new WorldPosition(0, 0),
                        new WorldPosition(1, 0),
                        new WorldPosition(0, 1)
                    ],
                    WorldMapTerrain.Water,
                    WorldMapFeature.None)
            ]);

        Assert.That(TestHelpers.SerializeMap(engine.State.Map), Is.EqualTo([
            "~~^",
            "~~="
        ]));
    }

    [Test]
    public void MountainTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldSpellDefinition spell = ChangeTerrainSpell(areaRadius: 1, new WorldChangeTerrainSpellEffect(Terrain: null, WorldMapFeature.Mountain));

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 40, damage: 50),
            movementPoints: 10, leadership: 6);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [ChangeTerrainSpellId])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder().Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader), GridPosition.FrontBottom, false).Build(),
            movementPoints: 10);

        WorldBag bag = new(
            Id: new WorldBagId("Bag"),
            Position: new WorldPosition(2, 2),
            Variant: new WorldObjectVariant(0),
            Inventory: new WorldInventory([]),
            AiPriority: 0);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithBag(bag)
            .Build();

        engine.CheckCommand(
            new WorldCastSpellCommand(ChangeTerrainSpellId, new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0)),
            [
                new WorldSpellCastEvent(
                    player.Id,
                    ChangeTerrainSpellId,
                    new WorldSpellTarget(new WorldPosition(1, 1), Radius: 0),
                    WorldResourceSet.Empty,
                    WorldSpellCastSource.Player),
                new WorldMapChangedEvent(
                    [
                        new WorldPosition(1, 0),
                        new WorldPosition(2, 0),
                        new WorldPosition(0, 1),
                        new WorldPosition(1, 1),
                        new WorldPosition(2, 1),
                        new WorldPosition(0, 2),
                        new WorldPosition(1, 2)
                    ],
                    Terrain: null,
                    WorldMapFeature.Mountain)
            ]);

        Assert.That(TestHelpers.SerializeMap(engine.State.Map), Is.EqualTo([
            ".^^",
            "^^^",
            "^^."
        ]));
    }
}
