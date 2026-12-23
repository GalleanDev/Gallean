using Gallean.Common;

namespace Gallean.Client;

internal sealed record AttackReachViewModel(IReadOnlyList<AttackReachDiagram> Diagrams)
{
    public bool Equals(AttackReachViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Diagrams.SequenceEqual(other.Diagrams);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.AddSequence(Diagrams);

        return hash.ToHashCode();
    }
}
