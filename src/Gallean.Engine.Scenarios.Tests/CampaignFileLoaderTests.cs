namespace Gallean.Engine.Scenarios.Tests;

public sealed class CampaignFileLoaderTests
{
    private static byte[] BuildCampaign()
    {
        return TestCampaignArchiveBuilder.Build("The Greywater Chronicle", "Gallean Contributors", new Db.Id("G000RR0003"), [
            ("CROSSING.SG", TestScenarios.GreywaterCrossingPath),
            ("SIEGE.SG", TestScenarios.GreywaterSiegePath)
        ]);
    }

    [Test]
    public void LoadHeaderTest()
    {
        using MemoryStream stream = new(BuildCampaign());

        CampaignFile campaign = CampaignFileLoader.Load(stream, TestScenarios.Encoding);

        Assert.That(campaign.Header, Is.EqualTo(new CampaignFileHeader(
            "The Greywater Chronicle",
            "Gallean Contributors",
            new Db.Id("G000RR0003"),
            false)));
    }

    [Test]
    public void LoadSavedGameTest()
    {
        byte[] data = TestCampaignArchiveBuilder.BuildArchive([
            ("HEADER.CPN", TestCampaignArchiveBuilder.BuildHeader(
                "The Greywater Chronicle",
                "Gallean Contributors",
                new Db.Id("G000RR0003"),
                hasSavedGame: true)),
            ("ORDER.CPN", TestCampaignArchiveBuilder.BuildOrder([]))
        ]);

        using MemoryStream stream = new(data);

        CampaignFile campaign = CampaignFileLoader.Load(stream, TestScenarios.Encoding);

        Assert.That(campaign.Header, Is.EqualTo(new CampaignFileHeader(
            "The Greywater Chronicle",
            "Gallean Contributors",
            new Db.Id("G000RR0003"),
            true)));
    }

    [Test]
    public void LoadScenarioOrderTest()
    {
        using MemoryStream stream = new(BuildCampaign());

        CampaignFile campaign = CampaignFileLoader.Load(stream, TestScenarios.Encoding);

        Assert.That(campaign.Scenarios.Select(scenario => scenario.FileName), Is.EqualTo([
            "CROSSING.SG",
            "SIEGE.SG"
        ]));
    }

    [Test]
    public void LoadScenariosTest()
    {
        using MemoryStream stream = new(BuildCampaign());

        CampaignFile campaign = CampaignFileLoader.Load(stream, TestScenarios.Encoding);

        Assert.That(campaign.Scenarios.Select(scenario => scenario.Scenario.ScenarioId), Is.EqualTo([
            new Db.ScenarioId("S417SC0000"),
            new Db.ScenarioId("S418SC0000")
        ]));
    }

    [Test]
    public void LoadUnorderedScenarioTest()
    {
        byte[] data = TestCampaignArchiveBuilder.BuildArchive([
            ("HEADER.CPN", TestCampaignArchiveBuilder.BuildHeader(
                "The Greywater Chronicle",
                "Gallean Contributors",
                new Db.Id("G000RR0003"),
                hasSavedGame: false)),
            ("ORDER.CPN", TestCampaignArchiveBuilder.BuildOrder([])),
            ("CROSSING.SG", File.ReadAllBytes(TestScenarios.GreywaterCrossingPath))
        ]);

        using MemoryStream stream = new(data);

        CampaignFile campaign = CampaignFileLoader.Load(stream, TestScenarios.Encoding);

        Assert.That(campaign.Scenarios, Is.Empty);
    }

    [Test]
    public void LoadMissingOrderedScenarioTest()
    {
        byte[] data = TestCampaignArchiveBuilder.BuildArchive([
            ("HEADER.CPN", TestCampaignArchiveBuilder.BuildHeader(
                "The Greywater Chronicle",
                "Gallean Contributors",
                new Db.Id("G000RR0003"),
                hasSavedGame: false)),
            ("ORDER.CPN", TestCampaignArchiveBuilder.BuildOrder(["MISSING.SG"]))
        ]);

        using MemoryStream stream = new(data);

        Assert.That(
            () => CampaignFileLoader.Load(stream, TestScenarios.Encoding),
            Throws.TypeOf<InvalidDataException>());
    }

    [Test]
    public void DetectEncodingTest()
    {
        byte[] data = TestCampaignArchiveBuilder.Build("\u00d5\u00f0\u00ee\u00ed\u00e8\u00ea\u00e8", "Gallean Contributors", new Db.Id("G000RR0003"), [
            ("CROSSING.SG", TestScenarios.GreywaterCrossingPath)
        ]);

        using MemoryStream stream = new(data);

        ScenarioTextEncoding encoding = CampaignFileLoader.DetectEncoding(stream);
        CampaignFileContent content = CampaignFileLoader.Read(stream, encoding);

        Assert.That(content.Header, Is.EqualTo(new CampaignFileHeader(
            "Хроники",
            "Gallean Contributors",
            new Db.Id("G000RR0003"),
            false)));
    }

    [Test]
    public void DetectEncodingScenarioOrderCaseTest()
    {
        byte[] data = TestCampaignArchiveBuilder.BuildArchive([
            ("HEADER.CPN", TestCampaignArchiveBuilder.BuildHeader(
                "\u00d5\u00f0\u00ee\u00ed\u00e8\u00ea\u00e8",
                "Gallean Contributors",
                new Db.Id("G000RR0003"),
                hasSavedGame: false)),
            ("ORDER.CPN", TestCampaignArchiveBuilder.BuildOrder(["\u00f7\u00e0\u00f9\u00e0.sg", "\u00e7\u00e0\u00f0\u00ff.sg"])),
            ("\u00c7\u00c0\u00d0\u00df.SG", File.ReadAllBytes(TestScenarios.GreywaterSiegePath)),
            ("\u00d7\u00c0\u00d9\u00c0.SG", File.ReadAllBytes(TestScenarios.GreywaterCrossingPath))
        ]);

        using MemoryStream stream = new(data);

        ScenarioTextEncoding encoding = CampaignFileLoader.DetectEncoding(stream);
        CampaignFile campaign = CampaignFileLoader.Load(stream, encoding);

        Assert.That(campaign.Scenarios.Select(scenario => scenario.FileName), Is.EqualTo([
            "ЧАЩА.SG",
            "ЗАРЯ.SG"
        ]));
    }

    [Test]
    public void LoadShortHeaderTest()
    {
        byte[] data = TestCampaignArchiveBuilder.BuildArchive([
            ("HEADER.CPN", new byte[64]),
            ("ORDER.CPN", TestCampaignArchiveBuilder.BuildOrder([]))
        ]);

        using MemoryStream stream = new(data);

        Assert.That(
            () => CampaignFileLoader.Load(stream, TestScenarios.Encoding),
            Throws.TypeOf<InvalidDataException>());
    }

    [Test]
    public void LoadUnknownArchiveTest()
    {
        using MemoryStream stream = new(new byte[64]);

        Assert.That(
            () => CampaignFileLoader.Load(stream, TestScenarios.Encoding),
            Throws.TypeOf<InvalidDataException>());
    }
}
