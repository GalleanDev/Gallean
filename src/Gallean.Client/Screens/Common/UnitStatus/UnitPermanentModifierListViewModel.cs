using Gallean.Common;

namespace Gallean.Client;

internal sealed record UnitPermanentModifierListViewModel(IReadOnlyList<UnitPermanentModifierViewModel> Modifiers)
{
    private const int SummaryLimit = 6;

    public int Count => Modifiers.Count;
    public IReadOnlyList<UnitPermanentModifierViewModel> SummaryModifiers => GetRange(0, SummaryLimit);
    public int SummaryOverflowCount => Count - SummaryModifiers.Count;
    public string SummaryOverflowText => $"+{SummaryOverflowCount}";

    public IReadOnlyList<UnitPermanentModifierViewModel> GetRange(int start, int limit)
    {
        List<UnitPermanentModifierViewModel> result = [];

        for (int index = start; index < Math.Min(Count, start + limit); index++)
        {
            result.Add(Modifiers[index]);
        }

        return result;
    }

    public bool Equals(UnitPermanentModifierListViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Modifiers.SequenceEqual(other.Modifiers);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.AddSequence(Modifiers);

        return hash.ToHashCode();
    }
}
