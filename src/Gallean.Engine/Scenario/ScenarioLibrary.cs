using System.Collections.Immutable;
using Gallean.Common;
using Gallean.Engine.Scenarios;

namespace Gallean.Engine;

public sealed class ScenarioLibrary(
    IRandomProvider random,
    string gameDataPath,
    IReadOnlyList<string> modDataPaths,
    ModId? modId)
{
    private readonly Lazy<CampaignDatabase> campaignDatabase = new(() => CampaignDatabaseLoader.Load(gameDataPath, modDataPaths, ConvertModId(modId)));
    private readonly Lazy<GlobalDatabase> globalDatabase = new(() => GlobalDatabaseLoader.Load(gameDataPath, modDataPaths, ConvertModId(modId)));
    private readonly Lazy<GlobalDatabaseIndex> globalDatabaseIndex = new(() => GlobalDatabaseLoader.LoadIndex(gameDataPath, modDataPaths, ConvertModId(modId)));
    private readonly Lazy<GlobalVariables> globalVariables = new(() => LoadGlobalVariables(gameDataPath, modDataPaths, modId));
    private readonly Lazy<IReadOnlyList<IReadOnlyList<Db.TextLeader>>> languageLeaderNames = new(() => LoadLanguageLeaderNames(gameDataPath, modDataPaths, modId));
    private readonly Lazy<ScenarioDatabaseIndex> scenarioDatabaseIndex = new(() => ScenarioDatabaseLoader.LoadIndex(gameDataPath, modDataPaths, ConvertModId(modId)));

    public static IReadOnlyList<ModInfo> LoadMods(string gameDataPath, IReadOnlyList<string> modDataPaths)
    {
        List<ModInfo> mods = [];

        foreach (Db.ModId modId in ModLoader.LoadModIds(gameDataPath, modDataPaths))
        {
            Db.ModManifest manifest = ModLoader.LoadManifest(gameDataPath, modDataPaths, modId);
            List<Language> languages = [.. manifest.Languages.Select(Language.FromCode)];
            ImmutableSortedDictionary<Language, string> description = ImmutableSortedDictionary<Language, string>.Empty;

            if (manifest.Description is not null)
            {
                description = manifest.Description.ToImmutableSortedDictionary(entry => Language.FromCode(entry.Key), entry => entry.Value);
            }

            mods.Add(new ModInfo(new ModId(modId.Value), manifest.Name, manifest.Version, manifest.Author, description, languages));
        }

        return mods;
    }

    public (IReadOnlyList<ScenarioCampaign> Campaigns, IGameTextProvider Texts, IGameDefinitionProvider Definitions, IUnitStatsProvider Stats) LoadCampaigns(Language language)
    {
        IReadOnlyList<ScenarioCampaign> campaigns = ScenarioLoader.EnumerateCampaigns(
            globalDatabaseIndex.Value,
            scenarioDatabaseIndex.Value,
            campaignDatabase.Value);
        IGameTextProvider texts = CreateCatalogTextProvider(scenarioDatabaseIndex.Value, language);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDatabase.Value, modId);
        IUnitStatsProvider stats = new UnitStatsProvider(definitions, globalVariables.Value, ScenarioDefinition.Empty);

        return (campaigns, texts, definitions, stats);
    }

    public (ScenarioCampaign Campaign, IGameTextProvider Texts) LoadCampaign(ScenarioLibraryFile file, Language language)
    {
        IReadOnlyList<ScenarioCampaign> campaigns = ScenarioLoader.EnumerateCampaigns(
            globalDatabaseIndex.Value,
            file.ScenarioDatabase,
            file.CampaignDatabase);
        IGameTextProvider texts = CreateCatalogTextProvider(file.ScenarioDatabase, language);
        ScenarioCampaign campaign = campaigns.Single();

        return (campaign, texts);
    }

    public ScenarioLibraryFile OpenScenarioFile(Stream stream)
    {
        ScenarioTextEncoding encoding = ScenarioFileLoader.DetectEncoding(stream);
        (ScenarioDatabase scenarioDatabase, CampaignDatabase fileCampaignDatabase) = CustomScenarioDatabaseLoader.LoadScenario(
            stream,
            encoding,
            campaignDatabase.Value);
        Db.ScenarioInfo info = scenarioDatabase.ScenarioInfos.Single();

        return new ScenarioLibraryFile(info.Name, scenarioDatabase, fileCampaignDatabase);
    }

    public ScenarioLibraryFile OpenCampaignFile(Stream stream)
    {
        ScenarioTextEncoding encoding = CampaignFileLoader.DetectEncoding(stream);
        CampaignFileContent content = CampaignFileLoader.Read(stream, encoding);
        (ScenarioDatabase scenarioDatabase, CampaignDatabase fileCampaignDatabase) = CustomScenarioDatabaseLoader.LoadCampaign(
            content,
            encoding,
            globalDatabaseIndex.Value,
            campaignDatabase.Value);
        CampaignFileHeader header = content.Header;

        return new ScenarioLibraryFile(header.Name, scenarioDatabase, fileCampaignDatabase);
    }

    public (GameSession Session, IGameTextProvider Texts) LoadScenario(
        ModId? scenarioModId,
        ScenarioId scenarioId,
        ScenarioLibraryFile? file,
        WorldState? worldState,
        Language language)
    {
        (ScenarioDatabase scenarioDatabase, CampaignDatabase scenarioCampaignDatabase) = LoadDatabases(scenarioModId, scenarioId, file);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDatabase.Value, modId);
        GlobalVariables globals = globalVariables.Value;
        Scenario scenario = ScenarioLoader.Load(
            globalDatabase.Value,
            scenarioDatabase,
            scenarioCampaignDatabase,
            scenarioId,
            definitions,
            globals);
        GameSession session = CreateSession(scenario, worldState ?? scenario.State, definitions, globals);
        IGameTextProvider texts = CreateScenarioTextProvider(scenarioDatabase, scenarioModId, scenarioId, language);

        return (session, texts);
    }

    public (GameSession Session, IGameTextProvider Texts) CreateScenario(
        ModId? scenarioModId,
        ScenarioId scenarioId,
        ScenarioLibraryFile? file,
        ScenarioConfiguration scenarioConfiguration,
        Language language)
    {
        (ScenarioDatabase scenarioDatabase, CampaignDatabase scenarioCampaignDatabase) = LoadDatabases(scenarioModId, scenarioId, file);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDatabase.Value, modId);
        GlobalVariables globals = globalVariables.Value;
        Scenario scenario = ScenarioLoader.Create(
            globalDatabase.Value,
            scenarioDatabase,
            scenarioCampaignDatabase,
            scenarioId,
            definitions,
            globals,
            scenarioConfiguration);
        GameSession session = CreateSession(scenario, scenario.State, definitions, globals);
        IGameTextProvider texts = CreateScenarioTextProvider(scenarioDatabase, scenarioModId, scenarioId, language);

        return (session, texts);
    }

    public IGameTextProvider LoadTexts(
        ModId? scenarioModId,
        ScenarioId scenarioId,
        ScenarioLibraryFile? file,
        Language language)
    {
        (ScenarioDatabase scenarioDatabase, _) = LoadDatabases(scenarioModId, scenarioId, file);

        return CreateScenarioTextProvider(scenarioDatabase, scenarioModId, scenarioId, language);
    }

    private static GlobalVariables LoadGlobalVariables(string gameDataPath, IReadOnlyList<string> modDataPaths, ModId? modId)
    {
        Db.Globals globals = GlobalsLoader.Load(gameDataPath, modDataPaths, ConvertModId(modId));

        return GlobalVariablesLoader.Load(globals);
    }

    private static IReadOnlyList<IReadOnlyList<Db.TextLeader>> LoadLanguageLeaderNames(
        string gameDataPath,
        IReadOnlyList<string> modDataPaths,
        ModId? modId)
    {
        List<string> languageCodes = [.. Enum.GetValues<Language>().Select(language => language.Code)];

        return LanguageDatabaseLoader.LoadTextLeaders(gameDataPath, modDataPaths, ConvertModId(modId), languageCodes);
    }

    private static Db.ModId? ConvertModId(ModId? modId)
    {
        if (modId is not null)
        {
            return new Db.ModId(modId.Value.Value);
        }
        else
        {
            return null;
        }
    }

    private GameSession CreateSession(
        Scenario scenario,
        WorldState state,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        UnitStatsProvider unitStats = new(definitions, globals, scenario.Provider.Definition);
        EngineContext engineContext = new(random, definitions, unitStats, scenario.Provider, globals);

        return new GameSession(engineContext, state);
    }

    private (ScenarioDatabase ScenarioDatabase, CampaignDatabase CampaignDatabase) LoadDatabases(
        ModId? scenarioModId,
        ScenarioId scenarioId,
        ScenarioLibraryFile? file)
    {
        if (file is not null)
        {
            return (file.ScenarioDatabase, file.CampaignDatabase);
        }
        else
        {
            ScenarioDatabase scenarioDatabase = ScenarioDatabaseLoader.Load(gameDataPath, modDataPaths, ConvertModId(scenarioModId), scenarioId.Value);
            CampaignDatabase scenarioCampaignDatabase = CampaignDatabaseLoader.Load(gameDataPath, modDataPaths, ConvertModId(scenarioModId));

            return (scenarioDatabase, scenarioCampaignDatabase);
        }
    }

    private IGameTextProvider CreateCatalogTextProvider(IScenarioDatabaseIndex scenarioDatabase, Language language)
    {
        LanguageDatabase languageDatabase = LanguageDatabaseLoader.LoadIndex(gameDataPath, modDataPaths, ConvertModId(modId), language.Code);

        return GameTextProvider.CreateCatalog(globalDatabaseIndex.Value, scenarioDatabase, languageDatabase);
    }

    private IGameTextProvider CreateScenarioTextProvider(
        ScenarioDatabase scenarioDatabase,
        ModId? scenarioModId,
        ScenarioId scenarioId,
        Language language)
    {
        LanguageDatabase languageDatabase = LanguageDatabaseLoader.Load(
            gameDataPath,
            modDataPaths,
            ConvertModId(modId),
            ConvertModId(scenarioModId),
            language.Code,
            scenarioId.Value);
        IReadOnlyList<Db.TextScenario> leaderNameTexts = TranslateLeaderNames(scenarioDatabase, languageDatabase);
        LanguageDatabase scenarioLanguageDatabase = languageDatabase with { TextScenarios = [.. leaderNameTexts, .. languageDatabase.TextScenarios] };

        return GameTextProvider.CreateScenario(globalDatabase.Value, scenarioDatabase, scenarioLanguageDatabase);
    }

    private IReadOnlyList<Db.TextScenario> TranslateLeaderNames(ScenarioDatabase scenarioDatabase, LanguageDatabase languageDatabase)
    {
        Dictionary<string, string> translations = LoadLeaderNameTranslations(languageDatabase);
        List<Db.TextScenario> result = [];

        foreach (Db.TextScenario text in scenarioDatabase.TextScenarios.Where(text => text.IdString == Db.TextScenario.NameTextId))
        {
            string? name = ScenarioTextNormalizer.Normalize(text.Text);

            if (name is not null && translations.TryGetValue(name, out string? translation))
            {
                result.Add(text with { Text = translation });
            }
        }

        return result;
    }

    private Dictionary<string, string> LoadLeaderNameTranslations(LanguageDatabase languageDatabase)
    {
        IReadOnlyList<Db.TextLeader> defaultLeaderNames = globalDatabase.Value.TextLeaders;
        IReadOnlyList<Db.TextLeader> translatedLeaderNames = languageDatabase.TextLeaders.Count > 0 ? languageDatabase.TextLeaders : defaultLeaderNames;
        List<IReadOnlyList<Db.TextLeader>> leaderNameLists = [defaultLeaderNames, .. languageLeaderNames.Value];
        Dictionary<string, string> result = [];

        foreach (IReadOnlyList<Db.TextLeader> leaderNames in leaderNameLists)
        {
            foreach ((Db.TextLeader leaderName, Db.TextLeader translatedLeaderName) in leaderNames.Zip(translatedLeaderNames))
            {
                result.TryAdd(leaderName.Text, translatedLeaderName.Text);
            }
        }

        return result;
    }
}
