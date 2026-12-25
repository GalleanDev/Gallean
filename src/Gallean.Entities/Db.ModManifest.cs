namespace Gallean.Entities;

public static partial class Db
{
    public sealed record ModManifest(
        string Name,
        string Version,
        IReadOnlyList<string> Languages,
        string? Author = null,
        IReadOnlyDictionary<string, string>? Description = null);
}
