using System.IO.Compression;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Entities.Tests;

public sealed class GlobalsLoaderTests
{
    [Test]
    public void EmptyTest()
    {
        Db.Globals globals = GlobalsLoader.Load(GameDataCommon.Path, modId: null);

        Assert.That(globals, Is.EqualTo(new Db.Globals()));
    }

    [Test]
    public void ModTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Mods/nevendaar");
        sb.WriteTextFile("Data/Mods/nevendaar/Globals.json", """{"MaxArmor":95,"MaxLeaderAbilities":20}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Db.Globals globals = GlobalsLoader.Load(sb.GetPath("Data.galleandata"), new Db.ModId("nevendaar"));

        Assert.That(globals, Is.EqualTo(new Db.Globals(MaxArmor: 95, MaxLeaderAbilities: 20)));
    }
}
