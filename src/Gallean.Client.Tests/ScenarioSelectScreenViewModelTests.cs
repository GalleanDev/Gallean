using System.Collections.Immutable;
using System.IO.Compression;
using System.Text;
using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class ScenarioSelectScreenViewModelTests
{
    private static IReadOnlyList<string> FormatPlayers(WorldState state)
    {
        List<string> rows = [];

        foreach (WorldPlayer player in state.Players.Values)
        {
            string control = "ai";

            if (!player.IsAi)
            {
                control = "human";
            }

            rows.Add($"{player.Id} {player.Race} {player.LordId} {control}");
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatRaces(IReadOnlyList<RaceSelectItemViewModel> races)
    {
        List<string> rows = [];

        foreach (RaceSelectItemViewModel race in races)
        {
            rows.Add($"{race.Race} {race.Name} {race.PlayerType}");
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatCustomScenarios(IReadOnlyList<ScenarioSelectItemViewModel> scenarios)
    {
        List<string> rows = [];

        foreach (ScenarioSelectItemViewModel item in scenarios)
        {
            if (item.Scenario.CustomScenarioId is not null)
            {
                rows.Add($"{item.Scenario.Name} | {item.Scenario.Id} | {item.Scenario.Creator} | {item.Scenario.CustomScenarioId}");
            }
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatScenarios(IReadOnlyList<ScenarioSelectItemViewModel> scenarios)
    {
        List<string> rows = [];

        foreach (ScenarioSelectItemViewModel item in scenarios)
        {
            if (item.Source.Mod is not null)
            {
                rows.Add($"{item.Scenario.Id}#{item.Source.Mod.Id}");
            }
            else
            {
                rows.Add(item.Scenario.Id);
            }
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatMods(IReadOnlyList<ScenarioModViewModel> mods)
    {
        List<string> rows = [];

        foreach (ScenarioModViewModel mod in mods)
        {
            rows.Add(mod.Name);
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatModTags(IReadOnlyList<ScenarioSelectItemViewModel> scenarios)
    {
        List<string> rows = [];

        foreach (ScenarioSelectItemViewModel item in scenarios)
        {
            if (item.ModTag is not null)
            {
                rows.Add($"{item.Scenario.Id} {item.ModTag.Name} {item.ModTag.Color}");
            }
        }

        return rows;
    }

    [Test]
    public async Task ScenariosTest()
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(viewModel.Scenarios.Select(scenario => scenario.Scenario.Id), Is.EqualTo([
            "S200SC0000",
            "S201SC0000",
            "S202SC0000",
            "S203SC0000",
            "S204SC0000",
            "S205SC0000",
            "S206SC0000",
            "S207SC0000",
            "S208SC0000",
            "S209SC0000",
            "S210SC0000",
            "S211SC0000",
            "S212SC0000",
            "S213SC0000",
            "S214SC0000",
            "S215SC0000",
            "S216SC0000",
            "S217SC0000",
            "S218SC0000",
            "S219SC0000",
            "S220SC0000",
            "S221SC0000",
            "S222SC0000",
            "S223SC0000",
            "S224SC0000",
            "S225SC0000",
            "S226SC0000",
            "S227SC0000",
            "S228SC0000",
            "S229SC0000",
            "S230SC0000",
            "S231SC0000",
            "S232SC0000",
            "S233SC0000",
            "S234SC0000",
            "S235SC0000",
            "S236SC0000",
            "S237SC0000",
            "S238SC0000",
            "S239SC0000",
            "S240SC0000",
            "S241SC0000",
            "S242SC0000",
            "S243SC0000",
            "S244SC0000",
            "S245SC0000",
            "S246SC0000",
            "S247SC0000",
            "S248SC0000",
            "S249SC0000",
            "S250SC0000",
            "S251SC0000",
            "S252SC0000",
            "S253SC0000",
            "S254SC0000",
            "S255SC0000",
            "S256SC0000",
            "S257SC0000",
            "S258SC0000",
            "S259SC0000"
        ]));
        Assert.That(viewModel.SelectedScenario, Is.EqualTo(viewModel.Scenarios[0]));
        Assert.That(viewModel.SelectedScenarioName, Is.EqualTo("5th Column"));
        Assert.That(
            viewModel.SelectedScenarioDescription,
            Is.EqualTo("The Fifth Column is the tower home of the inspirational leader who claims to hear the words of Gallean. The Elven faction devoted to Gallean do not get along with anyone including the Elven Alliance. This small realm is the GFC's home."));
        Assert.That(viewModel.SelectedScenarioObjective, Is.EqualTo("Elven Alliance is to capture both Rotturdamn and Gromdam.\nUndead Hordes are to capture both Silveria and Ellysium."));
        Assert.That(viewModel.SelectedScenarioLevel, Is.EqualTo("5"));
        Assert.That(viewModel.SelectedScenarioMapSize, Is.EqualTo("48 × 48"));
        Assert.That(viewModel.SelectedScenarioCityCount, Is.EqualTo("4"));
        Assert.That(viewModel.SelectedScenarioRaces, Is.EqualTo("Undead Hordes, Elven Alliance"));
        Assert.That(viewModel.SelectedScenarioCreator, Is.EqualTo("Emanuel Wall"));
    }

    [Test]
    public async Task StartGameTest()
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel scenarioSelect = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        scenarioSelect.SelectedScenario = scenarioSelect.Scenarios[1];
        scenarioSelect.StartCommand.Execute(null);

        RaceSelectScreenViewModel raceSelect = Assert.IsOfType<RaceSelectScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(FormatRaces(raceSelect.Races), Is.EqualTo([
            "Human Empire Human",
            "Dwarf Mountain Clans Computer",
            "Heretic Legions of the Damned Computer",
            "Elf Elven Alliance Computer"
        ]));

        raceSelect.Races[0].PlayerType = PlayerType.Computer;
        raceSelect.Races[2].PlayerType = PlayerType.Human;
        raceSelect.NextCommand.Execute(null);

        ScenarioConfigurationScreenViewModel scenarioConfiguration = Assert.IsOfType<ScenarioConfigurationScreenViewModel>(gameViewModel.TopScreen);

        scenarioConfiguration.SelectedLordCategory = LordCategory.Guildmaster;
        await gameViewModel.StartGameCommand.ExecuteAsync(scenarioConfiguration.GameConfiguration);

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        await briefing.ContinueCommand.ExecuteAsync(null);

        WorldScreenViewModel world = Assert.IsOfType<WorldScreenViewModel>(gameViewModel.RootScreen);
        GameSnapshot snapshot = world.GameModel.Snapshot;

        Assert.That(world.GameModel.ScenarioId, Is.EqualTo("S201SC0000"));
        Assert.That(FormatPlayers(snapshot.WorldState), Is.EqualTo([
            "1 Neutral G000LR0013 ai",
            "2 Human G000LR0001 ai",
            "3 Dwarf G000LR0004 ai",
            "4 Heretic g000LR0008 human",
            "5 Elf G000LR0016 ai"
        ]));
        Assert.That(snapshot.ViewPlayerId, Is.EqualTo(new WorldPlayerId(4)));
        Assert.That(scenarioSelect.IsOpen, Is.False);
        Assert.That(raceSelect.IsOpen, Is.False);
        Assert.That(scenarioConfiguration.IsOpen, Is.False);
    }

    [Test]
    public async Task CustomScenariosTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));

        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(
            modId: null, CustomScenarioType.Scenario,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"))));
        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(modId: null, CustomScenarioType.Scenario, "NOTASCENARIOFILE"u8.ToArray()));

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809"
        ]));
    }

    [Test]
    public async Task ImportTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(viewModel.CanDelete, Is.False);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Crossing.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg")))
        ]);

        ScenarioSelectItemViewModel selected = Assert.NotNull(viewModel.SelectedScenario);

        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809"
        ]));
        Assert.That(FormatCustomScenarios([selected]), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809"
        ]));
        Assert.That(viewModel.CanDelete, Is.True);
        Assert.That(gameViewModel.Screens, Is.EqualTo([viewModel]));
        Assert.That(sb.GetTree(), Is.EquivalentTo([
            "scenarios/",
            "scenarios/88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809.sg"
        ]));
    }

    [Test]
    public async Task ImportTwiceTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Crossing.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"))),
            new("Copy.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg")))
        ]);

        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809"
        ]));
    }

    [Test]
    public async Task ImportInvalidTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([new("Broken.sg", "NOTASCENARIOFILE"u8.ToArray())]);

        ErrorScreenViewModel error = Assert.IsOfType<ErrorScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(error.Message, Is.EqualTo("Failed to import Broken.sg.\nUnknown scenario file signature 'NOTASCENAR'."));
        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.Empty);
        Assert.That(sb.GetTree(), Is.Empty);
    }

    [Test]
    public async Task ImportManyInvalidTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Siege.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterSiege.sg"))),
            new("Broken.sg", "NOTASCENARIOFILE"u8.ToArray()),
            new("Greywater Crossing.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg")))
        ]);

        ErrorScreenViewModel error = Assert.IsOfType<ErrorScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(error.Message, Is.EqualTo("Failed to import Broken.sg.\nUnknown scenario file signature 'NOTASCENAR'."));
        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { viewModel, error }));
        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Siege | S900SC0000 | Gallean Contributors | 62c125338968a72c95bad755ad99c4b236435f407624434838f413764ca26eee"
        ]));
        Assert.That(sb.GetTree(), Is.EquivalentTo([
            "scenarios/",
            "scenarios/62c125338968a72c95bad755ad99c4b236435f407624434838f413764ca26eee.sg"
        ]));
    }

    [Test]
    public async Task DeleteTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));

        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(
            modId: null, CustomScenarioType.Scenario,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"))));

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(viewModel.DeleteCommand.CanExecute(null), Is.False);

        viewModel.SelectedScenario = viewModel.Scenarios.First(scenario => scenario.Scenario.CustomScenarioId is not null);
        viewModel.DeleteCommand.Execute(null);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.Empty);
        Assert.That(viewModel.SelectedScenario, Is.SameAs(viewModel.Scenarios[0]));
        Assert.That(gameViewModel.Screens, Is.EqualTo([viewModel]));
        Assert.That(sb.GetTree(), Is.EqualTo(["scenarios/"]));
    }

    [Test]
    public async Task ModsTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/alliance/Scens");
        sb.WriteTextFile("Data/Mods/alliance/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S200SC0000","INFO_ID":"S200IF0000","CUR_TURN":0,"MAP_SEED":20955203,"MAP_SIZE":48,"QTY_CITIES":4,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":10,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":1,"PLAYER_3":5,"PLAYER_4":99,"PLAYER_5":99,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"5th Column","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":5,"O":false}]}""");
        sb.CreateDirectory("Data/Mods/renegades/Scens");
        sb.WriteTextFile("Data/Mods/renegades/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S201SC0000","INFO_ID":"S201IF0000","CUR_TURN":0,"MAP_SEED":20655586,"MAP_SIZE":120,"QTY_CITIES":21,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":40,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":3,"PLAYER_4":2,"PLAYER_5":5,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"A Pact With The Devil ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":10,"O":false},{"NO_SCEN":"S202SC0000","INFO_ID":"S202IF0000","CUR_TURN":0,"MAP_SEED":5765462,"MAP_SIZE":48,"QTY_CITIES":5,"CREATOR":"E Protopapas","SOURCE_M":true,"DIFFGAME":0,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":99,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":2,"PLAYER_4":99,"PLAYER_5":99,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"A Return To Simpler Times","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":1,"O":false}]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader allianceGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("alliance"), "Alliance", "0.9", "Emanuel Wall", ImmutableSortedDictionary<Language, string>.Empty, [Language.English, Language.Polish]));
        GameLoader renegadesGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, allianceGameLoader, renegadesGameLoader])
            .WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios")))
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(FormatScenarios(viewModel.Scenarios), Is.EqualTo([
            "S200SC0000",
            "S200SC0000#alliance",
            "S201SC0000",
            "S201SC0000#renegades",
            "S202SC0000",
            "S202SC0000#renegades",
            "S203SC0000",
            "S204SC0000",
            "S205SC0000",
            "S206SC0000",
            "S207SC0000",
            "S208SC0000",
            "S209SC0000",
            "S210SC0000",
            "S211SC0000",
            "S212SC0000",
            "S213SC0000",
            "S214SC0000",
            "S215SC0000",
            "S216SC0000",
            "S217SC0000",
            "S218SC0000",
            "S219SC0000",
            "S220SC0000",
            "S221SC0000",
            "S222SC0000",
            "S223SC0000",
            "S224SC0000",
            "S225SC0000",
            "S226SC0000",
            "S227SC0000",
            "S228SC0000",
            "S229SC0000",
            "S230SC0000",
            "S231SC0000",
            "S232SC0000",
            "S233SC0000",
            "S234SC0000",
            "S235SC0000",
            "S236SC0000",
            "S237SC0000",
            "S238SC0000",
            "S239SC0000",
            "S240SC0000",
            "S241SC0000",
            "S242SC0000",
            "S243SC0000",
            "S244SC0000",
            "S245SC0000",
            "S246SC0000",
            "S247SC0000",
            "S248SC0000",
            "S249SC0000",
            "S250SC0000",
            "S251SC0000",
            "S252SC0000",
            "S253SC0000",
            "S254SC0000",
            "S255SC0000",
            "S256SC0000",
            "S257SC0000",
            "S258SC0000",
            "S259SC0000"
        ]));
        Assert.That(FormatModTags(viewModel.Scenarios), Is.EqualTo([
            "S200SC0000 Alliance #ff8ab0ec",
            "S201SC0000 Renegades #ffeca460",
            "S202SC0000 Renegades #ffeca460"
        ]));
        Assert.That(gameViewModel.Screens, Is.EqualTo([viewModel]));
    }

    [Test]
    public async Task StartGameModTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Scens");
        sb.WriteTextFile("Data/Mods/renegades/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S201SC0000","INFO_ID":"S201IF0000","CUR_TURN":0,"MAP_SEED":20655586,"MAP_SIZE":120,"QTY_CITIES":21,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":40,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":3,"PLAYER_4":2,"PLAYER_5":5,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"A Pact With The Devil ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":10,"O":false}]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .WithMod(new ModId("renegades"))
            .Build();
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios")))
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel scenarioSelect = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        scenarioSelect.SelectedScenario = scenarioSelect.Scenarios.First(scenario => scenario.Source.Mod is not null);
        scenarioSelect.StartCommand.Execute(null);

        RaceSelectScreenViewModel raceSelect = Assert.IsOfType<RaceSelectScreenViewModel>(gameViewModel.TopScreen);

        raceSelect.NextCommand.Execute(null);

        ScenarioConfigurationScreenViewModel scenarioConfiguration = Assert.IsOfType<ScenarioConfigurationScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(scenarioSelect.SelectedScenarioName, Is.EqualTo("A Pact With The Devil"));
        Assert.That(scenarioSelect.SelectedScenarioRaces, Is.EqualTo("Empire, Mountain Clans, Legions of the Damned, Elven Alliance"));
        Assert.That(scenarioConfiguration.GameConfiguration.ScenarioId, Is.EqualTo("S201SC0000"));
        Assert.That(scenarioConfiguration.GameConfiguration.ModId, Is.EqualTo(new ModId("renegades")));
        Assert.That(FormatMods(scenarioConfiguration.Mods), Is.EqualTo(["Renegades"]));
        Assert.That(scenarioConfiguration.CanSelectMod, Is.False);
        Assert.That(scenarioConfiguration.SelectedModNote, Is.Null);
    }

    [Test]
    public async Task ImportModTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));

        string landmarks = File.ReadAllText(sb.GetPath("Data/Globals/GLmark.json"));

        sb.WriteTextFile("Data/Globals/GLmark.json", landmarks.Replace("g000mg0004", "g001mg0004"));
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.WriteTextFile("Data/Mods/renegades/Globals/GLmark.json", landmarks);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(customScenarioStore)
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Crossing.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg")))
        ]);

        ScenarioSelectItemViewModel selected = Assert.NotNull(viewModel.SelectedScenario);

        Assert.That(FormatScenarios([selected]), Is.EqualTo(["S900SC0000#renegades"]));
        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809"
        ]));
        Assert.That(gameViewModel.Screens, Is.EqualTo([viewModel]));
        Assert.That(File.Exists(sb.GetPath("scenarios/88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809#renegades.sg")), Is.True);
    }

    [Test]
    public async Task ImportOriginalGameTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(customScenarioStore)
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Crossing.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg")))
        ]);

        ScenarioSelectItemViewModel selected = Assert.NotNull(viewModel.SelectedScenario);

        Assert.That(FormatScenarios([selected]), Is.EqualTo(["S900SC0000"]));
        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809"
        ]));
        Assert.That(gameViewModel.Screens, Is.EqualTo([viewModel]));
        Assert.That(File.Exists(sb.GetPath("scenarios/88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809.sg")), Is.True);
    }

    [Test]
    public async Task ImportMissingModTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));

        string landmarks = File.ReadAllText(sb.GetPath("Data/Globals/GLmark.json"));

        sb.WriteTextFile("Data/Globals/GLmark.json", landmarks.Replace("g000mg0004", "g001mg0004"));
        sb.CreateDirectory("Data/Mods/renegades");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(customScenarioStore)
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Crossing.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg")))
        ]);

        ErrorScreenViewModel error = Assert.IsOfType<ErrorScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(error.Message, Is.EqualTo("Failed to import Greywater Crossing.sg.\nThis quest uses objects that are neither in the base game nor in an installed mod (G000MG0004)."));
        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.Empty);
        Assert.That(Directory.Exists(sb.GetPath("scenarios")), Is.False);
    }

    [Test]
    public async Task DeleteModTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));

        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(
            modId: null, CustomScenarioType.Scenario,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"))));
        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(
            new ModId("renegades"), CustomScenarioType.Scenario,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"))));

        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(customScenarioStore)
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        viewModel.SelectedScenario = viewModel.Scenarios.First(scenario => scenario.Scenario.CustomScenarioId is not null && scenario.Source.Mod is not null);
        viewModel.DeleteCommand.Execute(null);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809"
        ]));
        Assert.That(File.Exists(sb.GetPath("scenarios/88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809.sg")), Is.True);
        Assert.That(File.Exists(sb.GetPath("scenarios/88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809#renegades.sg")), Is.False);
    }

    [Test]
    public void SinglePlayableRaceTest()
    {
        GameScenario scenario = new(
            ModId: null,
            CustomScenarioId: null,
            "S217SC0000",
            "Fardale's Web",
            Description: null,
            Objective: null,
            SuggestedLevel: 1,
            MapSize: 48,
            CityCount: 4,
            Creator: null,
            IsSkirmish: true,
            CanImportLeader: true,
            [
                new ScenarioRace(WorldRace.Elf, new GlobalTextId("X000TG0013"))
            ],
            EmptyCapitalRaces: []);
        (_, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ScenarioSelectScreenViewModel scenarioSelect = new(gameViewModel, NullAssetPreloader.Instance, [new ScenarioSelectSource(Mod: null, texts, definitions, stats, Campaigns: [], [scenario])]);

        gameViewModel.ShowScreen(scenarioSelect);
        scenarioSelect.StartCommand.Execute(null);

        ScenarioConfigurationScreenViewModel scenarioConfiguration = Assert.IsOfType<ScenarioConfigurationScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { scenarioSelect, scenarioConfiguration }));
        Assert.That(scenarioConfiguration.PlayerCaption, Is.EqualTo("Elven Alliance"));
        Assert.That(scenarioConfiguration.IsLastPlayer, Is.True);
        Assert.That(scenarioConfiguration.CanImportLeader, Is.True);
        Assert.That(
            scenarioConfiguration.GameConfiguration,
            Is.EqualTo(new GameConfiguration("S217SC0000", new ScenarioConfiguration([new ScenarioPlayerConfiguration(WorldRace.Elf, LordCategory.Warrior, new WorldObjectVariant(0), new UnitDefinitionId("G000UU8009"), LeaderName: "")], WorldDifficulty.Average, Leader: null, ModId: null), CustomScenarioId: null, ModId: null)));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([scenarioSelect]));
    }

    [Test]
    public async Task StartGameMissingAssetPackTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Scens");
        sb.WriteTextFile("Data/Mods/renegades/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S201SC0000","INFO_ID":"S201IF0000","CUR_TURN":0,"MAP_SEED":20655586,"MAP_SIZE":120,"QTY_CITIES":21,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":40,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":3,"PLAYER_4":2,"PLAYER_5":5,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"A Pact With The Devil ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":10,"O":false}]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios")))
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel scenarioSelect = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        scenarioSelect.SelectedScenario = scenarioSelect.Scenarios.First(scenario => scenario.Source.Mod is not null);
        scenarioSelect.StartCommand.Execute(null);

        ModAssetsPromptViewModel assetsPrompt = Assert.IsOfType<ModAssetsPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(assetsPrompt.Message, Is.EqualTo("Your current asset pack does not include the assets of the mod Renegades."));
        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { scenarioSelect, assetsPrompt }));

        assetsPrompt.CloseCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([scenarioSelect]));
    }

    [Test]
    public async Task ImportNewVersionTest()
    {
        using Sandbox sb = Sandbox.Create();

        byte[] data = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"));
        string text = Encoding.Latin1.GetString(data);
        byte[] newData = Encoding.Latin1.GetBytes(text.Replace("runs quiet again", "runs still again"));
        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([new("Greywater Crossing.sg", data)]);
        await viewModel.ImportCommand.ExecuteAsync([new("Greywater Crossing 1.1.sg", newData)]);

        ScenarioSelectItemViewModel selected = Assert.NotNull(viewModel.SelectedScenario);

        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 3b10a0d79c89c428c10cbc1913fce6bafc07ba19dc4a7cbc799a2ab6378338bb"
        ]));
        Assert.That(FormatCustomScenarios([selected]), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 3b10a0d79c89c428c10cbc1913fce6bafc07ba19dc4a7cbc799a2ab6378338bb"
        ]));
        Assert.That(sb.GetTree(), Is.EquivalentTo([
            "scenarios/",
            "scenarios/88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809.sg",
            "scenarios/3b10a0d79c89c428c10cbc1913fce6bafc07ba19dc4a7cbc799a2ab6378338bb.sg"
        ]));
    }

    [Test]
    public async Task ImportOldVersionTest()
    {
        using Sandbox sb = Sandbox.Create();

        byte[] data = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"));
        string text = Encoding.Latin1.GetString(data);
        byte[] newData = Encoding.Latin1.GetBytes(text.Replace("runs quiet again", "runs still again"));
        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Crossing.sg", data),
            new("Greywater Crossing 1.1.sg", newData),
            new("Greywater Crossing.sg", data)
        ]);

        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809"
        ]));
    }

    [Test]
    public async Task CustomScenarioVersionsTest()
    {
        using Sandbox sb = Sandbox.Create();

        byte[] data = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"));
        string text = Encoding.Latin1.GetString(data);
        byte[] newData = Encoding.Latin1.GetBytes(text.Replace("runs quiet again", "runs still again"));
        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));

        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(modId: null, CustomScenarioType.Scenario, data));
        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(modId: null, CustomScenarioType.Scenario, newData));
        File.SetLastWriteTimeUtc(sb.GetPath("scenarios/88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809.sg"), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(sb.GetPath("scenarios/3b10a0d79c89c428c10cbc1913fce6bafc07ba19dc4a7cbc799a2ab6378338bb.sg"), new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 3b10a0d79c89c428c10cbc1913fce6bafc07ba19dc4a7cbc799a2ab6378338bb"
        ]));
    }

    [Test]
    public async Task DeleteVersionsTest()
    {
        using Sandbox sb = Sandbox.Create();

        byte[] data = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"));
        string text = Encoding.Latin1.GetString(data);
        byte[] newData = Encoding.Latin1.GetBytes(text.Replace("runs quiet again", "runs still again"));
        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));

        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(modId: null, CustomScenarioType.Scenario, data));
        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(modId: null, CustomScenarioType.Scenario, newData));

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        viewModel.SelectedScenario = viewModel.Scenarios.First(scenario => scenario.Scenario.CustomScenarioId is not null);
        viewModel.DeleteCommand.Execute(null);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(FormatCustomScenarios(viewModel.Scenarios), Is.Empty);
        Assert.That(sb.GetTree(), Is.EqualTo(["scenarios/"]));
    }

    [Test]
    public async Task ImportBundledTest()
    {
        using Sandbox sb = Sandbox.Create();

        byte[] data = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"));
        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (_, IGameTextProvider texts, IGameDefinitionProvider definitions, IUnitStatsProvider stats) = gameLoader.LoadCampaigns(Language.English);
        GameScenario customScenario = gameLoader.LoadCustomScenario(CustomScenarioFile.Create(modId: null, CustomScenarioType.Scenario, data), Language.English);
        GameScenario scenario = customScenario with { CustomScenarioId = null, Id = "S200SC0000", Description = "Hold the ford." };
        GameCampaign campaign = new(CustomScenarioId: null, "C000CC0001", "Quests", new ScenarioRace(WorldRace.Dwarf, new GlobalTextId("X000TG0011")), IsSkirmish: true, [scenario]);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios"))).Build();
        ScenarioSelectScreenViewModel viewModel = new(gameViewModel, NullAssetPreloader.Instance, [new ScenarioSelectSource(Mod: null, texts, definitions, stats, [campaign], CustomScenarios: [])]);

        gameViewModel.ShowScreen(viewModel);

        Assert.That(FormatScenarios(viewModel.Scenarios), Is.EqualTo(["S200SC0000"]));

        await viewModel.ImportCommand.ExecuteAsync([new("Greywater Crossing.sg", data)]);

        Assert.That(FormatScenarios(viewModel.Scenarios), Is.EqualTo(["S900SC0000"]));

        viewModel.DeleteCommand.Execute(null);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(FormatScenarios(viewModel.Scenarios), Is.EqualTo(["S200SC0000"]));
        Assert.That(sb.GetTree(), Is.EqualTo(["scenarios/"]));
    }

    [Test]
    public async Task StartGameOriginalScenarioModTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Scens");
        sb.WriteTextFile("Data/Mods/renegades/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S201SC0000","INFO_ID":"S201IF0000","CUR_TURN":0,"MAP_SEED":20655586,"MAP_SIZE":120,"QTY_CITIES":21,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":40,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":3,"PLAYER_4":2,"PLAYER_5":5,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"A Pact With The Devil ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":10,"O":false}]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .WithMod(new ModId("renegades"))
            .Build();
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios")))
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel scenarioSelect = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        scenarioSelect.SelectedScenario = scenarioSelect.Scenarios[0];
        scenarioSelect.StartCommand.Execute(null);

        RaceSelectScreenViewModel raceSelect = Assert.IsOfType<RaceSelectScreenViewModel>(gameViewModel.TopScreen);

        raceSelect.NextCommand.Execute(null);

        ScenarioConfigurationScreenViewModel scenarioConfiguration = Assert.IsOfType<ScenarioConfigurationScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(FormatMods(scenarioConfiguration.Mods), Is.EqualTo(["Original game", "Renegades"]));
        Assert.That(scenarioConfiguration.CanSelectMod, Is.True);
        Assert.That(scenarioConfiguration.SelectedMod, Is.SameAs(scenarioConfiguration.Mods[0]));
        Assert.That(scenarioConfiguration.SelectedModNote, Is.Null);
        Assert.That(scenarioConfiguration.GameConfiguration, Is.EqualTo(new GameConfiguration("S200SC0000", new ScenarioConfiguration([new ScenarioPlayerConfiguration(WorldRace.Undead, LordCategory.Warrior, new WorldObjectVariant(0), new UnitDefinitionId("G000UU0096"), LeaderName: "")], WorldDifficulty.Average, Leader: null, ModId: null), CustomScenarioId: null, ModId: null)));

        scenarioConfiguration.SelectedMod = scenarioConfiguration.Mods[1];

        Assert.That(scenarioConfiguration.SelectedModNote, Is.EqualTo("This quest was made for the original game and is not adapted to this mod."));
        Assert.That(scenarioConfiguration.PlayerCaption, Is.EqualTo("Undead Hordes"));
        Assert.That(scenarioConfiguration.GameConfiguration, Is.EqualTo(new GameConfiguration("S200SC0000", new ScenarioConfiguration([new ScenarioPlayerConfiguration(WorldRace.Undead, LordCategory.Warrior, new WorldObjectVariant(0), new UnitDefinitionId("G000UU0096"), LeaderName: "")], WorldDifficulty.Average, Leader: null, new ModId("renegades")), CustomScenarioId: null, ModId: null)));

        await gameViewModel.StartGameCommand.ExecuteAsync(scenarioConfiguration.GameConfiguration);

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        await briefing.ContinueCommand.ExecuteAsync(null);

        WorldScreenViewModel world = Assert.IsOfType<WorldScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(world.GameModel.ScenarioId, Is.EqualTo("S200SC0000"));
        Assert.That(world.GameModel.ModId, Is.EqualTo(new ModId("renegades")));
        Assert.That(world.GameModel.ScenarioModId, Is.Null);
        Assert.That(world.GameModel.ScenarioName, Is.EqualTo("5th Column"));
        Assert.That(FormatPlayers(world.GameModel.Snapshot.WorldState), Is.EqualTo([
            "1 Neutral G000LR0013 ai",
            "2 Undead g000LR0010 human",
            "3 Elf G000LR0016 ai"
        ]));
    }

    [Test]
    public async Task StartGameCustomScenarioModTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Scens");
        sb.WriteTextFile("Data/Mods/renegades/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S201SC0000","INFO_ID":"S201IF0000","CUR_TURN":0,"MAP_SEED":20655586,"MAP_SIZE":120,"QTY_CITIES":21,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":40,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":3,"PLAYER_4":2,"PLAYER_5":5,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"A Pact With The Devil ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":10,"O":false}]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));

        await customScenarioStore.SaveAsync(CustomScenarioFile.Create(
            modId: null, CustomScenarioType.Scenario,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg"))));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .WithMod(new ModId("renegades"))
            .Build();
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(customScenarioStore)
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel scenarioSelect = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        scenarioSelect.SelectedScenario = scenarioSelect.Scenarios.First(scenario => scenario.Scenario.CustomScenarioId is not null);
        scenarioSelect.StartCommand.Execute(null);

        RaceSelectScreenViewModel raceSelect = Assert.IsOfType<RaceSelectScreenViewModel>(gameViewModel.TopScreen);

        raceSelect.NextCommand.Execute(null);

        ScenarioConfigurationScreenViewModel scenarioConfiguration = Assert.IsOfType<ScenarioConfigurationScreenViewModel>(gameViewModel.TopScreen);

        scenarioConfiguration.SelectedMod = scenarioConfiguration.Mods[1];

        Assert.That(scenarioConfiguration.SelectedModNote, Is.EqualTo("This quest was made for the original game and is not adapted to this mod."));

        await gameViewModel.StartGameCommand.ExecuteAsync(scenarioConfiguration.GameConfiguration);

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        await briefing.ContinueCommand.ExecuteAsync(null);

        WorldScreenViewModel world = Assert.IsOfType<WorldScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(world.GameModel.ScenarioId, Is.EqualTo("S900SC0000"));
        Assert.That(world.GameModel.ModId, Is.EqualTo(new ModId("renegades")));
        Assert.That(world.GameModel.ScenarioModId, Is.Null);
        Assert.That(world.GameModel.CustomScenarioId, Is.EqualTo(CustomScenarioId.TryParse("88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809")));
        Assert.That(FormatPlayers(world.GameModel.Snapshot.WorldState), Is.EqualTo([
            "1 Neutral G000LR0013 ai",
            "2 Dwarf g000LR0004 human",
            "3 Undead G000LR0012 ai"
        ]));
    }

    [Test]
    public async Task StartGameModMissingAssetsTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Scens");
        sb.WriteTextFile("Data/Mods/renegades/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S201SC0000","INFO_ID":"S201IF0000","CUR_TURN":0,"MAP_SEED":20655586,"MAP_SIZE":120,"QTY_CITIES":21,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":40,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":3,"PLAYER_4":2,"PLAYER_5":5,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"A Pact With The Devil ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":10,"O":false}]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));
        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();
        using GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithGameLoaders([gameLoader, modGameLoader])
            .WithCustomScenarioStore(new CustomScenarioStore(sb.GetPath("scenarios")))
            .Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel scenarioSelect = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        scenarioSelect.SelectedScenario = scenarioSelect.Scenarios[0];
        scenarioSelect.StartCommand.Execute(null);

        RaceSelectScreenViewModel raceSelect = Assert.IsOfType<RaceSelectScreenViewModel>(gameViewModel.TopScreen);

        raceSelect.NextCommand.Execute(null);

        ScenarioConfigurationScreenViewModel scenarioConfiguration = Assert.IsOfType<ScenarioConfigurationScreenViewModel>(gameViewModel.TopScreen);

        scenarioConfiguration.SelectedMod = scenarioConfiguration.Mods[1];

        await gameViewModel.StartGameCommand.ExecuteAsync(scenarioConfiguration.GameConfiguration);

        ModAssetsPromptViewModel assetsPrompt = Assert.IsOfType<ModAssetsPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(assetsPrompt.Message, Is.EqualTo("Your current asset pack does not include the assets of the mod Renegades."));
        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { scenarioSelect, raceSelect, scenarioConfiguration, assetsPrompt }));

        assetsPrompt.CloseCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { scenarioSelect, raceSelect, scenarioConfiguration }));
    }

    [Test]
    public async Task FiltersTest()
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        Assert.That(viewModel.RaceFilters, Is.EqualTo([
            new ScenarioSelectRaceFilterViewModel(Race: null, "All races"),
            new ScenarioSelectRaceFilterViewModel(WorldRace.Human, "Empire"),
            new ScenarioSelectRaceFilterViewModel(WorldRace.Dwarf, "Mountain Clans"),
            new ScenarioSelectRaceFilterViewModel(WorldRace.Heretic, "Legions of the Damned"),
            new ScenarioSelectRaceFilterViewModel(WorldRace.Undead, "Undead Hordes"),
            new ScenarioSelectRaceFilterViewModel(WorldRace.Elf, "Elven Alliance")
        ]));
        Assert.That(viewModel.MapSizeFilters, Is.EqualTo([
            new ScenarioSelectMapSizeFilterViewModel(MapSize: null, "All sizes"),
            new ScenarioSelectMapSizeFilterViewModel(48, "48 × 48"),
            new ScenarioSelectMapSizeFilterViewModel(72, "72 × 72"),
            new ScenarioSelectMapSizeFilterViewModel(96, "96 × 96"),
            new ScenarioSelectMapSizeFilterViewModel(120, "120 × 120"),
            new ScenarioSelectMapSizeFilterViewModel(144, "144 × 144")
        ]));
        Assert.That(viewModel.SelectedRaceFilter, Is.EqualTo(new ScenarioSelectRaceFilterViewModel(Race: null, "All races")));
        Assert.That(viewModel.SelectedMapSizeFilter, Is.EqualTo(new ScenarioSelectMapSizeFilterViewModel(MapSize: null, "All sizes")));

        viewModel.SelectedRaceFilter = new ScenarioSelectRaceFilterViewModel(WorldRace.Elf, "Elven Alliance");
        viewModel.SelectedMapSizeFilter = new ScenarioSelectMapSizeFilterViewModel(144, "144 × 144");

        ScenarioSelectItemViewModel selected = Assert.NotNull(viewModel.SelectedScenario);

        Assert.That(FormatScenarios(viewModel.Scenarios), Is.EqualTo(["S216SC0000", "S239SC0000"]));
        Assert.That(selected.Scenario.Id, Is.EqualTo("S216SC0000"));
    }

    [Test]
    public async Task ImportFilteredTest()
    {
        using Sandbox sb = Sandbox.Create();

        CustomScenarioStore customScenarioStore = new(sb.GetPath("scenarios"));
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithCustomScenarioStore(customScenarioStore).Build();

        await gameViewModel.ShowScenarioSelectCommand.ExecuteAsync(null);

        ScenarioSelectScreenViewModel viewModel = Assert.IsOfType<ScenarioSelectScreenViewModel>(gameViewModel.RootScreen);

        viewModel.SelectedRaceFilter = new ScenarioSelectRaceFilterViewModel(WorldRace.Elf, "Elven Alliance");
        viewModel.SelectedMapSizeFilter = new ScenarioSelectMapSizeFilterViewModel(144, "144 × 144");

        await viewModel.ImportCommand.ExecuteAsync([
            new("Greywater Crossing.sg", File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg")))
        ]);

        ScenarioSelectItemViewModel selected = Assert.NotNull(viewModel.SelectedScenario);

        Assert.That(viewModel.SelectedRaceFilter, Is.EqualTo(new ScenarioSelectRaceFilterViewModel(Race: null, "All races")));
        Assert.That(viewModel.SelectedMapSizeFilter, Is.EqualTo(new ScenarioSelectMapSizeFilterViewModel(MapSize: null, "All sizes")));
        Assert.That(FormatCustomScenarios([selected]), Is.EqualTo([
            "Greywater Crossing | S900SC0000 | Gallean Contributors | 88b11601e7d7d3088a528cc3127feb1485f0646b879d44d87ff628ebbd0d6809"
        ]));
    }
}
