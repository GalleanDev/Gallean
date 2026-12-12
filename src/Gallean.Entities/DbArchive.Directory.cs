namespace Gallean.Entities;

internal sealed partial class DbArchive
{
    public sealed class Directory
    {
        private readonly DbArchive archive;
        private readonly string entryName;

        internal Directory(DbArchive archive, string entryName, string fullName)
        {
            this.archive = archive;
            this.entryName = entryName;

            FullName = fullName;
        }

        public string FullName { get; }

        public string Name => Path.GetFileName(FullName);

        public bool Exists => archive.directories.ContainsKey(entryName);

        public Directory GetDirectory(string name)
        {
            return new Directory(archive, $"{entryName}{name}/", Path.Combine(FullName, name));
        }

        public File GetFile(string name)
        {
            return new File(archive, $"{entryName}{name}", Path.Combine(FullName, name));
        }

        public IEnumerable<Directory> EnumerateDirectories()
        {
            if (!archive.directories.TryGetValue(entryName, out List<string>? names))
            {
                throw new DirectoryNotFoundException($"The data directory '{FullName}' was not found.");
            }

            return names.Select(GetDirectory);
        }
    }
}
