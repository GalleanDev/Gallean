using Gallean.Engine.Contracts;
using Gallean.Entities;
using Gallean.Entities.GameData;

namespace GameContent.Tests;

public sealed class GameDatabaseTests
{
    [Test]
    public void BriefingVideosTest()
    {
        GameDatabase database = new(
            GlobalDatabaseLoader.Load(RiseOfTheElves.GlobalDatabasePath),
            CampaignDatabaseLoader.Load(RiseOfTheElves.CampaignDatabasePath));

        Assert.That(database.BriefingVideos[new ScenarioId("S100SC0000")], Is.EqualTo("BRIEFL01"));
        Assert.That(database.BriefingVideos[new ScenarioId("S107SC0000")], Is.EqualTo("BRIEFH01"));
        Assert.That(database.BriefingVideos[new ScenarioId("S126SC0000")], Is.EqualTo("BRIEF2L"));
        Assert.That(database.BriefingVideos[new ScenarioId("S135SC0000")], Is.EqualTo("BRIEF3EL"));
        Assert.That(database.BriefingVideos[new ScenarioId("S200SC0000")], Is.EqualTo("DEFAULT"));
    }

    [Test]
    public void VictoryMusicTest()
    {
        GameDatabase database = new(
            GlobalDatabaseLoader.Load(RiseOfTheElves.GlobalDatabasePath),
            CampaignDatabaseLoader.Load(RiseOfTheElves.CampaignDatabasePath));

        Assert.That(database.VictoryMusic[new ScenarioId("S095SC0000")], Is.EqualTo("WINH03"));
        Assert.That(database.VictoryMusic[new ScenarioId("S141SC0000")], Is.EqualTo("WINFGEN"));
        Assert.That(database.VictoryMusic[new ScenarioId("S142SC0000")], Is.EqualTo("WINF08"));
        Assert.That(database.VictoryMusic[new ScenarioId("S200SC0000")], Is.EqualTo("GENBRIEF"));
    }

    [Test]
    public void VictoryVideosTest()
    {
        GameDatabase database = new(
            GlobalDatabaseLoader.Load(RiseOfTheElves.GlobalDatabasePath),
            CampaignDatabaseLoader.Load(RiseOfTheElves.CampaignDatabasePath));

        Assert.That(database.VictoryVideos[new ScenarioId("S099SC0000")], Is.EqualTo("DEFWIN"));
        Assert.That(database.VictoryVideos[new ScenarioId("S125SC0000")], Is.EqualTo("CMP2HU"));
        Assert.That(database.VictoryVideos[new ScenarioId("S141SC0000")], Is.EqualTo("ELFWIN"));
        Assert.That(database.VictoryVideos[new ScenarioId("S142SC0000")], Is.EqualTo("CMP3EL"));
    }

    [Test]
    public void ConclusionVideosTest()
    {
        GameDatabase database = new(
            GlobalDatabaseLoader.Load(RiseOfTheElves.GlobalDatabasePath),
            CampaignDatabaseLoader.Load(RiseOfTheElves.CampaignDatabasePath));

        Assert.That(database.ConclusionVideos, Is.EquivalentTo(new Dictionary<ScenarioId, string>
        {
            [new ScenarioId("S099SC0000")] = "ConcHu",
            [new ScenarioId("S122SC0000")] = "ConcDw",
            [new ScenarioId("S106SC0000")] = "ConcHe",
            [new ScenarioId("S115SC0000")] = "ConcUn",
            [new ScenarioId("S125SC0000")] = "ConcHu2",
            [new ScenarioId("S131SC0000")] = "ConcDw2",
            [new ScenarioId("S128SC0000")] = "ConcHe2",
            [new ScenarioId("S134SC0000")] = "ConcUn2",
            [new ScenarioId("S142SC0000")] = "ConcEl"
        }));
    }
}
