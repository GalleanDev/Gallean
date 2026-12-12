using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine.Contracts;

public sealed record WorldMarketSite(
    WorldSiteId Id,
    WorldFootprint Footprint,
    WorldObjectVariant Variant,
    ScenarioTextId TitleTextId,
    ScenarioTextId GreetingTextId,
    WorldResourceSet Resources,
    ImmutableSortedSet<WorldResourceType> InfiniteResources,
    ImmutableSortedSet<WorldPlayerId> VisitorIds,
    int AiPriority,
    int SabotageTurns = 0) : WorldSite(Id, Footprint, Variant, TitleTextId, GreetingTextId, VisitorIds, AiPriority)
{
    public bool Equals(WorldMarketSite? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Id == other.Id &&
               Footprint == other.Footprint &&
               Variant == other.Variant &&
               TitleTextId == other.TitleTextId &&
               GreetingTextId == other.GreetingTextId &&
               Resources == other.Resources &&
               InfiniteResources.SequenceEqual(other.InfiniteResources) &&
               VisitorIds.SequenceEqual(other.VisitorIds) &&
               AiPriority == other.AiPriority &&
               SabotageTurns == other.SabotageTurns;
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(Id);
        hash.Add(Footprint);
        hash.Add(Variant);
        hash.Add(TitleTextId);
        hash.Add(GreetingTextId);
        hash.Add(Resources);
        hash.AddSequence(InfiniteResources);
        hash.AddSequence(VisitorIds);
        hash.Add(AiPriority);
        hash.Add(SabotageTurns);

        return hash.ToHashCode();
    }
}
