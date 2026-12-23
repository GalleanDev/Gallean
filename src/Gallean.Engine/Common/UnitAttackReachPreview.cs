using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public sealed record UnitAttackReachPreview(
    bool TargetsAllies,
    GridPosition AttackerPosition,
    GridPosition? TargetPosition,
    ImmutableArray<UnitAttackReachTile> Tiles,
    int ChancePercent,
    int RandomHitCount,
    ImmutableArray<GridPosition> ChainPositions,
    UnitAttackReachCondition Condition)
{
    public bool Equals(UnitAttackReachPreview? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return TargetsAllies == other.TargetsAllies &&
               AttackerPosition == other.AttackerPosition &&
               TargetPosition == other.TargetPosition &&
               Tiles.SequenceEqual(other.Tiles) &&
               ChancePercent == other.ChancePercent &&
               RandomHitCount == other.RandomHitCount &&
               ChainPositions.SequenceEqual(other.ChainPositions) &&
               Condition == other.Condition;
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(TargetsAllies);
        hash.Add(AttackerPosition);
        hash.Add(TargetPosition);
        hash.AddSequence(Tiles);
        hash.Add(ChancePercent);
        hash.Add(RandomHitCount);
        hash.AddSequence(ChainPositions);
        hash.Add(Condition);

        return hash.ToHashCode();
    }
}
