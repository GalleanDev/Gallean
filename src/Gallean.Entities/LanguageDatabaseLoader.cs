using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Gallean.Entities;

public static class LanguageDatabaseLoader
{
    private const string LanguagesDirectoryName = "Languages";

    private static readonly DbJsonSerializerContext Context = CreateContext();

    public static LanguageDatabase LoadIndex(
        string archivePath,
        IReadOnlyList<string> modArchivePaths,
        Db.ModId? modId,
        string languageCode)
    {
        using DbArchive archive = DbArchive.Open(archivePath, modArchivePaths);

        return LoadIndex(archive.GetDataDirectories(modId), languageCode);
    }

    public static LanguageDatabase Load(
        string archivePath,
        IReadOnlyList<string> modArchivePaths,
        Db.ModId? modId,
        Db.ModId? scenarioModId,
        string languageCode,
        Db.ScenarioId scenarioId)
    {
        using DbArchive archive = DbArchive.Open(archivePath, modArchivePaths);

        IReadOnlyList<DbArchive.Directory> dataDirectories = archive.GetDataDirectories(modId);
        IReadOnlyList<DbArchive.Directory> scenarioDataDirectories = archive.GetDataDirectories(scenarioModId);
        DbArchive.Directory scenarioDataDirectory = GetScenarioDataDirectory(scenarioDataDirectories, scenarioId);
        DbArchive.Directory languageDirectory = GetLanguageDirectory(scenarioDataDirectory, languageCode);
        DbArchive.Directory scenariosDirectory = languageDirectory.GetDirectory(ScenarioDatabaseLoader.DirectoryName);
        DbArchive.Directory scenarioDirectory = scenariosDirectory.GetDirectory(scenarioId.Value);

        return new LanguageDatabase(
            ReadOptional(GetFile(dataDirectories, languageCode, GlobalDatabaseLoader.DirectoryName, "Tglobal.json"), Context.TextGlobalListInfo),
            ReadOptional(GetFile(dataDirectories, languageCode, GlobalDatabaseLoader.DirectoryName, "Tleader.json"), Context.TextLeaderListInfo),
            ReadOptional(GetFile(scenarioDataDirectories, languageCode, ScenarioDatabaseLoader.DirectoryName, "Sinfo.json"), Context.ScenarioInfoListInfo),
            ReadOptional(scenarioDirectory.GetFile("Tscen.json"), Context.TextScenarioListInfo));
    }

    public static IReadOnlyList<IReadOnlyList<Db.TextLeader>> LoadTextLeaders(
        string archivePath,
        IReadOnlyList<string> modArchivePaths,
        Db.ModId? modId,
        IReadOnlyList<string> languageCodes)
    {
        using DbArchive archive = DbArchive.Open(archivePath, modArchivePaths);

        IReadOnlyList<DbArchive.Directory> dataDirectories = archive.GetDataDirectories(modId);
        List<IReadOnlyList<Db.TextLeader>> result = [];

        foreach (string languageCode in languageCodes)
        {
            result.Add(ReadOptional(GetFile(dataDirectories, languageCode, GlobalDatabaseLoader.DirectoryName, "Tleader.json"), Context.TextLeaderListInfo));
        }

        return result;
    }

    private static DbArchive.Directory GetLanguageDirectory(DbArchive.Directory dataDirectory, string languageCode)
    {
        DbArchive.Directory languagesDirectory = dataDirectory.GetDirectory(LanguagesDirectoryName);

        return languagesDirectory.GetDirectory(languageCode);
    }

    private static DbArchive.Directory GetScenarioDataDirectory(IReadOnlyList<DbArchive.Directory> dataDirectories, Db.ScenarioId scenarioId)
    {
        foreach (DbArchive.Directory dataDirectory in dataDirectories)
        {
            DbArchive.Directory scenariosDirectory = dataDirectory.GetDirectory(ScenarioDatabaseLoader.DirectoryName);
            DbArchive.Directory scenarioDirectory = scenariosDirectory.GetDirectory(scenarioId.Value);

            if (scenarioDirectory.Exists)
            {
                return dataDirectory;
            }
        }

        return dataDirectories[^1];
    }

    private static DbArchive.Directory GetFileDataDirectory(IReadOnlyList<DbArchive.Directory> dataDirectories, string directoryName, string fileName)
    {
        foreach (DbArchive.Directory dataDirectory in dataDirectories)
        {
            DbArchive.Directory directory = dataDirectory.GetDirectory(directoryName);
            DbArchive.File file = directory.GetFile(fileName);

            if (file.Exists)
            {
                return dataDirectory;
            }
        }

        return dataDirectories[^1];
    }

    private static DbArchive.File GetFile(
        IReadOnlyList<DbArchive.Directory> dataDirectories,
        string languageCode,
        string directoryName,
        string fileName)
    {
        DbArchive.Directory dataDirectory = GetFileDataDirectory(dataDirectories, directoryName, fileName);
        DbArchive.Directory languageDirectory = GetLanguageDirectory(dataDirectory, languageCode);
        DbArchive.Directory directory = languageDirectory.GetDirectory(directoryName);

        return directory.GetFile(fileName);
    }

    private static LanguageDatabase LoadIndex(IReadOnlyList<DbArchive.Directory> dataDirectories, string languageCode)
    {
        return new LanguageDatabase(
            ReadOptional(GetFile(dataDirectories, languageCode, GlobalDatabaseLoader.DirectoryName, "Tglobal.json"), Context.TextGlobalListInfo),
            ReadOptional(GetFile(dataDirectories, languageCode, GlobalDatabaseLoader.DirectoryName, "Tleader.json"), Context.TextLeaderListInfo),
            ReadOptional(GetFile(dataDirectories, languageCode, ScenarioDatabaseLoader.DirectoryName, "Sinfo.json"), Context.ScenarioInfoListInfo),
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
