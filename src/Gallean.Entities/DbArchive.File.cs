using System.IO.Compression;

namespace Gallean.Entities;

internal sealed partial class DbArchive
{
    public sealed class File
    {
        private readonly DbArchive archive;
        private readonly string entryName;

        internal File(DbArchive archive, string entryName, string fullName)
        {
            this.archive = archive;
            this.entryName = entryName;

            FullName = fullName;
        }

        public string FullName { get; }

        public string Name => Path.GetFileName(FullName);

        public bool Exists => archive.files.ContainsKey(entryName);

        public Stream OpenRead()
        {
            if (!archive.files.TryGetValue(entryName, out ZipArchiveEntry? entry))
            {
                throw new FileNotFoundException($"The data file '{FullName}' was not found.");
            }

            return entry.Open();
        }
    }
}
