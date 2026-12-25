using System.IO.Compression;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Entities.Tests;

public sealed class GlobalsLoaderTests
{
    [Test]
    public void EmptyTest()
    {
        Db.Globals globals = GlobalsLoader.Load(GameDataCommon.Path, modArchivePaths: [], modId: null);

        Assert.That(globals, Is.EqualTo(new Db.Globals()));
    }

    [Test]
    public void ModTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Mods/renegades");
        sb.WriteTextFile("Data/Mods/renegades/Globals.json", """{"MaxArmor":95,"MaxLeaderAbilities":20}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Db.Globals globals = GlobalsLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(globals, Is.EqualTo(new Db.Globals(MaxArmor: 95, MaxLeaderAbilities: 20)));
    }

    [Test]
    public void MarketExchangeRatesTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Mods/renegades");
        sb.WriteTextFile(
            "Data/Mods/renegades/Globals.json",
            """
            {
              "MarketExchangeRates": [
                { "PlayerResource": "Gold", "PlayerAmount": 75, "MarketResource": "Yellow", "MarketAmount": 25 },
                { "PlayerResource": "White", "PlayerAmount": 25, "MarketResource": "Gold", "MarketAmount": 30 }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Db.Globals globals = GlobalsLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(Assert.NotNull(globals.MarketExchangeRates), Is.EqualTo([
            new Db.GlobalsResourceExchangeRate(Db.ResourceType.Gold, 75, Db.ResourceType.Yellow, 25),
            new Db.GlobalsResourceExchangeRate(Db.ResourceType.White, 25, Db.ResourceType.Gold, 30)
        ]));
    }

    [Test]
    public void LeaderUpgradeLimitTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Mods/renegades");
        sb.WriteTextFile("Data/Mods/renegades/Globals.json", """
            {
              "LeaderUpgradeLimit": {
                "Modifiers": ["g200um0001", "g200um0004"],
                "MinLevels": [1, 20]
              }
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Db.Globals globals = GlobalsLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Db.GlobalsLeaderUpgradeLimit leaderUpgradeLimit = Assert.NotNull(globals.LeaderUpgradeLimit);

        Assert.That(leaderUpgradeLimit.Modifiers, Is.EqualTo([new Db.Id("g200um0001"), new Db.Id("g200um0004")]));
        Assert.That(leaderUpgradeLimit.MinLevels, Is.EqualTo([1, 20]));
    }

    [Test]
    public void ModFileTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Renegades/Mods/renegades");
        sb.WriteTextFile("Renegades/Mods/renegades/Globals.json", """{"MaxArmor":95,"MaxLeaderAbilities":20}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Renegades"), sb.GetPath("Renegades.galleandata"));

        Db.Globals globals = GlobalsLoader.Load(GameDataCommon.Path, [sb.GetPath("Renegades.galleandata")], new Db.ModId("renegades"));

        Assert.That(globals, Is.EqualTo(new Db.Globals(MaxArmor: 95, MaxLeaderAbilities: 20)));
    }
}
