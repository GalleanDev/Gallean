using Gallean.Common;

namespace Gallean.Client;

internal sealed record UnitWardGridViewModel(IReadOnlyList<UnitWardItemViewModel> CommonWards, IReadOnlyList<UnitWardItemViewModel> ExtraWards)
{
    public bool Equals(UnitWardGridViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return CommonWards.SequenceEqual(other.CommonWards) &&
               ExtraWards.SequenceEqual(other.ExtraWards);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.AddSequence(CommonWards);
        hash.AddSequence(ExtraWards);

        return hash.ToHashCode();
    }
}
