using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine.Contracts;

public sealed record WorldPlayerSpellbook(
    ImmutableSortedSet<WorldSpellDefinitionId> Available,
    ImmutableSortedSet<WorldSpellDefinitionId> Acquired,
    ImmutableSortedDictionary<WorldSpellDefinitionId, int>? CastCounts = null)
{
    public ImmutableSortedDictionary<WorldSpellDefinitionId, int> CastCounts { get; init; } =
        CastCounts ?? ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty;

    public bool Equals(WorldPlayerSpellbook? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Available.SequenceEqual(other.Available) &&
               Acquired.SequenceEqual(other.Acquired) &&
               CastCounts.SequenceEqual(other.CastCounts);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.AddSequence(Available);
        hash.AddSequence(Acquired);
        hash.AddSequence(CastCounts);

        return hash.ToHashCode();
    }
}
