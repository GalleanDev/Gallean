using System.IO.Compression;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Entities.Tests;

public sealed class ModLoaderTests
{
    [Test]
    public void LoadModIdsEmptyTest()
    {
        IReadOnlyList<Db.ModId> modIds = ModLoader.LoadModIds(GameDataCommon.Path, modArchivePaths: []);

        Assert.That(modIds, Is.Empty);
    }

    [Test]
    public void LoadModIdsSimpleTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.CreateDirectory("Data/Mods/renegades/Campaign");
        sb.CreateDirectory("Data/Mods/alliance/Globals");
        sb.WriteTextFile("Data/Campaign/CCamp.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Data/Mods/renegades/Campaign/CCamp.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Data/Mods/alliance/Globals/GSubRace.json", """{"formatVersion":1,"rows":[]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        IReadOnlyList<Db.ModId> modIds = ModLoader.LoadModIds(sb.GetPath("Data.galleandata"), modArchivePaths: []);

        Assert.That(modIds, Is.EqualTo([new Db.ModId("alliance"), new Db.ModId("renegades")]));
    }

    [Test]
    public void LoadModIdsInvalidIdTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Mods/Renegades");
        sb.WriteTextFile("Data/Mods/Renegades/CCamp.json", """{"formatVersion":1,"rows":[]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        InvalidDataException ex = Assert.NotNull(Assert.Throws<InvalidDataException>(() => ModLoader.LoadModIds(sb.GetPath("Data.galleandata"), modArchivePaths: [])));

        Assert.That(ex.Message, Is.EqualTo("The mod id 'Renegades' is not valid."));
    }

    [Test]
    public void LoadManifestTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Mods/renegades");
        sb.WriteTextFile("Data/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.2","Author":"Ethan Petty","Languages":["en","pl"],"Description":{"en":"A new saga.","pl":"Nowa saga."}}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Db.ModManifest manifest = ModLoader.LoadManifest(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"));

        Assert.That(manifest, Is.EqualTo(new Db.ModManifest("Renegades", "1.2", ["en", "pl"], "Ethan Petty", new Dictionary<string, string> { ["en"] = "A new saga.", ["pl"] = "Nowa saga." })).UsingPropertiesComparer());
    }

    [Test]
    public void LoadManifestMissingTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Mods/renegades");
        sb.WriteTextFile("Data/Mods/renegades/Globals.json", "{}");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        InvalidDataException ex = Assert.NotNull(Assert.Throws<InvalidDataException>(() => ModLoader.LoadManifest(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"))));

        Assert.That(ex.Message, Is.EqualTo("The mod 'renegades' has no Mod.json."));
    }

    [Test]
    public void ModFilesTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Mods/alliance");
        sb.CreateDirectory("Data/Mods/renegades");
        sb.CreateDirectory("Clans/Mods/clans");
        sb.CreateDirectory("Renegades/Mods/renegades");
        sb.WriteTextFile("Data/Mods/alliance/Mod.json", """{"Name":"Alliance","Version":"0.9","Languages":["en","pl"]}""");
        sb.WriteTextFile("Data/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.1","Languages":["pl"]}""");
        sb.WriteTextFile("Clans/Mods/clans/Mod.json", """{"Name":"Clans","Version":"2.0","Languages":["en"]}""");
        sb.WriteTextFile("Renegades/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.2","Languages":["pl"]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Clans"), sb.GetPath("Clans.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Renegades"), sb.GetPath("Renegades.galleandata"));

        IReadOnlyList<Db.ModId> modIds = ModLoader.LoadModIds(sb.GetPath("Data.galleandata"), [sb.GetPath("Clans.galleandata"), sb.GetPath("Renegades.galleandata")]);
        Db.ModManifest manifest = ModLoader.LoadManifest(sb.GetPath("Data.galleandata"), [sb.GetPath("Clans.galleandata"), sb.GetPath("Renegades.galleandata")], new Db.ModId("renegades"));

        Assert.That(modIds, Is.EqualTo([new Db.ModId("alliance"), new Db.ModId("clans"), new Db.ModId("renegades")]));
        Assert.That(manifest, Is.EqualTo(new Db.ModManifest("Renegades", "1.2", ["pl"])).UsingPropertiesComparer());
    }
}
