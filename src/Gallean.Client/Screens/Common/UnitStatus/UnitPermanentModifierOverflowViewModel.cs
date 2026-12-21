using Gallean.Common;

namespace Gallean.Client;

internal sealed record UnitPermanentModifierOverflowViewModel(IReadOnlyList<UnitPermanentModifierViewModel> Modifiers) : UnitPermanentModifierEntryViewModel
{
    public string CountText => $"+{Modifiers.Count}";

    public bool Equals(UnitPermanentModifierOverflowViewModel? other)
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
