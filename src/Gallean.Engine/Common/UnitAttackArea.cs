using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public closed record UnitAttackArea
{
    public static UnitAttackArea Target { get; } = new Pattern([], 1);

    public sealed record All : UnitAttackArea;

    public sealed record Pattern(ImmutableArray<UnitAttackAreaCell> Cells, int MaxTargets) : UnitAttackArea
    {
        public bool Equals(Pattern? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Cells.SequenceEqual(other.Cells) &&
                   MaxTargets == other.MaxTargets;
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Cells);
            hash.Add(MaxTargets);

            return hash.ToHashCode();
        }
    }
}
