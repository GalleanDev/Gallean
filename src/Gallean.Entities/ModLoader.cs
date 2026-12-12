namespace Gallean.Entities;

public static class ModLoader
{
    private const string ModsDirectoryName = "Mods";

    public static IReadOnlyList<Db.ModId> LoadModIds(string archivePath)
    {
        using DbArchive archive = DbArchive.Open(archivePath);

        DbArchive.Directory modsDirectory = archive.Root.GetDirectory(ModsDirectoryName);
        List<string> names = [];

        if (modsDirectory.Exists)
        {
            foreach (DbArchive.Directory modDirectory in modsDirectory.EnumerateDirectories())
            {
                if (!IsValidModId(modDirectory.Name))
                {
                    throw new InvalidDataException($"The mod id '{modDirectory.Name}' is not valid.");
                }

                names.Add(modDirectory.Name);
            }
        }

        names.Sort(StringComparer.Ordinal);

        List<Db.ModId> modIds = [];

        foreach (string name in names)
        {
            modIds.Add(new Db.ModId(name));
        }

        return modIds;
    }

    private static bool IsValidModId(string name)
    {
        if (name.Length <= 0)
        {
            return false;
        }

        foreach (char ch in name)
        {
            if (char.IsAsciiLetterLower(ch) || char.IsAsciiDigit(ch) || ch == '-')
            {
                continue;
            }
            else
            {
                return false;
            }
        }

        return true;
    }
}
