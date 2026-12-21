using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record WorldStackActionsViewModel(IReadOnlyList<WorldStackActionItemViewModel> Items)
{
    public bool Equals(WorldStackActionsViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Items.SequenceEqual(other.Items);
    }

    public static WorldStackActionsViewModel Create(
        WorldState world,
        WorldStack stack,
        IGameDefinitionProvider definitions,
        IUnitStatsProvider stats,
        WorldGetRodInfoCommand.Result? rodInfo,
        bool canUseSpellItems)
    {
        (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(definitions);
        LeaderAbility leaderAbilities = stats.GetWorldUnitAbilities(leader);

        List<WorldStackActionItemViewModel> items = [];

        WorldStack? exchangeStack = FindOwnAdjacentStack(world, stack);

        if (exchangeStack is not null)
        {
            items.Add(new WorldStackActionItemViewModel(Tr("Exchange"), IconMoniker.Exchange, Tr("X"), IsAvailable: true, IsHighlighted: true, new WorldStackAction.Exchange(stack.Id, exchangeStack.Id)));
        }

        if (stack.PendingLeaderUpgrades > 0)
        {
            items.Add(new WorldStackActionItemViewModel(Tr("Learn a new ability ({0})", stack.PendingLeaderUpgrades), IconMoniker.LearnAbility, Tr("L"), IsAvailable: true, IsHighlighted: true, new WorldStackAction.LearnAbility(stack.Id)));
        }

        if (canUseSpellItems)
        {
            items.Add(new WorldStackActionItemViewModel(Tr("Scrolls and staffs"), IconMoniker.Magic, Tr("I"), IsAvailable: true, IsHighlighted: false, new WorldStackAction.SpellItems(stack.Id)));
        }

        if (leaderAbilities.HasFlag(LeaderAbility.Rod))
        {
            bool canPlant = rodInfo is not null && rodInfo.PlantPositions.Length > 0;
            bool canDestroy = rodInfo is not null && rodInfo.RemovePositions.Length > 0;

            items.Add(new WorldStackActionItemViewModel(Tr("Plant rod"), IconMoniker.PlantRod, Tr("R"), canPlant, IsHighlighted: false, new WorldStackAction.CreateRod(stack.Id)));
            items.Add(new WorldStackActionItemViewModel(Tr("Destroy rod"), IconMoniker.DestroyRod, Tr("Shift+R"), canDestroy, canDestroy, new WorldStackAction.DestroyRod(stack.Id)));
        }

        return new WorldStackActionsViewModel(items);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.AddSequence(Items);

        return hash.ToHashCode();
    }

    private static WorldStack? FindOwnAdjacentStack(WorldState world, WorldStack stack)
    {
        foreach (WorldStack other in world.Stacks.Values)
        {
            if (other.Id != stack.Id && other.OwnerId == stack.OwnerId && stack.Position.IsAdjacentTo(other.Position))
            {
                return other;
            }
        }

        return null;
    }
}
