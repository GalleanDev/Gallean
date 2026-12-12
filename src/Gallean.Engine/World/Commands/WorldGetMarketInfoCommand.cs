using System.Collections.Immutable;
using Gallean.Common;
using CommandResult = Gallean.Engine.ICommandResult<Gallean.Engine.WorldCommandError, Gallean.Engine.WorldEvent, Gallean.Engine.WorldGetMarketInfoCommand.Result>;

namespace Gallean.Engine;

public sealed record WorldGetMarketInfoCommand(
    WorldStackId StackId,
    WorldSiteId SiteId,
    int Count) : IWorldCommand<WorldGetMarketInfoCommand.Result>
{
    public sealed record Exchange(
        WorldResourceType PlayerResource,
        WorldResourceType MarketResource,
        WorldResourceSet Cost,
        WorldResourceSet Resources,
        WorldCommandError? Error);

    public sealed record Result(ImmutableArray<Exchange> Exchanges)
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

            return Exchanges.SequenceEqual(other.Exchanges);
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Exchanges);

            return hash.ToHashCode();
        }
    }

    public CommandResult Execute(WorldState state, IEngineContext context)
    {
        WorldPlayer player = state.CurrentPlayer;

        if (!WorldCommandHelpers.TryGetCurrentPlayerStack(state, StackId, out WorldStack? stack))
        {
            return CommandResult.Fail(WorldCommandError.StackNotFound);
        }

        if (!state.Sites.TryGetValue(SiteId, out WorldSite? site))
        {
            return CommandResult.Fail(WorldCommandError.SiteNotFound);
        }

        if (site is not WorldMarketSite marketSite)
        {
            return CommandResult.Fail(WorldCommandError.SiteNotFound);
        }

        if (!marketSite.IsEntranceAt(stack.Position))
        {
            return CommandResult.Fail(WorldCommandError.StackNotAtSite);
        }

        if (ThiefCalculator.IsThief(stack, context.Definitions))
        {
            return CommandResult.Fail(WorldCommandError.ThiefSiteVisitForbidden);
        }

        ImmutableArray<WorldResourceExchangeRate> rates = context.Globals.MarketExchangeRates;
        ImmutableArray<Exchange>.Builder exchanges = ImmutableArray.CreateBuilder<Exchange>(rates.Length);

        foreach (WorldResourceExchangeRate rate in rates)
        {
            MarketSiteCalculator.ExchangeInfo exchange =
                MarketSiteCalculator.GetExchangeInfo(marketSite, player, rate.PlayerResource, rate.MarketResource, Count, context);

            exchanges.Add(new Exchange(rate.PlayerResource, rate.MarketResource, exchange.Cost, exchange.Resources, exchange.Error));
        }

        return CommandResult.Success(new Result(exchanges.ToImmutable()), []);
    }
}
