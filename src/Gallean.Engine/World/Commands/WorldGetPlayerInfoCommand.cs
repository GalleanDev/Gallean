using System.Collections.Immutable;
using Gallean.Common;
using CommandResult = Gallean.Engine.ICommandResult<Gallean.Engine.WorldCommandError, Gallean.Engine.WorldEvent, Gallean.Engine.WorldGetPlayerInfoCommand.Result>;

namespace Gallean.Engine;

public sealed record WorldGetPlayerInfoCommand(WorldPlayerId PlayerId) : IWorldCommand<WorldGetPlayerInfoCommand.Result>
{
    public sealed record Result(
        WorldResourceSet TotalIncome,
        WorldResourceSet CapitalIncome,
        WorldResourceSet CitiesIncome,
        WorldResourceSet ResourceNodesIncome,
        ImmutableArray<UnitDefinitionId> PurchasableUnitIds)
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

            return TotalIncome == other.TotalIncome &&
                   CapitalIncome == other.CapitalIncome &&
                   CitiesIncome == other.CitiesIncome &&
                   ResourceNodesIncome == other.ResourceNodesIncome &&
                   PurchasableUnitIds.SequenceEqual(other.PurchasableUnitIds);
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.Add(TotalIncome);
            hash.Add(CapitalIncome);
            hash.Add(CitiesIncome);
            hash.Add(ResourceNodesIncome);
            hash.AddSequence(PurchasableUnitIds);

            return hash.ToHashCode();
        }
    }

    public CommandResult Execute(WorldState state, IEngineContext context)
    {
        WorldPlayer player = state.Players[PlayerId];
        PlayerIncomeCalculator.IncomeInfo info = PlayerIncomeCalculator.GetIncomeInfo(player, state, context);
        ImmutableArray<UnitDefinitionId> purchasableUnitIds = PlayerUnitsCalculator.GetPurchasable(player, state, context);
        Result result = new(info.Total, info.Capital, info.Cities, info.ResourceNodes, purchasableUnitIds);

        return CommandResult.Success(result, []);
    }
}
