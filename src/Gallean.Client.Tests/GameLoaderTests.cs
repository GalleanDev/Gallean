using System.Collections.Immutable;
using System.IO.Compression;
using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class GameLoaderTests
{
    private static GameScenario FindScenario(IReadOnlyList<GameCampaign> campaigns, string scenarioId)
    {
        foreach (GameCampaign campaign in campaigns)
        {
            foreach (GameScenario scenario in campaign.Scenarios)
            {
                if (scenario.Id == scenarioId)
                {
                    return scenario;
                }
            }
        }

        throw new KeyNotFoundException($"Scenario '{scenarioId}' was not found.");
    }

    private static IReadOnlyList<string> FormatScenarios(IReadOnlyList<GameScenario> scenarios)
    {
        List<string> rows = [];

        foreach (GameScenario scenario in scenarios)
        {
            rows.Add($"{scenario.CustomScenarioId} | {scenario.Id} | {scenario.Name} | {scenario.IsSkirmish} | {scenario.CanImportLeader}");
        }

        return rows;
    }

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

            rows.Add($"{player.Id} {player.Race} {control}");
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatCampaigns(IReadOnlyList<GameCampaign> campaigns)
    {
        List<string> rows = [];

        foreach (GameCampaign campaign in campaigns)
        {
            List<string> scenarioIds = [];

            foreach (GameScenario scenario in campaign.Scenarios)
            {
                scenarioIds.Add(scenario.Id);
            }

            rows.Add($"{campaign.Id} | {campaign.Name} | {string.Join(", ", scenarioIds)}");
        }

        return rows;
    }

    private static IReadOnlyList<string> FormatMods(IReadOnlyList<GameLoader> gameLoaders)
    {
        List<string> rows = [];

        foreach (GameLoader gameLoader in gameLoaders)
        {
            ModInfo? mod = gameLoader.Mod;

            if (mod is not null)
            {
                rows.Add($"{mod.Id} | {mod.Name} | {mod.Version}");
            }
            else
            {
                rows.Add("Original game");
            }
        }

        return rows;
    }

    [Test]
    public void LoadCampaignsEnglishTest()
    {
        (IReadOnlyList<GameCampaign> campaigns, _, _, _) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.English);

        GameScenario tutorial = FindScenario(campaigns, GameLoader.TutorialScenarioId);

        Assert.That(tutorial.Name, Is.EqualTo("Tutorial"));
        Assert.That(tutorial.Description, Is.EqualTo("To quickly learn the basics of Disciples II, try this tutorial."));
        Assert.That(tutorial.Objective, Is.EqualTo("Capture two cities:\nNepheris and Davon Fort"));
    }

    [Test]
    public void LoadCampaignsRussianTest()
    {
        (IReadOnlyList<GameCampaign> campaigns, _, _, _) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadCampaigns(Language.Russian);

        GameScenario antagonists = FindScenario(campaigns, "S095SC0000");
        GameScenario tutorial = FindScenario(campaigns, GameLoader.TutorialScenarioId);

        Assert.That(antagonists.Name, Is.EqualTo("Противостояние"));
        Assert.That(antagonists.Description, Is.EqualTo("Император Демосфен решил перенести свою столицу на север, в укрепленный город Финдар. Инквизитор Филипп д'Агинкур принес клятву любой ценой защищать его."));
        Assert.That(antagonists.Objective, Is.EqualTo("Уничтожить Юбера де Лали"));
        Assert.That(tutorial.Name, Is.EqualTo("Обучение"));
        Assert.That(tutorial.Description, Is.EqualTo("С помощью этого обучения Вы можете освоить основы игры ."));
        Assert.That(tutorial.Objective, Is.EqualTo("Захватите 2 города:\nНеферис и Форт Дейв"));
    }

    [Test]
    public void LoadCustomScenarioTest()
    {
        CustomScenarioFile customScenario = CustomScenarioFile.Create(
            modId: null, CustomScenarioType.Scenario,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterCrossing.sg")));

        (GameSession session, IGameTextProvider texts) = new GameLoader(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null).LoadScenario(scenarioModId: null, "S900SC0000", customScenario, worldState: null, Language.English);
        ScenarioDefinition definition = session.EngineContext.Scenario.Definition;

        Assert.That(definition.Id, Is.EqualTo(new ScenarioId("S900SC0000")));
        Assert.That(texts.GetScenarioText(definition.InfoTexts.Name), Is.EqualTo("Greywater Crossing"));
        Assert.That(texts.GetScenarioText(new ScenarioTextId("S900FT0002:NAME_TXT:0")), Is.EqualTo("Brinewatch"));
        Assert.That(session.World.State.Fortifications.Keys, Is.EqualTo([
            new WorldFortificationId("S900FT0000"),
            new WorldFortificationId("S900FT0001"),
            new WorldFortificationId("S900FT0002"),
            new WorldFortificationId("S900FT0003"),
            new WorldFortificationId("S900FT0004"),
            new WorldFortificationId("S900RU0000"),
            new WorldFortificationId("S900RU0001")
        ]));
    }

    [Test]
    public void LoadCustomCampaignTest()
    {
        CustomScenarioFile customScenario = CustomScenarioFile.Create(
            modId: null, CustomScenarioType.Campaign,
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestScenarios", "GreywaterChronicle.csg")));
        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);

        GameCampaign campaign = gameLoader.LoadCustomCampaign(customScenario, Language.English);
        (GameSession session, _) = gameLoader.LoadScenario(scenarioModId: null, "S900SC0000", customScenario, worldState: null, Language.English);

        Assert.That(
            $"{campaign.CustomScenarioId} | {campaign.Id} | {campaign.Name} | {campaign.PlayRace.Race} | {campaign.IsSkirmish}",
            Is.EqualTo("e5bc0f28c999c93934e5db08a2da2e401763a1cc5f11f365f2a159fe94dd3726 | C000CC0900 | The Greywater Chronicle | Undead | False"));
        Assert.That(FormatScenarios(campaign.Scenarios), Is.EqualTo([
            "e5bc0f28c999c93934e5db08a2da2e401763a1cc5f11f365f2a159fe94dd3726 | S900SC0000 | Greywater Crossing | False | True",
            "e5bc0f28c999c93934e5db08a2da2e401763a1cc5f11f365f2a159fe94dd3726 | S901SC0000 | Greywater Siege | False | True"
        ]));
        Assert.That(session.EngineContext.Scenario.Definition.NextScenarioId, Is.EqualTo(new ScenarioId("S901SC0000")));
        Assert.That(FormatPlayers(session.World.State), Is.EqualTo([
            "1 Neutral ai",
            "2 Dwarf ai",
            "3 Undead human"
        ]));
    }

    [Test]
    public void ModTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish]));

        (IReadOnlyList<GameCampaign> campaigns, _, _, _) = gameLoader.LoadCampaigns(Language.English);
        (IReadOnlyList<GameCampaign> modCampaigns, _, _, _) = modGameLoader.LoadCampaigns(Language.English);
        (GameSession session, _) = gameLoader.LoadScenario(scenarioModId: null, "S095SC0000", customScenario: null, worldState: null, Language.English);
        (GameSession modSession, _) = modGameLoader.LoadScenario(new ModId("renegades"), "S095SC0000", customScenario: null, worldState: null, Language.English);

        Assert.That(gameLoader.Mod, Is.Null);
        Assert.That(modGameLoader.Mod, Is.EqualTo(new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.Polish])));
        Assert.That(FindScenario(campaigns, "S095SC0000").ModId, Is.Null);
        Assert.That(FindScenario(modCampaigns, "S095SC0000").ModId, Is.EqualTo(new ModId("renegades")));
        Assert.That(modSession.World.State, Is.EqualTo(session.World.State));
    }

    [Test]
    public void LoadTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Mods");

        IReadOnlyList<GameLoader> gameLoaders = GameLoader.Load(new RandomProvider(0), GameDataCommon.Path, [sb.GetPath("Mods"), sb.GetPath("Missing")], NullLog.Instance);

        Assert.That(FormatMods(gameLoaders), Is.EqualTo(["Original game"]));
    }

    [Test]
    public void LoadModFileTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Mods");
        sb.CreateDirectory("Alliance/Mods/alliance");
        sb.CreateDirectory("Renegades/Mods/renegades/Scens");
        sb.WriteTextFile("Alliance/Mods/alliance/Mod.json", """{"Name":"Alliance","Version":"0.9","Languages":["en","pl"]}""");
        sb.WriteTextFile("Renegades/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.2","Languages":["pl"]}""");
        sb.WriteTextFile("Renegades/Mods/renegades/Scens/Sinfo.json", """{"formatVersion":1,"rows":[{"NO_SCEN":"S201SC0000","INFO_ID":"S201IF0000","CUR_TURN":0,"MAP_SEED":20655586,"MAP_SIZE":120,"QTY_CITIES":21,"CREATOR":"Emanuel Wall","SOURCE_M":false,"DIFFGAME":1,"DIFFSCEN":3,"CAMPAIGN":"C000CC0001","MAX_UNIT":5,"MAX_LEADER":40,"MAX_CITY":5,"MAX_SPELL":5,"PLAYER_1":4,"PLAYER_2":0,"PLAYER_3":3,"PLAYER_4":2,"PLAYER_5":5,"PLAYER_6":99,"PLAYER_7":99,"PLAYER_8":99,"PLAYER_9":99,"PLAYER_10":99,"PLAYER_11":99,"PLAYER_12":99,"PLAYER_13":99,"NAME":"A Pact With The Devil ","DESC":null,"BRIEFING":"Defeat every rival.","BRIEFLONG1":null,"BRIEFLONG2":null,"BRIEFLONG3":null,"BRIEFLONG4":null,"BRIEFLONG5":null,"DEBUNKW":"You have won.","DEBUNKW2":null,"DEBUNKW3":null,"DEBUNKW4":null,"DEBUNKW5":null,"DEBUNKL":"You have been defeated.","SUGG_LVL":10,"O":false}]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Alliance"), sb.GetPath("Mods/Alliance.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Renegades"), sb.GetPath("Mods/Renegades.galleandata"));

        IReadOnlyList<GameLoader> gameLoaders = GameLoader.Load(new RandomProvider(0), GameDataCommon.Path, [sb.GetPath("Mods")], NullLog.Instance);

        GameLoader gameLoader = gameLoaders[0];
        GameLoader modGameLoader = gameLoaders[2];
        (IReadOnlyList<GameCampaign> modCampaigns, _, _, _) = modGameLoader.LoadCampaigns(Language.English);
        (GameSession session, _) = gameLoader.LoadScenario(scenarioModId: null, "S201SC0000", customScenario: null, worldState: null, Language.English);
        (GameSession modSession, _) = modGameLoader.LoadScenario(new ModId("renegades"), "S201SC0000", customScenario: null, worldState: null, Language.English);

        Assert.That(FormatMods(gameLoaders), Is.EqualTo(["Original game", "alliance | Alliance | 0.9", "renegades | Renegades | 1.2"]));
        Assert.That(FormatCampaigns(modCampaigns), Is.EqualTo(["C000CC0001 | Skirmish | S201SC0000"]));
        Assert.That(FindScenario(modCampaigns, "S201SC0000").ModId, Is.EqualTo(new ModId("renegades")));
        Assert.That(modSession.World.State, Is.EqualTo(session.World.State));
    }

    [Test]
    public void LoadGameDataDirectoryTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Game");
        sb.CreateDirectory("Data/Mods/alliance");
        sb.CreateDirectory("Renegades/Mods/renegades");
        sb.WriteTextFile("Data/Mods/alliance/Mod.json", """{"Name":"Alliance","Version":"0.9","Languages":["en","pl"]}""");
        sb.WriteTextFile("Renegades/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.2","Languages":["pl"]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Game/Data.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Renegades"), sb.GetPath("Game/Renegades.galleandata"));

        IReadOnlyList<GameLoader> gameLoaders = GameLoader.Load(new RandomProvider(0), sb.GetPath("Game/Data.galleandata"), [sb.GetPath("Game")], NullLog.Instance);

        Assert.That(FormatMods(gameLoaders), Is.EqualTo(["Original game", "alliance | Alliance | 0.9", "renegades | Renegades | 1.2"]));
    }

    [Test]
    public void LoadSameModTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Mods");
        sb.CreateDirectory("Data/Mods/alliance");
        sb.CreateDirectory("Data/Mods/renegades");
        sb.CreateDirectory("First/Mods/renegades");
        sb.CreateDirectory("Second/Mods/renegades");
        sb.WriteTextFile("Data/Mods/alliance/Mod.json", """{"Name":"Alliance","Version":"0.9","Languages":["en","pl"]}""");
        sb.WriteTextFile("Data/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.0","Languages":["pl"]}""");
        sb.WriteTextFile("First/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.1","Languages":["pl"]}""");
        sb.WriteTextFile("Second/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.2","Languages":["pl"]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("First"), sb.GetPath("Mods/Renegades.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Second"), sb.GetPath("Mods/Renegades-2.galleandata"));

        IReadOnlyList<GameLoader> gameLoaders = GameLoader.Load(new RandomProvider(0), sb.GetPath("Data.galleandata"), [sb.GetPath("Mods")], NullLog.Instance);

        Assert.That(FormatMods(gameLoaders), Is.EqualTo(["Original game", "alliance | Alliance | 0.9", "renegades | Renegades | 1.2"]));
    }

    [Test]
    public void LoadModDirectoriesTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Game");
        sb.CreateDirectory("Mods");
        sb.CreateDirectory("Other");
        sb.CreateDirectory("Data");
        sb.CreateDirectory("Alliance/Mods/alliance");
        sb.CreateDirectory("Renegades/Mods/renegades");
        sb.WriteTextFile("Data/Version.json", """{"formatVersion":1}""");
        sb.WriteTextFile("Alliance/Mods/alliance/Mod.json", """{"Name":"Alliance","Version":"0.9","Languages":["en","pl"]}""");
        sb.WriteTextFile("Renegades/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.2","Languages":["pl"]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Game/Data.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Renegades"), sb.GetPath("Mods/Renegades.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Alliance"), sb.GetPath("Other/Alliance.galleandata"));

        IReadOnlyList<GameLoader> gameLoaders = GameLoader.Load(new RandomProvider(0), sb.GetPath("Game/Data.galleandata"), [sb.GetPath("Game"), sb.GetPath("Mods"), sb.GetPath("Other")], NullLog.Instance);

        Assert.That(FormatMods(gameLoaders), Is.EqualTo(["Original game", "alliance | Alliance | 0.9", "renegades | Renegades | 1.2"]));
    }

    [Test]
    public void LoadSameModDirectoriesTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Mods");
        sb.CreateDirectory("Other");
        sb.CreateDirectory("First/Mods/renegades");
        sb.CreateDirectory("Second/Mods/renegades/Scens");
        sb.WriteTextFile("First/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.1","Languages":["pl"]}""");
        sb.WriteTextFile("Second/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.2","Languages":["pl"]}""");
        sb.WriteTextFile("Second/Mods/renegades/Scens/Sinfo.json", """{"formatVersion":1,"rows":[]}""");
        ZipFile.CreateFromDirectory(sb.GetPath("First"), sb.GetPath("Mods/Renegades.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Second"), sb.GetPath("Other/Renegades.galleandata"));

        IReadOnlyList<GameLoader> gameLoaders = GameLoader.Load(new RandomProvider(0), GameDataCommon.Path, [sb.GetPath("Mods"), sb.GetPath("Other")], NullLog.Instance);

        (IReadOnlyList<GameCampaign> modCampaigns, _, _, _) = gameLoaders[1].LoadCampaigns(Language.English);

        Assert.That(FormatMods(gameLoaders), Is.EqualTo(["Original game", "renegades | Renegades | 1.1"]));
        Assert.That(FindScenario(modCampaigns, GameLoader.TutorialScenarioId).Name, Is.EqualTo("Tutorial"));
    }

    [Test]
    public void LoadInvalidModFileTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.CreateDirectory("Mods");
        sb.CreateDirectory("Alliance/Mods/alliance/Globals");
        sb.CreateDirectory("Empty/Globals");
        sb.CreateDirectory("Renegades/Mods/renegades");
        sb.WriteTextFile("Alliance/Mods/alliance/Globals/GSubRace.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Empty/Globals/GSubRace.json", """{"formatVersion":1,"rows":[]}""");
        sb.WriteTextFile("Renegades/Mods/renegades/Mod.json", """{"Name":"Renegades","Version":"1.2","Languages":["pl"]}""");
        sb.WriteTextFile("Mods/Broken.galleandata", "Broken");
        ZipFile.CreateFromDirectory(sb.GetPath("Alliance"), sb.GetPath("Mods/Alliance.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Empty"), sb.GetPath("Mods/Empty.galleandata"));
        ZipFile.CreateFromDirectory(sb.GetPath("Renegades"), sb.GetPath("Mods/Renegades.galleandata"));

        IReadOnlyList<GameLoader> gameLoaders = GameLoader.Load(new RandomProvider(0), GameDataCommon.Path, [sb.GetPath("Mods")], NullLog.Instance);

        Assert.That(FormatMods(gameLoaders), Is.EqualTo(["Original game", "renegades | Renegades | 1.2"]));
    }

    [Test]
    public void LoadDefaultTest()
    {
        IReadOnlyList<GameLoader> gameLoaders = GameLoader.LoadDefault(new RandomProvider(0), NullLog.Instance);

        Assert.That(FormatMods(gameLoaders), Is.EqualTo(["Original game", "dzieje-nevendaar | Dzieje Nevendaar - Zwiastun Mroku | 4.9", "mns | MNS | 1.44a"]));

        (IReadOnlyList<GameCampaign> dziejeCampaigns, _, _, _) = gameLoaders[1].LoadCampaigns(Language.English);
        (IReadOnlyList<GameCampaign> mnsCampaigns, _, _, _) = gameLoaders[2].LoadCampaigns(Language.English);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(FormatCampaigns(dziejeCampaigns), Is.EqualTo([
                "C000CC0201 | Song of the Starless Night | S263SC0000, S264SC0000, S265SC0000, S266SC0000",
                "C000CC0202 | Relics of Mortis | S267SC0000, S268SC0000, S269SC0000, S270SC0000",
                "C000CC0203 | Saga of the Sacred Lands | S271SC0000, S272SC0000, S273SC0000, S274SC0000"
            ]));
            Assert.That(FormatCampaigns(mnsCampaigns), Is.EqualTo([
                "C000CC0002 | Disciples II - Dark Prophecy campaign | S107SC0000, S108SC0000, S095SC0000, S096SC0000, S097SC0000, S098SC0000, S099SC0000",
                "C000CC0003 | Disciples II - Dark Prophecy campaign | S116SC0000, S117SC0000, S118SC0000, S119SC0000, S120SC0000, S121SC0000, S122SC0000",
                "C000CC0004 | Disciples II - Dark Prophecy campaign | S100SC0000, S101SC0000, S102SC0000, S103SC0000, S104SC0000, S105SC0000, S106SC0000",
                "C000CC0005 | Disciples II - Dark Prophecy campaign | S109SC0000, S110SC0000, S111SC0000, S112SC0000, S113SC0000, S114SC0000, S115SC0000",
                "C000CC0006 | Disciples II - Elven Alliance campaign | S135SC0000, S136SC0000, S137SC0000, S138SC0000, S139SC0000, S140SC0000, S141SC0000, S142SC0000",
                "C000CC0012 | Disciples II - Guardians of the Light campaign | S123SC0000, S124SC0000, S125SC0000",
                "C000CC0013 | Disciples II - Guardians of the Light campaign | S129SC0000, S130SC0000, S131SC0000",
                "C000CC0014 | Disciples II - Servants of the Dark campaign | S126SC0000, S127SC0000, S128SC0000",
                "C000CC0015 | Disciples II - Servants of the Dark campaign | S132SC0000, S133SC0000, S134SC0000"
            ]));
        }
    }
}
