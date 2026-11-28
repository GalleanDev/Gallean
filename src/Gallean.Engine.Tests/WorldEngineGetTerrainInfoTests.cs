namespace Gallean.Engine.Tests;

public sealed class WorldEngineGetTerrainInfoTests
{
    [Test]
    public void PlayableRacesTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "HHU.",
            "^~R."
        ]);
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer undead = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);
        WorldPlayer neutral = TestHelpers.SimplePlayer(new WorldPlayerId(3), WorldRace.Neutral, map);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(undead.LordId, undead.Race, LordCategory.Warrior))
            .WithPlayer(undead)
            .WithPlayer(neutral)
            .Build();

        WorldGetTerrainInfoCommand.Result result = engine.CheckCommand(new WorldGetTerrainInfoCommand(), []);

        Assert.That(result.Players, Is.EqualTo([
            new WorldGetTerrainInfoCommand.PlayerTerrain(human.Id, WorldRace.Human, 33),
            new WorldGetTerrainInfoCommand.PlayerTerrain(undead.Id, WorldRace.Undead, 16)
        ]));
    }
}
