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
               Animation == other.Animation &&
               IsPlayingEvent == other.IsPlayingEvent &&
               ReachHighlightEnabled == other.ReachHighlightEnabled &&
               ObjectHighlightEnabled == other.ObjectHighlightEnabled;
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(RuntimeHelpers.GetHashCode(State));
        hash.Add(ViewPlayerId);
        hash.Add(Cursor);
        hash.Add(FogEnabled);
        hash.Add(Animation);
        hash.Add(IsPlayingEvent);
        hash.Add(ReachHighlightEnabled);
        hash.Add(ObjectHighlightEnabled);

        return hash.ToHashCode();
    }
}
