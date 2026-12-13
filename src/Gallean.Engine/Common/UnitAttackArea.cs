using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public closed record UnitAttackArea
{
    public static UnitAttackArea Target { get; } = new Pattern([], false);

    public sealed record All : UnitAttackArea;

    public sealed record AllReachable : UnitAttackArea;

    public sealed record NearestLineOrAll : UnitAttackArea;

    public sealed record Pattern(ImmutableArray<UnitAttackAreaOffset> Offsets, bool BothLines) : UnitAttackArea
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

            return Offsets.SequenceEqual(other.Offsets) &&
                   BothLines == other.BothLines;
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Offsets);
            hash.Add(BothLines);

            return hash.ToHashCode();
        }
    }

    public sealed record Block(bool FollowsAttacker) : UnitAttackArea;

    public sealed record NearNeighbor : UnitAttackArea;

    public sealed record NearLine : UnitAttackArea;

    public sealed record NearPierce : UnitAttackArea;

    public sealed record Pierce(int ChancePercent, UnitAttackArea Area) : UnitAttackArea;

    public sealed record RandomPick(
        UnitAttackPickType Type,
        int Count,
        int? LevelsPerCount,
        bool IsChained,
        int LargeUnitWeight) : UnitAttackArea;

    public sealed record SlowerUnits(int ChancePercentPerLevel, int MaxLevelChancePercent) : UnitAttackArea;

    public sealed record WhenWounded(int HitpointsPercent, UnitAttackArea Area) : UnitAttackArea;

    public sealed record StatusUnits(UnitAttackType Type, int ChancePercent, UnitAttackArea Area) : UnitAttackArea;

    public sealed record ChancePick(int ChancePercent, int WoundChancePercent, UnitAttackArea Area) : UnitAttackArea;
}
