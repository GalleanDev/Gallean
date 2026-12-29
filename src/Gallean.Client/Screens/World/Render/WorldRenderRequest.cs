using System.Runtime.CompilerServices;

namespace Gallean.Client;

internal sealed record WorldRenderRequest(
    WorldState State,
    WorldPlayerId ViewPlayerId,
    WorldCursor Cursor,
    bool FogEnabled,
    WorldAnimationState? Animation,
    bool IsPlayingEvent,
    bool ReachHighlightEnabled,
    bool MapGridEnabled,
    bool ObjectHighlightEnabled)
{
    public bool Equals(WorldRenderRequest? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return ReferenceEquals(State, other.State) &&
               ViewPlayerId == other.ViewPlayerId &&
               Cursor == other.Cursor &&
               FogEnabled == other.FogEnabled &&
               ReferenceEquals(Animation, other.Animation) &&
               IsPlayingEvent == other.IsPlayingEvent &&
               ReachHighlightEnabled == other.ReachHighlightEnabled &&
               MapGridEnabled == other.MapGridEnabled &&
               ObjectHighlightEnabled == other.ObjectHighlightEnabled;
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(RuntimeHelpers.GetHashCode(State));
        hash.Add(ViewPlayerId);
        hash.Add(Cursor);
        hash.Add(FogEnabled);
        hash.Add(RuntimeHelpers.GetHashCode(Animation));
        hash.Add(IsPlayingEvent);
        hash.Add(ReachHighlightEnabled);
        hash.Add(MapGridEnabled);
        hash.Add(ObjectHighlightEnabled);

        return hash.ToHashCode();
    }
}
