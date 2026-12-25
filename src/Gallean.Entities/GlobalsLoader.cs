using Gallean.Common;

namespace Gallean.Entities;

public static class GlobalsLoader
{
    private const string FileName = "Globals.json";

    public static Db.Globals Load(string archivePath, IReadOnlyList<string> modArchivePaths, Db.ModId? modId)
    {
        using DbArchive archive = DbArchive.Open(archivePath, modArchivePaths);

        DbArchive.Directory rootDirectory = GetRootDirectory(archive, modId);
        DbArchive.File file = rootDirectory.GetFile(FileName);

        if (file.Exists)
        {
            using Stream stream = file.OpenRead();

            return DbJsonSerializerContext.Default.GlobalsInfo.DeserializeRequired(stream);
        }
        else
        {
            return new Db.Globals();
        }
    }

    private static DbArchive.Directory GetRootDirectory(DbArchive archive, Db.ModId? modId)
    {
        if (modId is not null)
        {
            return archive.GetModDirectory(modId.Value);
        }
        else
        {
            return archive.Root;
        }
    }
}
