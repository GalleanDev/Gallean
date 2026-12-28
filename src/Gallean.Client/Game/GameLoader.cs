using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;
using Gallean.Entities.GameData;

namespace Gallean.Client;

internal sealed class GameLoader(
    IRandomProvider random,
    string gameDataPath,
    IReadOnlyList<string> modDataPaths,
    ModInfo? mod)
{
    public const string TutorialScenarioId = "S253SC0000";

    private readonly ScenarioLibrary library = new(random, gameDataPath, modDataPaths, mod?.Id);

    public ModInfo? Mod => mod;

    public static IReadOnlyList<GameLoader> LoadDefault(IRandomProvider random, ILog log)
    {
        return Load(
            random,
            GameDataCommon.Path,
            [Path.Combine(AppContext.BaseDirectory, "Mods"), AppContext.BaseDirectory, AppDirectories.Mods],
            log);
    }

    public static IReadOnlyList<GameLoader> Load(
        IRandomProvider random,
        string gameDataPath,
        IReadOnlyList<string> modDirectories,
        ILog log)
    {
        List<GameLoader> gameLoaders = [new(random, gameDataPath, modDataPaths: [], mod: null)];
        HashSet<ModId> modIds = [];

        foreach (string modDirectory in modDirectories)
        {
            List<string> modDataPaths = SelectModDataPaths(modDirectory, gameDataPath, log);

            foreach (ModInfo mod in ScenarioLibrary.LoadMods(gameDataPath, modDataPaths))
            {
                if (modIds.Add(mod.Id))
                {
                    gameLoaders.Add(new GameLoader(random, gameDataPath, modDataPaths, mod));
                }
            }
        }

        gameLoaders.Sort(CompareGameLoaders);

        return gameLoaders;
    }

    private static int CompareGameLoaders(GameLoader left, GameLoader right)
    {
        return string.CompareOrdinal(left.Mod?.Id.Value, right.Mod?.Id.Value);
    }

    private static List<string> SelectModDataPaths(string directory, string gameDataPath, ILog log)
    {
        List<string> paths = [];

        foreach (string path in EnumerateModDataPaths(directory))
        {
            if (path != gameDataPath && IsValidModData(path, log))
            {
                paths.Add(path);
            }
        }

        return paths;
    }

    private static List<string> EnumerateModDataPaths(string directory)
    {
        List<string> paths = [];

        if (Directory.Exists(directory))
        {
            paths.AddRange(Directory.EnumerateFiles(directory, "*.galleandata"));
            paths.Sort(CompareModDataPaths);
        }

        return paths;
    }

    private static int CompareModDataPaths(string left, string right)
    {
        return string.CompareOrdinal(Path.GetFileNameWithoutExtension(left), Path.GetFileNameWithoutExtension(right));
    }

    private static bool IsValidModData(string path, ILog log)
    {
        try
        {
            IReadOnlyList<ModInfo> mods = ScenarioLibrary.LoadMods(path, modDataPaths: []);

            if (mods.Count > 0)
            {
                return true;
            }
            else
            {
                log.Write($"Skipped the mod file '{path}'. It has no mods.");

                return false;
            }
        }
        catch (Exception ex)
        {
            log.Error($"Skipped the mod file '{path}'.", ex);

            return false;
        }
    }

    public (IReadOnlyList<GameCampaign> Campaigns, IGameTextProvider Texts, IGameDefinitionProvider Definitions, IUnitStatsProvider Stats) LoadCampaigns(Language language)
    {
        (IReadOnlyList<ScenarioCampaign> campaigns, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = library.LoadCampaigns(language);

        List<GameCampaign> result = [];

        foreach (ScenarioCampaign campaign in campaigns)
        {
            List<GameScenario> scenarios = [];

            foreach (ScenarioMetadata scenario in campaign.Scenarios)
            {
                scenarios.Add(CreateScenario(customScenarioId: null, campaign, scenario, texts));
            }

            result.Add(new GameCampaign(
                CustomScenarioId: null,
                campaign.Id.Value,
                texts.GetGlobalText(campaign.NameTextId).Text,
                campaign.PlayRace,
                campaign.IsSkirmish,
                scenarios));
        }

        return (result, texts, definitions, stats);
    }

    public GameScenario LoadCustomScenario(CustomScenarioFile customScenario, Language language)
    {
        using MemoryStream stream = new(customScenario.Data, writable: false);

        ScenarioLibraryFile file = library.OpenScenarioFile(stream);
        (ScenarioCampaign campaign, IGameTextProvider texts) = library.LoadCampaign(file, language);
        ScenarioMetadata scenario = campaign.Scenarios.Single();

        return CreateScenario(customScenario.Id, campaign, scenario, texts);
    }

    public GameCampaign LoadCustomCampaign(CustomScenarioFile customScenario, Language language)
    {
        using MemoryStream stream = new(customScenario.Data, writable: false);

        ScenarioLibraryFile file = library.OpenCampaignFile(stream);
        (ScenarioCampaign campaign, IGameTextProvider texts) = library.LoadCampaign(file, language);

        List<GameScenario> scenarios = [];

        foreach (ScenarioMetadata scenario in campaign.Scenarios)
        {
            scenarios.Add(CreateScenario(customScenario.Id, campaign, scenario, texts));
        }

        return new GameCampaign(customScenario.Id, campaign.Id.Value, file.Name, campaign.PlayRace, campaign.IsSkirmish, scenarios);
    }

    private GameScenario CreateScenario(
        CustomScenarioId? customScenarioId,
        ScenarioCampaign campaign,
        ScenarioMetadata scenario,
        IGameTextProvider texts)
    {
        return new GameScenario(
            mod?.Id,
            customScenarioId,
            scenario.Id.Value,
            texts.GetScenarioText(scenario.InfoTexts.Name),
            GetOptionalText(texts, scenario.InfoTexts.Description),
            texts.GetScenarioText(scenario.InfoTexts.Objective),
            scenario.SuggestedLevel,
            scenario.MapSize,
            scenario.CityCount,
            GetOptionalText(texts, scenario.InfoTexts.Creator),
            campaign.IsSkirmish,
            campaign.CanImportLeader,
            scenario.PlayableRaces,
            scenario.EmptyCapitalRaces);
    }

    private static string? GetOptionalText(IGameTextProvider texts, ScenarioTextId? id)
    {
        if (id is not null)
        {
            return texts.GetScenarioText(id.Value);
        }
        else
        {
            return null;
        }
    }

    public (GameSession Session, IGameTextProvider Texts) LoadScenario(
        ModId? scenarioModId,
        string scenarioId,
        CustomScenarioFile? customScenario,
        WorldState? worldState,
        Language language)
    {
        ScenarioLibraryFile? file = OpenFile(customScenario);

        return library.LoadScenario(scenarioModId, new ScenarioId(scenarioId), file, worldState, language);
    }

    public (GameSession Session, IGameTextProvider Texts) CreateScenario(
        ModId? scenarioModId,
        string scenarioId,
        CustomScenarioFile? customScenario,
        ScenarioConfiguration configuration,
        Language language)
    {
        ScenarioLibraryFile? file = OpenFile(customScenario);

        return library.CreateScenario(scenarioModId, new ScenarioId(scenarioId), file, configuration, language);
    }

    public IGameTextProvider LoadTexts(
        ModId? scenarioModId,
        string scenarioId,
        CustomScenarioFile? customScenario,
        Language language)
    {
        ScenarioLibraryFile? file = OpenFile(customScenario);

        return library.LoadTexts(scenarioModId, new ScenarioId(scenarioId), file, language);
    }

    private ScenarioLibraryFile? OpenFile(CustomScenarioFile? customScenario)
    {
        if (customScenario is not null)
        {
            using MemoryStream stream = new(customScenario.Data, writable: false);

            return customScenario.Type switch
            {
                CustomScenarioType.Scenario => library.OpenScenarioFile(stream),
                CustomScenarioType.Campaign => library.OpenCampaignFile(stream)
            };
        }
        else
        {
            return null;
        }
    }
}
