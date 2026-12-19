using Gallean.Common;

namespace Gallean.Client;

internal sealed record WorldCursor(
    WorldStackId? StackId,
    IReadOnlyList<WorldPosition> ReachablePositions,
    WorldPathSelection? Path,
    WorldPosition? HoverTile,
    WorldPosition? HoverTarget,
    WorldPosition? HoverObject,
    IReadOnlyList<WorldPosition> HoverArea,
    WorldCursorAction? Action)
{
    public static readonly WorldCursor Empty = new(null, [], null, null, null, null, [], null);

    public bool Equals(WorldCursor? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return StackId == other.StackId &&
               HoverTile == other.HoverTile &&
               HoverTarget == other.HoverTarget &&
               HoverObject == other.HoverObject &&
               Action == other.Action &&
               Path == other.Path &&
               (ReferenceEquals(HoverArea, other.HoverArea) || HoverArea.SequenceEqual(other.HoverArea)) &&
               (ReferenceEquals(ReachablePositions, other.ReachablePositions) || ReachablePositions.SequenceEqual(other.ReachablePositions));
    }

    public WorldCursor SelectStack(WorldStackId? stackId)
    {
        return this with { StackId = stackId, ReachablePositions = [], Path = null };
    }

    public WorldCursor ReconcileWith(WorldState world)
    {
        if (StackId is not null && !world.Stacks.ContainsKey(StackId.Value))
        {
            return SelectStack(null);
        }

        return this;
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(StackId);
        hash.AddSequence(ReachablePositions);
        hash.Add(Path);
        hash.Add(HoverTile);
        hash.Add(HoverTarget);
        hash.Add(HoverObject);
        hash.AddSequence(HoverArea);
        hash.Add(Action);

        return hash.ToHashCode();
    }
}
