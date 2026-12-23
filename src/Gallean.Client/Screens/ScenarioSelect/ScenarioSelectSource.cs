using Gallean.Engine;

namespace Gallean.Client;

internal sealed record ScenarioSelectSource(
    ModInfo? Mod,
    IGameTextProvider Texts,
    IGameDefinitionProvider Definitions,
    IUnitStatsProvider Stats,
    IReadOnlyList<GameCampaign> Campaigns,
    IReadOnlyList<GameScenario> CustomScenarios);
