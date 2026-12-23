using Avalonia.Media;
using Gallean.Common;

namespace Gallean.Client;

internal sealed record AttackReachDiagram(
    BattleSide AttackerSide,
    GridPosition AttackerPosition,
    BattleSide TargetSide,
    GridPosition? TargetPosition,
    IReadOnlyList<AttackReachTile> Tiles,
    Color HitColor,
    double PartialShare,
    int RandomHitCount,
    IReadOnlyList<GridPosition> ChainPositions,
    IconMoniker? ConditionIcon)
{
    public bool Equals(AttackReachDiagram? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return AttackerSide == other.AttackerSide &&
               AttackerPosition == other.AttackerPosition &&
               TargetSide == other.TargetSide &&
               TargetPosition == other.TargetPosition &&
               Tiles.SequenceEqual(other.Tiles) &&
               HitColor == other.HitColor &&
               PartialShare.Equals(other.PartialShare) &&
               RandomHitCount == other.RandomHitCount &&
               ChainPositions.SequenceEqual(other.ChainPositions) &&
               ConditionIcon == other.ConditionIcon;
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(AttackerSide);
        hash.Add(AttackerPosition);
        hash.Add(TargetSide);
        hash.Add(TargetPosition);
        hash.AddSequence(Tiles);
        hash.Add(HitColor);
        hash.Add(PartialShare);
        hash.Add(RandomHitCount);
        hash.AddSequence(ChainPositions);
        hash.Add(ConditionIcon);

        return hash.ToHashCode();
    }
}
