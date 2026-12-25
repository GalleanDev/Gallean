using System.IO.Compression;

namespace Gallean.Entities;

internal sealed partial class DbArchive : IDisposable
{
    private const int BufferSize = 64 * 1024;
    private const string ModsDirectoryName = "Mods";

    private readonly string path;
    private readonly List<ZipArchive> archives = [];
    private readonly Dictionary<string, ZipArchiveEntry> files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> directories = new(StringComparer.Ordinal);

    private DbArchive(string path)
    {
        this.path = path;

        directories.Add(string.Empty, []);
    }

    public Directory Root => new(this, string.Empty, path);

    public Directory GetModDirectory(Db.ModId modId)
    {
        Directory modsDirectory = Root.GetDirectory(ModsDirectoryName);
        Directory modDirectory = modsDirectory.GetDirectory(modId.Value);

        if (!modDirectory.Exists)
        {
            throw new DirectoryNotFoundException($"The data directory '{modDirectory.FullName}' was not found.");
        }

        return modDirectory;
    }

    public IReadOnlyList<Directory> GetDataDirectories(Db.ModId? modId)
    {
        if (modId is not null)
        {
            return [GetModDirectory(modId.Value), Root];
        }
        else
        {
            return [Root];
        }
    }

    public static DbArchive Open(string path, IReadOnlyList<string> modPaths)
    {
        DbArchive archive = new(path);

        try
        {
            ZipArchive zip = archive.OpenZip(path);

            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                archive.AddEntry(entry);
            }

            foreach (string modPath in modPaths)
            {
                ZipArchive modZip = archive.OpenZip(modPath);

                foreach (ZipArchiveEntry entry in modZip.Entries)
                {
                    if (entry.FullName.StartsWith($"{ModsDirectoryName}/", StringComparison.Ordinal))
                    {
                        archive.AddEntry(entry);
                    }
                }
            }
        }
        catch
        {
            archive.Dispose();

            throw;
        }

        return archive;
    }

    public void Dispose()
    {
        foreach (ZipArchive zip in archives)
        {
            zip.Dispose();
        }
    }

    private ZipArchive OpenZip(string zipPath)
    {
        FileStream stream = new(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, BufferSize);

        try
        {
            ZipArchive zip = new(stream, ZipArchiveMode.Read);
            archives.Add(zip);

            return zip;
        }
        catch
        {
            stream.Dispose();

            throw;
        }
    }

    private void AddEntry(ZipArchiveEntry entry)
    {
        string entryName = entry.FullName;
        string directory = string.Empty;
        int nameIndex = 0;
        int separatorIndex = entryName.IndexOf('/');

        while (separatorIndex >= 0)
        {
            string parent = directory;

            directory = entryName[..(separatorIndex + 1)];

            if (directories.TryAdd(directory, []))
            {
                directories[parent].Add(entryName[nameIndex..separatorIndex]);
            }

            nameIndex = separatorIndex + 1;
            separatorIndex = entryName.IndexOf('/', nameIndex);
        }

        if (nameIndex < entryName.Length)
        {
            files[entryName] = entry;
        }
    }
}
