using System.IO.Compression;

namespace Gallean.Entities;

internal sealed partial class DbArchive : IDisposable
{
    private const int BufferSize = 64 * 1024;

    private readonly string path;
    private readonly ZipArchive archive;
    private readonly Dictionary<string, ZipArchiveEntry> files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> directories = new(StringComparer.Ordinal);

    private DbArchive(string path, ZipArchive archive)
    {
        this.path = path;
        this.archive = archive;

        directories.Add(string.Empty, []);

        foreach (ZipArchiveEntry entry in archive.Entries)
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
                files.Add(entryName, entry);
            }
        }
    }

    public Directory Root => new(this, string.Empty, path);

    public Directory GetModDirectory(Db.ModId modId)
    {
        Directory modsDirectory = Root.GetDirectory("Mods");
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

    public static DbArchive Open(string path)
    {
        FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, BufferSize);

        try
        {
            return new DbArchive(path, new ZipArchive(stream, ZipArchiveMode.Read));
        }
        catch
        {
            stream.Dispose();

            throw;
        }
    }

    public void Dispose()
    {
        archive.Dispose();
    }
}
