using Gallean.Common;
using Gallean.Configuration;

namespace Gallean.Client;

internal sealed record ModSelectItemViewModel(
    ModId? ModId,
    string Name,
    string? Version,
    string? Author,
    string? Description,
    IReadOnlyList<Language> Languages)
{
    public bool Equals(ModSelectItemViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return ModId == other.ModId &&
               Name == other.Name &&
               Version == other.Version &&
               Author == other.Author &&
               Description == other.Description &&
               Languages.SequenceEqual(other.Languages);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(ModId);
        hash.Add(Name);
        hash.Add(Version);
        hash.Add(Author);
        hash.Add(Description);
        hash.AddSequence(Languages);

        return hash.ToHashCode();
    }
}
