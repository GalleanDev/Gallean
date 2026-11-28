using Gallean.Engine.Contracts;

namespace GameContent;

internal sealed class GameDatabase(GlobalDatabase globalDatabase, CampaignDatabase campaignDatabase)
{
    public IReadOnlyDictionary<UnitDefinitionId, UnitDefinitionId> BaseUnits { get; } = BuildBaseUnits(globalDatabase);
    public IReadOnlyDictionary<ScenarioId, string> VictoryMusic { get; } = BuildVictoryMusic(campaignDatabase);
    public IReadOnlyDictionary<ScenarioId, string> BriefingVideos { get; } = BuildBriefingVideos(campaignDatabase);
    public IReadOnlyDictionary<ScenarioId, string> VictoryVideos { get; } = BuildVictoryVideos(campaignDatabase);
    public IReadOnlyDictionary<ScenarioId, string> ConclusionVideos { get; } = BuildConclusionVideos(campaignDatabase);

    private static IReadOnlyDictionary<UnitDefinitionId, UnitDefinitionId> BuildBaseUnits(GlobalDatabase globalDatabase)
    {
        Dictionary<UnitDefinitionId, UnitDefinitionId> map = new();

        foreach (Db.Unit unit in globalDatabase.Units.Values)
        {
            if (unit.BaseUnit is { } baseUnit && !baseUnit.Equals(unit.UnitId))
            {
                map[new UnitDefinitionId(unit.UnitId.Value)] = new UnitDefinitionId(baseUnit.Value);
            }
        }

        return map;
    }

    private static IReadOnlyDictionary<ScenarioId, string> BuildVictoryMusic(CampaignDatabase campaignDatabase)
    {
        Dictionary<ScenarioId, string> map = new();

        foreach (Db.CampaignScenario scenario in campaignDatabase.CampaignScenarios)
        {
            map[new ScenarioId(scenario.ScenarioId.Value)] = scenario.WinAudio;
        }

        return map;
    }

    private static IReadOnlyDictionary<ScenarioId, string> BuildBriefingVideos(CampaignDatabase campaignDatabase)
    {
        Dictionary<ScenarioId, string> map = new();

        foreach (Db.CampaignScenario scenario in campaignDatabase.CampaignScenarios)
        {
            map[new ScenarioId(scenario.ScenarioId.Value)] = scenario.BriefingVideo;
        }

        return map;
    }

    private static IReadOnlyDictionary<ScenarioId, string> BuildVictoryVideos(CampaignDatabase campaignDatabase)
    {
        Dictionary<ScenarioId, string> map = new();

        foreach (Db.CampaignScenario scenario in campaignDatabase.CampaignScenarios)
        {
            map[new ScenarioId(scenario.ScenarioId.Value)] = scenario.WinVideo;
        }

        return map;
    }

    private static IReadOnlyDictionary<ScenarioId, string> BuildConclusionVideos(CampaignDatabase campaignDatabase)
    {
        Dictionary<ScenarioId, string> map = new();

        foreach (Db.Campaign campaign in campaignDatabase.Campaigns.Values)
        {
            if (campaign.Conclusion is not null)
            {
                Db.CampaignScenario last = campaignDatabase.CampaignScenariosByCampaignId[campaign.CampaignId]
                    .Where(scenario => scenario.ScenarioNumber is not null)
                    .OrderBy(scenario => scenario.ScenarioNumber)
                    .Last();

                map[new ScenarioId(last.ScenarioId.Value)] = campaign.Conclusion;
            }
        }

        return map;
    }
}
