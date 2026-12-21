using Gallean.Engine;

namespace Gallean.Client;

internal sealed record WorldStackInfoViewModel(
    AssetSpriteKey.UnitEventPortrait LeaderPortraitKey,
    string LeaderName,
    string RaceName,
    IReadOnlyList<TextSpans> Lines,
    string? Note,
    WorldUnitGroupInfoGridViewModel Grid) : WorldPositionInfoViewModel
{
    public static WorldStackInfoViewModel Create(
        WorldState world,
        WorldPlayerId viewPlayerId,
        WorldStack stack,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(definitions);
        AssetSpriteKey.UnitEventPortrait portraitKey = new(ScenarioEventPortraitId.Unit(leader.DefinitionId)) { ModId = definitions.ModId };
        string leaderName = UnitNameResolver.Resolve(leader, definitions, texts);
        WorldPlayer owner = world.Players[stack.OwnerId];
        string raceName = WorldPlayerFormatter.FormatRaceName(definitions, texts, owner);

        if (WorldVisibility.KnowsPlayerContents(world, viewPlayerId, stack.OwnerId))
        {
            TextSpans line;
            if (owner.Race == WorldRace.Neutral)
            {
                line = TrSpans("Experience for victory: {0:*}", GetExperienceKilled(stack, stats));
            }
            else
            {
                line = TrSpans("Battles won: {0:*}", stack.BattlesWon);
            }

            return new WorldStackInfoViewModel(
                portraitKey,
                leaderName,
                raceName,
                [line],
                Note: null,
                WorldUnitGroupInfoGridViewModel.Create(stack.Units, isFacingLeft: false, owner, definitions, texts, stats));
        }
        else
        {
            return new WorldStackInfoViewModel(
                portraitKey,
                leaderName,
                raceName,
                [],
                Tr("A thief must spy on this race to gain information about it."),
                WorldUnitGroupInfoGridViewModel.Empty);
        }
    }

    private static int GetExperienceKilled(WorldStack stack, IUnitStatsProvider stats)
    {
        int experience = 0;

        foreach ((WorldUnit unit, GridPosition _) in stack.Units.GetUnits())
        {
            if (unit.IsAlive)
            {
                UnitStats unitStats = stats.GetWorldUnitStats(unit);

                experience += unitStats.ExperienceKilled;
            }
        }

        return experience;
    }
}
