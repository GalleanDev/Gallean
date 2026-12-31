using System.Collections.Immutable;
using Gallean.Common;
using CommandResult = Gallean.Engine.ICommandResult<Gallean.Engine.WorldCommandError, Gallean.Engine.WorldEvent, Gallean.Engine.WorldGetEquipmentInfoCommand.Result>;

namespace Gallean.Engine;

public sealed record WorldGetEquipmentInfoCommand(
    WorldStackId StackId,
    ItemDefinitionId ItemId) : IWorldCommand<WorldGetEquipmentInfoCommand.Result>
{
    public sealed record Result(ImmutableArray<LeaderEquipmentSlot> Slots)
    {
        public bool Equals(Result? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Slots.SequenceEqual(other.Slots);
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Slots);

            return hash.ToHashCode();
        }
    }

    public CommandResult Execute(WorldState state, IEngineContext context)
    {
        if (!WorldCommandHelpers.TryGetCurrentPlayerStack(state, StackId, out WorldStack? stack))
        {
            return CommandResult.Fail(WorldCommandError.StackNotFound);
        }

        WorldPlan plan = WorldPlan.For(state);
        WorldFortification? fortification = plan.GetFortificationAt(stack.Position);

        if (fortification is not null && FortificationCalculator.IsRioting(fortification))
        {
            return CommandResult.Fail(WorldCommandError.CityRioting);
        }

        ItemDefinition item = context.Definitions.GetItem(ItemId);
        (WorldUnit leader, _, _) = stack.GetLeader(context.Definitions);

        LeaderAbility? requiredAbility = LeaderEquipmentCalculator.GetRequiredAbility(item.Category);

        if (requiredAbility is not null && !context.UnitStats.GetWorldUnitAbilities(leader).HasFlag(requiredAbility.Value))
        {
            return CommandResult.Fail(WorldCommandError.MissingLeaderAbility);
        }

        ImmutableArray<LeaderEquipmentSlot>.Builder slots = ImmutableArray.CreateBuilder<LeaderEquipmentSlot>();

        foreach (LeaderEquipmentSlot slot in Enum.GetValues<LeaderEquipmentSlot>())
        {
            if (LeaderEquipmentCalculator.CanPlace(item.Category, slot))
            {
                slots.Add(slot);
            }
        }

        return CommandResult.Success(new Result(slots.ToImmutable()), []);
    }
}
