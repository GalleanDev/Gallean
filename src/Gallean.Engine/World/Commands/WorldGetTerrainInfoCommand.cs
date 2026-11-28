using System.Collections.Immutable;
using CommandResult = Gallean.Engine.ICommandResult<Gallean.Engine.WorldCommandError, Gallean.Engine.WorldEvent, Gallean.Engine.WorldGetTerrainInfoCommand.Result>;

namespace Gallean.Engine;

public sealed record WorldGetTerrainInfoCommand : IWorldCommand<WorldGetTerrainInfoCommand.Result>
{
    public sealed record Result(ImmutableArray<PlayerTerrain> Players);

    public sealed record PlayerTerrain(WorldPlayerId PlayerId, WorldRace Race, int Percentage);

    public CommandResult Execute(WorldState state, IEngineContext context)
    {
        ImmutableArray<PlayerTerrain>.Builder players = ImmutableArray.CreateBuilder<PlayerTerrain>();

        foreach (WorldPlayer player in state.Players.Values)
        {
            if (WorldHelpers.IsRacePlayable(player.Race))
            {
                WorldMapTerrain terrain = WorldHelpers.GetNativeTerrain(player.Race);
                int percentage = TerrainTransformCalculator.GetTransformedPercentage(state.Map, terrain);

                players.Add(new PlayerTerrain(player.Id, player.Race, percentage));
            }
        }

        return CommandResult.Success(new Result(players.ToImmutable()), []);
    }
}
