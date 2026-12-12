using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Gallean.Entities;

public static class LanguageDatabaseLoader
{
    private const string LanguagesDirectoryName = "Languages";

    private static readonly DbJsonSerializerContext Context = CreateContext();

    public static LanguageDatabase LoadIndex(string archivePath, string languageCode)
    {
        using DbArchive archive = DbArchive.Open(archivePath);

        return LoadIndex(GetLanguageDirectory(archive, languageCode));
    }

    public static LanguageDatabase Load(string archivePath, string languageCode, Db.ScenarioId scenarioId)
    {
        using DbArchive archive = DbArchive.Open(archivePath);

        DbArchive.Directory languageDirectory = GetLanguageDirectory(archive, languageCode);
        DbArchive.Directory scenariosDirectory = languageDirectory.GetDirectory(ScenarioDatabaseLoader.DirectoryName);
        DbArchive.Directory scenarioDirectory = scenariosDirectory.GetDirectory(scenarioId.Value);
        LanguageDatabase index = LoadIndex(languageDirectory);

        return index with { TextScenarios = ReadOptional(scenarioDirectory.GetFile("Tscen.json"), Context.TextScenarioListInfo) };
    }

    private static DbArchive.Directory GetLanguageDirectory(DbArchive archive, string languageCode)
    {
        DbArchive.Directory languagesDirectory = archive.Root.GetDirectory(LanguagesDirectoryName);

        return languagesDirectory.GetDirectory(languageCode);
    }

    private static LanguageDatabase LoadIndex(DbArchive.Directory languageDirectory)
    {
        DbArchive.Directory globalsDirectory = languageDirectory.GetDirectory(GlobalDatabaseLoader.DirectoryName);
        DbArchive.Directory scenariosDirectory = languageDirectory.GetDirectory(ScenarioDatabaseLoader.DirectoryName);

        return new LanguageDatabase(
            ReadOptional(globalsDirectory.GetFile("Tglobal.json"), Context.TextGlobalListInfo),
            ReadOptional(globalsDirectory.GetFile("Tleader.json"), Context.TextLeaderListInfo),
            ReadOptional(scenariosDirectory.GetFile("Sinfo.json"), Context.ScenarioInfoListInfo),
            []);
    }

    private static DbJsonSerializerContext CreateContext()
    {
        JsonSerializerOptions options = new(DbJsonSerializerContext.Default.Options);
        options.Converters.Add(new Db.IdJsonConverterFactory());

        return new DbJsonSerializerContext(options);
    }

    private static List<T> ReadOptional<T>(DbArchive.File file, JsonTypeInfo<List<T>> typeInfo)
    {
        if (file.Exists)
        {
            using Stream stream = file.OpenRead();

            return DbFileReader.Read(stream, typeInfo);
        }
        else
        {
            return [];
        }
    }
}
