using Gallean.Common;

namespace Gallean.Engine;

public sealed record ModInfo(
    ModId Id,
    string Name,
    string Version,
    string? Author,
    IReadOnlyList<Language> Languages)
{
    public bool Equals(ModInfo? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Id == other.Id &&
               Name == other.Name &&
               Version == other.Version &&
               Author == other.Author &&
               Languages.SequenceEqual(other.Languages);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(Id);
        hash.Add(Name);
        hash.Add(Version);
        hash.Add(Author);
        hash.AddSequence(Languages);

        return hash.ToHashCode();
    }
}
