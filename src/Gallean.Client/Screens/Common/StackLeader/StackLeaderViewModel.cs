using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record StackLeaderViewModel(
    ManagementScreenViewModel Screen,
    WorldStackId StackId,
    AssetSpriteKey.UnitEventPortrait PortraitKey,
    string Title,
    IReadOnlyList<StatRowViewModel> Stats,
    UnitDetailsViewModel Details) : IDetailsSource
{
    object? IDetailsSource.DetailsContent => Details;

    public bool Equals(StackLeaderViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return ReferenceEquals(Screen, other.Screen) &&
               StackId == other.StackId &&
               PortraitKey == other.PortraitKey &&
               Title == other.Title &&
               Stats.SequenceEqual(other.Stats) &&
               Details == other.Details;
    }

    public static StackLeaderViewModel Create(
        ManagementScreenViewModel screen,
        WorldStack stack,
        WorldGetStackInfoCommand.Result stackInfo,
        WorldPlayer owner,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        (WorldUnit Leader, GridPosition Position, UnitDefinition Definition) leader = stack.GetLeader(definitions);
        UnitStats leaderStats = stats.GetWorldUnitStats(leader.Leader);
        StackStats stackStats = stats.GetWorldStackStats(stack);

        IReadOnlyList<StatRowViewModel> rows =
        [
            new(IconMoniker.Hitpoint, Tr("Hit points"), new StatValueViewModel(TextSpans.FromText($"{leader.Leader.Hitpoints} / {leaderStats.MaxHitpoints}"), 0), null, null),
            new(IconMoniker.Movement, Tr("Movement"), new StatValueViewModel(TextSpans.FromText($"{stack.MovementPoints} / {stackStats.MaxMovementPoints}"), 0), null, null),
            new(IconMoniker.Stack, Tr("Units"), new StatValueViewModel(TextSpans.FromText($"{stackInfo.OccupiedLeadership} / {stackInfo.TotalLeadership}"), 0), null, null),
            new(IconMoniker.Leadership, Tr("Leadership"), new StatValueViewModel(TextSpans.FromText($"{stackStats.Leadership}"), 0), null, null)
        ];

        return new StackLeaderViewModel(
            screen,
            stack.Id,
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leader.Leader.DefinitionId)) { ModId = definitions.ModId },
            UnitNameResolver.Resolve(leader.Leader, definitions, texts),
            rows,
            UnitDetailsViewModel.CreateFromWorld(leader.Leader, owner, definitions, texts, stats));
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.Add(Screen);
        hash.Add(StackId);
        hash.Add(PortraitKey);
        hash.Add(Title);
        hash.AddSequence(Stats);
        hash.Add(Details);

        return hash.ToHashCode();
    }
}
