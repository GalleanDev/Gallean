using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record WorldTerrainViewModel(IReadOnlyList<WorldTerrainRowViewModel> Rows)
{
    public bool Equals(WorldTerrainViewModel? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Rows.SequenceEqual(other.Rows);
    }

    public static WorldTerrainViewModel Create(
        WorldState state,
        WorldGetTerrainInfoCommand.Result info,
        WorldPlayerId viewPlayerId,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        List<WorldTerrainRowViewModel> rows = [];

        foreach (WorldGetTerrainInfoCommand.PlayerTerrain terrain in info.Players)
        {
            WorldPlayer player = state.Players[terrain.PlayerId];

            rows.Add(new WorldTerrainRowViewModel(
                new AssetSpriteKey.CityShield(player.Race, IsCapital: true) { ModId = definitions.ModId },
                WorldPlayerFormatter.FormatRaceName(definitions, texts, player),
                terrain.Percentage,
                terrain.PlayerId == viewPlayerId));
        }

        return new WorldTerrainViewModel(rows);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        hash.AddSequence(Rows);

        return hash.ToHashCode();
    }
}
