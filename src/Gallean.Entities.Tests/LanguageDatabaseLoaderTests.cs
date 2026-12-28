using System.IO.Compression;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Entities.Tests;

public sealed class LanguageDatabaseLoaderTests
{
    [Test]
    public void LoadTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Languages/ru/Globals");
        sb.CreateDirectory("Data/Languages/ru/Scens/S253SC0000");
        sb.WriteTextFile("Data/Languages/ru/Globals/Tglobal.json", "{\"formatVersion\": 1, \"rows\": [{\"TXT_ID\": \"x000tg0000\", \"TEXT\": \"Империя\", \"VERIFIED\": false, \"CONTEXT\": \"Race name\"}]}");
        sb.WriteTextFile("Data/Languages/ru/Globals/Tleader.json", "{\"formatVersion\": 1, \"rows\": [{\"RACE_ID\": \"g000rr0000\", \"SEX_M\": true, \"TEXT\": \"Конрад\", \"VERIFIED\": false, \"CONTEXT\": null}]}");
        sb.WriteTextFile("Data/Languages/ru/Scens/S253SC0000/Tscen.json", "{\"formatVersion\": 1, \"rows\": [{\"NO_SCEN\": \"S253SC0000\", \"ID_OBJECT\": \"S253FT0003\", \"ID_STRING\": \"NAME_TXT\", \"TEXT\": \"Неферис\", \"SEQ_NUM\": 0}]}");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        LanguageDatabase index = LanguageDatabaseLoader.LoadIndex(sb.GetPath("Data.galleandata"), modArchivePaths: [], modId: null, "ru");
        LanguageDatabase tutorial = LanguageDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], modId: null, scenarioModId: null, "ru", new Db.ScenarioId("S253SC0000"));
        LanguageDatabase other = LanguageDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], modId: null, scenarioModId: null, "ru", new Db.ScenarioId("S095SC0000"));

        Assert.That(index.TextGlobals, Is.EqualTo([new Db.TextGlobal(new Db.Id("x000tg0000"), "Империя", false, "Race name")]));
        Assert.That(index.TextLeaders, Is.EqualTo([new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)]));
        Assert.That(index.ScenarioInfos, Is.Empty);
        Assert.That(index.TextScenarios, Is.Empty);
        Assert.That(tutorial.TextGlobals, Is.EqualTo([new Db.TextGlobal(new Db.Id("x000tg0000"), "Империя", false, "Race name")]));
        Assert.That(tutorial.TextLeaders, Is.EqualTo([new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)]));
        Assert.That(tutorial.ScenarioInfos, Is.Empty);
        Assert.That(tutorial.TextScenarios, Is.EqualTo([new Db.TextScenario("S253SC0000", new Db.Id("S253FT0003"), "NAME_TXT", "Неферис", 0)]));
        Assert.That(other.TextGlobals, Is.EqualTo([new Db.TextGlobal(new Db.Id("x000tg0000"), "Империя", false, "Race name")]));
        Assert.That(other.TextLeaders, Is.EqualTo([new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)]));
        Assert.That(other.ScenarioInfos, Is.Empty);
        Assert.That(other.TextScenarios, Is.Empty);
    }

    [Test]
    public void LoadTextLeadersTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Languages/pl/Globals");
        sb.CreateDirectory("Data/Languages/ru/Globals");
        sb.WriteTextFile("Data/Languages/pl/Globals/Tleader.json", "{\"formatVersion\": 1, \"rows\": [{\"RACE_ID\": \"g000rr0000\", \"SEX_M\": true, \"TEXT\": \"Konrad\", \"VERIFIED\": false, \"CONTEXT\": null}]}");
        sb.WriteTextFile("Data/Languages/ru/Globals/Tleader.json", "{\"formatVersion\": 1, \"rows\": [{\"RACE_ID\": \"g000rr0000\", \"SEX_M\": true, \"TEXT\": \"Конрад\", \"VERIFIED\": false, \"CONTEXT\": null}]}");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        IReadOnlyList<IReadOnlyList<Db.TextLeader>> actual = LanguageDatabaseLoader.LoadTextLeaders(sb.GetPath("Data.galleandata"), modArchivePaths: [], modId: null, ["ru", "de", "pl"]);

        Assert.That(actual, Is.EqualTo<IReadOnlyList<IReadOnlyList<Db.TextLeader>>>([
            [new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)],
            [],
            [new Db.TextLeader(new Db.Id("g000rr0000"), true, "Konrad", false, null)]
        ]));
    }

    [TestCase("cs", 2292, 251, 70)]
    [TestCase("de", 2292, 251, 63)]
    [TestCase("es", 2292, 251, 58)]
    [TestCase("fr", 2292, 251, 51)]
    [TestCase("it", 2292, 251, 58)]
    [TestCase("pl", 2292, 251, 86)]
    [TestCase("ru", 2293, 251, 111)]
    public void LanguagesTest(string code, int textGlobals, int textLeaders, int scenarioInfos)
    {
        GlobalDatabaseIndex globalDb = GlobalDatabaseLoader.LoadIndex(GameDataCommon.Path);
        ScenarioDatabaseIndex scenarioDb = ScenarioDatabaseLoader.LoadIndex(GameDataCommon.Path);
        HashSet<string> globalTextIds = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> scenarioInfoIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (Db.Id id in globalDb.TextGlobals.Keys)
        {
            globalTextIds.Add(id.Value);
        }

        foreach (Db.ScenarioInfo info in scenarioDb.ScenarioInfos)
        {
            scenarioInfoIds.Add(info.InfoId.Value);
        }

        LanguageDatabase db = LanguageDatabaseLoader.LoadIndex(GameDataCommon.Path, modArchivePaths: [], modId: null, code);

        foreach (Db.TextGlobal text in db.TextGlobals)
        {
            Assert.That(globalTextIds, Does.Contain(text.TextId.Value));
        }

        foreach (Db.ScenarioInfo info in db.ScenarioInfos)
        {
            Assert.That(scenarioInfoIds, Does.Contain(info.InfoId.Value));
        }

        Assert.That(db.TextGlobals.Count, Is.EqualTo(textGlobals));
        Assert.That(db.TextLeaders.Count, Is.EqualTo(textLeaders));
        Assert.That(db.ScenarioInfos.Count, Is.EqualTo(scenarioInfos));
    }


    [Test]
    public void ModTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Globals");
        sb.CreateDirectory("Data/Scens/S253SC0000");
        sb.CreateDirectory("Data/Scens/S095SC0000");
        sb.CreateDirectory("Data/Languages/ru/Globals");
        sb.CreateDirectory("Data/Languages/ru/Scens/S253SC0000");
        sb.CreateDirectory("Data/Languages/ru/Scens/S095SC0000");
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.CreateDirectory("Data/Mods/renegades/Scens/S253SC0000");
        sb.CreateDirectory("Data/Mods/renegades/Languages/ru/Globals");
        sb.CreateDirectory("Data/Mods/renegades/Languages/ru/Scens/S253SC0000");
        sb.CreateDirectory("Data/Mods/renegades/Languages/ru/Scens/S095SC0000");
        sb.WriteTextFile("Data/Globals/Tglobal.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Data/Globals/Tleader.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Data/Scens/S253SC0000/SVars.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Data/Scens/S095SC0000/SVars.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Data/Languages/ru/Globals/Tglobal.json", "{\"formatVersion\": 1, \"rows\": [{\"TXT_ID\": \"x000tg0000\", \"TEXT\": \"Империя\", \"VERIFIED\": false, \"CONTEXT\": \"Race name\"}]}");
        sb.WriteTextFile("Data/Languages/ru/Globals/Tleader.json", "{\"formatVersion\": 1, \"rows\": [{\"RACE_ID\": \"g000rr0000\", \"SEX_M\": true, \"TEXT\": \"Конрад\", \"VERIFIED\": false, \"CONTEXT\": null}]}");
        sb.WriteTextFile("Data/Languages/ru/Scens/S253SC0000/Tscen.json", "{\"formatVersion\": 1, \"rows\": [{\"NO_SCEN\": \"S253SC0000\", \"ID_OBJECT\": \"S253FT0003\", \"ID_STRING\": \"NAME_TXT\", \"TEXT\": \"Неферис\", \"SEQ_NUM\": 0}]}");
        sb.WriteTextFile("Data/Languages/ru/Scens/S095SC0000/Tscen.json", "{\"formatVersion\": 1, \"rows\": [{\"NO_SCEN\": \"S095SC0000\", \"ID_OBJECT\": \"S095FT0001\", \"ID_STRING\": \"NAME_TXT\", \"TEXT\": \"Финдар\", \"SEQ_NUM\": 0}]}");
        sb.WriteTextFile("Data/Mods/renegades/Globals/Tglobal.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Data/Mods/renegades/Scens/S253SC0000/SVars.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Data/Mods/renegades/Languages/ru/Globals/Tglobal.json", "{\"formatVersion\": 1, \"rows\": [{\"TXT_ID\": \"x000tg0000\", \"TEXT\": \"Доминион\", \"VERIFIED\": false, \"CONTEXT\": \"Race name\"}]}");
        sb.WriteTextFile("Data/Mods/renegades/Languages/ru/Globals/Tleader.json", "{\"formatVersion\": 1, \"rows\": [{\"RACE_ID\": \"g000rr0000\", \"SEX_M\": true, \"TEXT\": \"Олдрик\", \"VERIFIED\": false, \"CONTEXT\": null}]}");
        sb.WriteTextFile("Data/Mods/renegades/Languages/ru/Scens/S253SC0000/Tscen.json", "{\"formatVersion\": 1, \"rows\": [{\"NO_SCEN\": \"S253SC0000\", \"ID_OBJECT\": \"S253FT0007\", \"ID_STRING\": \"NAME_TXT\", \"TEXT\": \"Вороний утёс\", \"SEQ_NUM\": 0}]}");
        sb.WriteTextFile("Data/Mods/renegades/Languages/ru/Scens/S095SC0000/Tscen.json", "{\"formatVersion\": 1, \"rows\": [{\"NO_SCEN\": \"S095SC0000\", \"ID_OBJECT\": \"S095FT0002\", \"ID_STRING\": \"NAME_TXT\", \"TEXT\": \"Старый брод\", \"SEQ_NUM\": 0}]}");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        LanguageDatabase index = LanguageDatabaseLoader.LoadIndex(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"), "ru");
        LanguageDatabase tutorial = LanguageDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"), new Db.ModId("renegades"), "ru", new Db.ScenarioId("S253SC0000"));
        LanguageDatabase other = LanguageDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"), new Db.ModId("renegades"), "ru", new Db.ScenarioId("S095SC0000"));
        LanguageDatabase originalTutorial = LanguageDatabaseLoader.Load(sb.GetPath("Data.galleandata"), modArchivePaths: [], new Db.ModId("renegades"), scenarioModId: null, "ru", new Db.ScenarioId("S253SC0000"));

        Assert.That(index.TextGlobals, Is.EqualTo([new Db.TextGlobal(new Db.Id("x000tg0000"), "Доминион", false, "Race name")]));
        Assert.That(index.TextLeaders, Is.EqualTo([new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)]));
        Assert.That(index.ScenarioInfos, Is.Empty);
        Assert.That(index.TextScenarios, Is.Empty);
        Assert.That(tutorial.TextGlobals, Is.EqualTo([new Db.TextGlobal(new Db.Id("x000tg0000"), "Доминион", false, "Race name")]));
        Assert.That(tutorial.TextLeaders, Is.EqualTo([new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)]));
        Assert.That(tutorial.ScenarioInfos, Is.Empty);
        Assert.That(tutorial.TextScenarios, Is.EqualTo([new Db.TextScenario("S253SC0000", new Db.Id("S253FT0007"), "NAME_TXT", "Вороний утёс", 0)]));
        Assert.That(other.TextGlobals, Is.EqualTo([new Db.TextGlobal(new Db.Id("x000tg0000"), "Доминион", false, "Race name")]));
        Assert.That(other.TextLeaders, Is.EqualTo([new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)]));
        Assert.That(other.ScenarioInfos, Is.Empty);
        Assert.That(other.TextScenarios, Is.EqualTo([new Db.TextScenario("S095SC0000", new Db.Id("S095FT0001"), "NAME_TXT", "Финдар", 0)]));
        Assert.That(originalTutorial.TextGlobals, Is.EqualTo([new Db.TextGlobal(new Db.Id("x000tg0000"), "Доминион", false, "Race name")]));
        Assert.That(originalTutorial.TextLeaders, Is.EqualTo([new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)]));
        Assert.That(originalTutorial.ScenarioInfos, Is.Empty);
        Assert.That(originalTutorial.TextScenarios, Is.EqualTo([new Db.TextScenario("S253SC0000", new Db.Id("S253FT0003"), "NAME_TXT", "Неферис", 0)]));
    }

    [Test]
    public void ModFileTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Data/Globals");
        sb.CreateDirectory("Data/Scens/S095SC0000");
        sb.CreateDirectory("Data/Languages/ru/Globals");
        sb.CreateDirectory("Data/Languages/ru/Scens/S095SC0000");
        sb.CreateDirectory("Renegades/Mods/renegades/Globals");
        sb.CreateDirectory("Renegades/Mods/renegades/Scens/S253SC0000");
        sb.CreateDirectory("Renegades/Mods/renegades/Languages/ru/Globals");
        sb.CreateDirectory("Renegades/Mods/renegades/Languages/ru/Scens/S253SC0000");
        sb.WriteTextFile("Data/Globals/Tglobal.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Data/Globals/Tleader.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Data/Scens/S095SC0000/SVars.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Data/Languages/ru/Globals/Tglobal.json", "{\"formatVersion\": 1, \"rows\": [{\"TXT_ID\": \"x000tg0000\", \"TEXT\": \"Империя\", \"VERIFIED\": false, \"CONTEXT\": \"Race name\"}]}");
        sb.WriteTextFile("Data/Languages/ru/Globals/Tleader.json", "{\"formatVersion\": 1, \"rows\": [{\"RACE_ID\": \"g000rr0000\", \"SEX_M\": true, \"TEXT\": \"Конрад\", \"VERIFIED\": false, \"CONTEXT\": null}]}");
        sb.WriteTextFile("Data/Languages/ru/Scens/S095SC0000/Tscen.json", "{\"formatVersion\": 1, \"rows\": [{\"NO_SCEN\": \"S095SC0000\", \"ID_OBJECT\": \"S095FT0001\", \"ID_STRING\": \"NAME_TXT\", \"TEXT\": \"Финдар\", \"SEQ_NUM\": 0}]}");
        sb.WriteTextFile("Renegades/Mods/renegades/Globals/Tglobal.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Renegades/Mods/renegades/Scens/S253SC0000/SVars.json", "{\"formatVersion\": 1, \"rows\": []}");
        sb.WriteTextFile("Renegades/Mods/renegades/Languages/ru/Globals/Tglobal.json", "{\"formatVersion\": 1, \"rows\": [{\"TXT_ID\": \"x000tg0000\", \"TEXT\": \"Доминион\", \"VERIFIED\": false, \"CONTEXT\": \"Race name\"}]}");
        sb.WriteTextFile("Renegades/Mods/renegades/Languages/ru/Scens/S253SC0000/Tscen.json", "{\"formatVersion\": 1, \"rows\": [{\"NO_SCEN\": \"S253SC0000\", \"ID_OBJECT\": \"S253FT0007\", \"ID_STRING\": \"NAME_TXT\", \"TEXT\": \"Вороний утёс\", \"SEQ_NUM\": 0}]}");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Renegades"), sb.GetPath("Renegades.galleandata"));

        LanguageDatabase tutorial = LanguageDatabaseLoader.Load(sb.GetPath("Data.galleandata"), [sb.GetPath("Renegades.galleandata")], new Db.ModId("renegades"), new Db.ModId("renegades"), "ru", new Db.ScenarioId("S253SC0000"));
        LanguageDatabase other = LanguageDatabaseLoader.Load(sb.GetPath("Data.galleandata"), [sb.GetPath("Renegades.galleandata")], new Db.ModId("renegades"), new Db.ModId("renegades"), "ru", new Db.ScenarioId("S095SC0000"));
        IReadOnlyList<IReadOnlyList<Db.TextLeader>> leaders = LanguageDatabaseLoader.LoadTextLeaders(sb.GetPath("Data.galleandata"), [sb.GetPath("Renegades.galleandata")], new Db.ModId("renegades"), ["ru"]);

        Assert.That(tutorial.TextGlobals, Is.EqualTo([new Db.TextGlobal(new Db.Id("x000tg0000"), "Доминион", false, "Race name")]));
        Assert.That(tutorial.TextLeaders, Is.EqualTo([new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)]));
        Assert.That(tutorial.TextScenarios, Is.EqualTo([new Db.TextScenario("S253SC0000", new Db.Id("S253FT0007"), "NAME_TXT", "Вороний утёс", 0)]));
        Assert.That(other.TextGlobals, Is.EqualTo([new Db.TextGlobal(new Db.Id("x000tg0000"), "Доминион", false, "Race name")]));
        Assert.That(other.TextLeaders, Is.EqualTo([new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null)]));
        Assert.That(other.TextScenarios, Is.EqualTo([new Db.TextScenario("S095SC0000", new Db.Id("S095FT0001"), "NAME_TXT", "Финдар", 0)]));
        Assert.That(leaders, Is.EqualTo([new[] { new Db.TextLeader(new Db.Id("g000rr0000"), true, "Конрад", false, null) }]));
    }
}
