using System.IO.Compression;
using System.Text.Json;
using Gallean.Tests.Common;

namespace Gallean.Entities.Tests;

public sealed class DbFileReaderTests
{
    [Test]
    public void UnsupportedFormatVersionTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.WriteTextFile("Data/Campaign/CCamp.json", """{"formatVersion":0,"rows":[]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Assert.That(
            () => CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata")),
            Throws.TypeOf<InvalidDataException>()
                .With.Message.EqualTo("The data file has unsupported format version '0'."));
    }

    [Test]
    public void InvalidTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.WriteTextFile("Data/Campaign/CCamp.json", "[]");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Assert.That(
            () => CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata")),
            Throws.TypeOf<JsonException>()
                .With.Message.EqualTo("The data file is invalid."));
    }

    [Test]
    public void NoFormatVersionTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.WriteTextFile("Data/Campaign/CCamp.json", """{"rows":[]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Assert.That(
            () => CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata")),
            Throws.TypeOf<JsonException>()
                .With.Message.EqualTo("The data file does not specify a format version."));
    }

    [Test]
    public void InvalidFormatVersionTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.WriteTextFile("Data/Campaign/CCamp.json", """{"formatVersion":"1","rows":[]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Assert.That(
            () => CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata")),
            Throws.TypeOf<JsonException>()
                .With.Message.EqualTo("The data file has an invalid format version."));
    }

    [Test]
    public void NoDataTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.WriteTextFile("Data/Campaign/CCamp.json", """{"formatVersion":1}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        Assert.That(
            () => CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata")),
            Throws.TypeOf<JsonException>()
                .With.Message.EqualTo("The data file has no data."));
    }

    [Test]
    public void NoFileTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Campaign");
        sb.WriteTextFile("Data/Campaign/CScen.json", """{"formatVersion":1,"rows":[]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        string path = Path.Combine(sb.GetPath("Data.galleandata"), "Campaign", "CCamp.json");

        Assert.That(
            () => CampaignDatabaseLoader.Load(sb.GetPath("Data.galleandata")),
            Throws.TypeOf<FileNotFoundException>()
                .With.Message.EqualTo($"The data file '{path}' was not found."));
    }
}
