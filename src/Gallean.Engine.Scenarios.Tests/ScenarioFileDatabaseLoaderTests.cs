using Gallean.Common;
using Gallean.Entities.GameData;

namespace Gallean.Engine.Scenarios.Tests;

public sealed class ScenarioFileDatabaseLoaderTests
{
    private static IReadOnlyList<string> FormatRaceLeaders(WorldState state, IGameDefinitionProvider definitions)
    {
        List<string> rows = [];

        foreach (WorldStack stack in state.Stacks.Values)
        {
            WorldPlayer owner = state.Players[stack.OwnerId];

            if (owner.Race != WorldRace.Neutral)
            {
                (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(definitions);
                rows.Add($"{stack.Id} {owner.Race} {leader.DefinitionId} level {leader.Level} hp {leader.Hitpoints} xp {leader.Experience} upgrades {stack.PendingLeaderUpgrades}");
            }
        }

        return rows;
    }

    [Test]
    public void LoadExportTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([file.Tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        WorldState state = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()).State;

        Assert.That(state.Map.Width, Is.EqualTo(48));
        Assert.That(state.Fortifications.Keys, Is.EqualTo([
            new WorldFortificationId("S200FT0000"),
            new WorldFortificationId("S200FT0001"),
            new WorldFortificationId("S200FT0002"),
            new WorldFortificationId("S200FT0003"),
            new WorldFortificationId("S200FT0004"),
            new WorldFortificationId("S200RU0000"),
            new WorldFortificationId("S200RU0001")
        ]));
        Assert.That(state.Stacks.Keys, Is.EqualTo([
            new WorldStackId("S200KC0000"),
            new WorldStackId("S200KC0001"),
            new WorldStackId("S200KC0002"),
            new WorldStackId("S200KC0003"),
            new WorldStackId("S200KC0004"),
            new WorldStackId("S200KC0005"),
            new WorldStackId("S200KC0006"),
            new WorldStackId("S200KC0007")
        ]));
        Assert.That(state.TurnInfo, Is.EqualTo(new WorldTurnInfo(1, new WorldPlayerId(1))));
        Assert.That(state.Rods.Values, Is.Empty);
    }

    [Test]
    public void LoadSaveTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterSiegePath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([file.Tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        WorldState state = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()).State;

        Assert.That(state.Map.Width, Is.EqualTo(48));
        Assert.That(state.Fortifications.Keys, Is.EqualTo([
            new WorldFortificationId("S200FT0000"),
            new WorldFortificationId("S200FT0001"),
            new WorldFortificationId("S200FT0002"),
            new WorldFortificationId("S200FT0003"),
            new WorldFortificationId("S200FT0004"),
            new WorldFortificationId("S200RU0000"),
            new WorldFortificationId("S200RU0001")
        ]));
        Assert.That(state.Stacks.Keys, Is.EqualTo([
            new WorldStackId("S200KC0000"),
            new WorldStackId("S200KC0001"),
            new WorldStackId("S200KC0002"),
            new WorldStackId("S200KC0003"),
            new WorldStackId("S200KC0004"),
            new WorldStackId("S200KC0005"),
            new WorldStackId("S200KC0006"),
            new WorldStackId("S200KC0007")
        ]));
        Assert.That(state.TurnInfo, Is.EqualTo(new WorldTurnInfo(3, new WorldPlayerId(1))));
        Assert.That(state.Rods.Values, Is.EqualTo([
            new WorldRod(new WorldRodId("S200RD0000"), new WorldPlayerId(2), new WorldPosition(10, 5))
        ]));
    }

    [Test]
    public void LoadUnknownLandmarkTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioLandmarks = [.. file.Tables.ScenarioLandmarks.Select(landmark => landmark with { TypeId = new Db.Id("G000MG9999") })]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);

        GameDefinitionNotFoundException ex = Assert.Throws<GameDefinitionNotFoundException>(
            () => ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()));

        Assert.That(ex.Id, Is.EqualTo("G000MG9999"));
        Assert.That(ex.Message, Is.EqualTo("Landmark definition 'G000MG9999' was not found."));
    }

    [Test]
    public void LoadUnknownUnitTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioUnits = [.. file.Tables.ScenarioUnits.Select(unit => unit with { TypeId = new Db.Id("G000UU9999") })]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);

        GameDefinitionNotFoundException ex = Assert.Throws<GameDefinitionNotFoundException>(
            () => ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()));

        Assert.That(ex.Id, Is.EqualTo("G000UU9999"));
        Assert.That(ex.Message, Is.EqualTo("Unit definition 'G000UU9999' was not found."));
    }

    [Test]
    public void LoadMissingOrderLocationTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioStackTemplates =
            [
                .. file.Tables.ScenarioStackTemplates.Select(template => template with { OrderTargetId = new Db.Id("S200LO0099") })
            ]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables());

        UnitGrid<ScenarioStackTemplateUnit> expectedUnits = new UnitGrid<ScenarioStackTemplateUnit>.Builder()
            .Place(new ScenarioStackTemplateUnit(new UnitDefinitionId("G000UU0099"), 100, 1, [], new ScenarioUnitName(new ScenarioTextId("S200TM0001:NAME_TXT:0"))), GridPosition.FrontCenter, false)
            .Place(new ScenarioStackTemplateUnit(new UnitDefinitionId("G000UU0078"), 45, 1, [], null), GridPosition.BackTop, false)
            .Build();

        Assert.That(scenario.Provider.GetStackTemplate(new ScenarioStackTemplateId("S200TM0001")), Is.EqualTo(
            new ScenarioStackTemplateDefinition(
                new ScenarioStackTemplateId("S200TM0001"),
                new WorldPlayerId(3),
                new WorldSubraceId("S200SR0002"),
                expectedUnits,
                WorldStackOrder.Stand.Instance,
                WorldStackDirection.East,
                AiPriority: 3)));
    }

    [Test]
    public void LoadMissingDefendOrderLocationTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioStackTemplates =
            [
                .. file.Tables.ScenarioStackTemplates.Select(template => template with { Order = Db.OrderType.DefendLocation, OrderTargetId = new Db.Id("S200LO0099") })
            ]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables());

        UnitGrid<ScenarioStackTemplateUnit> expectedUnits = new UnitGrid<ScenarioStackTemplateUnit>.Builder()
            .Place(new ScenarioStackTemplateUnit(new UnitDefinitionId("G000UU0099"), 100, 1, [], new ScenarioUnitName(new ScenarioTextId("S200TM0001:NAME_TXT:0"))), GridPosition.FrontCenter, false)
            .Place(new ScenarioStackTemplateUnit(new UnitDefinitionId("G000UU0078"), 45, 1, [], null), GridPosition.BackTop, false)
            .Build();

        Assert.That(scenario.Provider.GetStackTemplate(new ScenarioStackTemplateId("S200TM0001")), Is.EqualTo(
            new ScenarioStackTemplateDefinition(
                new ScenarioStackTemplateId("S200TM0001"),
                new WorldPlayerId(3),
                new WorldSubraceId("S200SR0002"),
                expectedUnits,
                WorldStackOrder.Stand.Instance,
                WorldStackDirection.East,
                AiPriority: 3)));
    }

    [Test]
    public void LoadMissingOrderCityTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioStackTemplates =
            [
                .. file.Tables.ScenarioStackTemplates.Select(template => template with { Order = Db.OrderType.SecureCity, OrderTargetId = new Db.Id("S200FT0099") })
            ]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables());

        UnitGrid<ScenarioStackTemplateUnit> expectedUnits = new UnitGrid<ScenarioStackTemplateUnit>.Builder()
            .Place(new ScenarioStackTemplateUnit(new UnitDefinitionId("G000UU0099"), 100, 1, [], new ScenarioUnitName(new ScenarioTextId("S200TM0001:NAME_TXT:0"))), GridPosition.FrontCenter, false)
            .Place(new ScenarioStackTemplateUnit(new UnitDefinitionId("G000UU0078"), 45, 1, [], null), GridPosition.BackTop, false)
            .Build();

        Assert.That(scenario.Provider.GetStackTemplate(new ScenarioStackTemplateId("S200TM0001")), Is.EqualTo(
            new ScenarioStackTemplateDefinition(
                new ScenarioStackTemplateId("S200TM0001"),
                new WorldPlayerId(3),
                new WorldSubraceId("S200SR0002"),
                expectedUnits,
                WorldStackOrder.Stand.Instance,
                WorldStackDirection.East,
                AiPriority: 3)));
    }

    [Test]
    public void LoadMissingOrderStackTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioStackTemplates =
            [
                .. file.Tables.ScenarioStackTemplates.Select(template => template with { Order = Db.OrderType.AttackStack, OrderTargetId = new Db.Id("S200KC0099") })
            ]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables());

        UnitGrid<ScenarioStackTemplateUnit> expectedUnits = new UnitGrid<ScenarioStackTemplateUnit>.Builder()
            .Place(new ScenarioStackTemplateUnit(new UnitDefinitionId("G000UU0099"), 100, 1, [], new ScenarioUnitName(new ScenarioTextId("S200TM0001:NAME_TXT:0"))), GridPosition.FrontCenter, false)
            .Place(new ScenarioStackTemplateUnit(new UnitDefinitionId("G000UU0078"), 45, 1, [], null), GridPosition.BackTop, false)
            .Build();

        Assert.That(scenario.Provider.GetStackTemplate(new ScenarioStackTemplateId("S200TM0001")), Is.EqualTo(
            new ScenarioStackTemplateDefinition(
                new ScenarioStackTemplateId("S200TM0001"),
                new WorldPlayerId(3),
                new WorldSubraceId("S200SR0002"),
                expectedUnits,
                new WorldStackOrder.AttackStack(new WorldStackId("S200KC0099")),
                WorldStackDirection.East,
                AiPriority: 3)));
    }

    [Test]
    public void LoadLeaderTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));

        ScenarioLeader leader = new(
            new WorldUnit(new WorldUnitId("Hero"), new UnitDefinitionId("G000UU0096"), Hitpoints: 150, Experience: 0, Level: 10, [], Name: null, IsTypeLocked: false),
            LeaderEquipment.Empty,
            WorldInventory.Empty,
            PendingLeaderUpgrades: 0,
            BattlesWon: 0);
        ScenarioConfiguration configuration = new([new ScenarioPlayerConfiguration(WorldRace.Undead, LordCategory.Warrior, new WorldObjectVariant(1), null, LeaderName: "")], WorldDifficulty.Hard, leader, ModId: null);

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([file.Tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Create(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables(), configuration);

        Assert.That(FormatRaceLeaders(scenario.State, definitions), Is.EqualTo([
            "S200KC0000 Dwarf G000UU0044 level 3 hp 255 xp 0 upgrades 2",
            "S200KC0001 Undead G000UU0096 level 10 hp 285 xp 0 upgrades 0",
            "S200KC0005 Dwarf G000UU0047 level 2 hp 150 xp 40 upgrades 1",
            "S200KC0006 Undead G000UU0097 level 1 hp 90 xp 0 upgrades 0"
        ]));
    }

    [Test]
    public void LoadMissingCapitalStackTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioStacks =
            [
                .. file.Tables.ScenarioStacks.Where(stack => stack.StackId != new Db.Id("S200KC0000"))
            ]
        };

        ScenarioLeader leader = new(
            new WorldUnit(new WorldUnitId("Hero"), new UnitDefinitionId("G000UU0096"), Hitpoints: 150, Experience: 0, Level: 10, [], Name: null, IsTypeLocked: false),
            LeaderEquipment.Empty,
            WorldInventory.Empty,
            PendingLeaderUpgrades: 0,
            BattlesWon: 0);
        ScenarioConfiguration configuration = new([new ScenarioPlayerConfiguration(WorldRace.Undead, LordCategory.Warrior, new WorldObjectVariant(1), null, LeaderName: "")], WorldDifficulty.Hard, leader, ModId: null);

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Create(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables(), configuration);

        Assert.That(FormatRaceLeaders(scenario.State, definitions), Is.EqualTo([
            "S200KC0001 Undead G000UU0096 level 10 hp 285 xp 0 upgrades 0",
            "S200KC0005 Dwarf G000UU0047 level 2 hp 150 xp 40 upgrades 1",
            "S200KC0006 Undead G000UU0097 level 1 hp 90 xp 0 upgrades 0"
        ]));
    }

    [Test]
    public void LoadLandmarksTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([file.Tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        WorldState state = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()).State;

        Assert.That(state.Landmarks.Values, Is.EqualTo([
            new WorldLandmark(new WorldLandmarkId("S200MM0000"), new WorldLandmarkDefinitionId("G000MG0004"), new WorldFootprint(new WorldPosition(24, 14), 1, 1), new ScenarioTextId("S200MM0000:DESC_TXT:0")),
            new WorldLandmark(new WorldLandmarkId("S200MM0001"), new WorldLandmarkDefinitionId("G000MG0008"), new WorldFootprint(new WorldPosition(28, 4), 3, 3), new ScenarioTextId("S200MM0001:DESC_TXT:0")),
            new WorldLandmark(new WorldLandmarkId("S200MM0002"), new WorldLandmarkDefinitionId("G000MG0046"), new WorldFootprint(new WorldPosition(12, 22), 2, 2), NameTextId: null)
        ]));
    }

    [Test]
    public void LoadToolsetEventConditionsTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([file.Tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables());

        Assert.That(scenario.Provider.GetEvent(new ScenarioEventId("S200EV0009")), Is.EqualTo(new ScenarioEventDefinition(
            new ScenarioEventId("S200EV0009"),
            [WorldRace.Dwarf, WorldRace.Undead],
            [WorldRace.Human],
            [
                new ScenarioEventFrequencyCondition(2),
                new ScenarioEventVariableInRangeCondition(
                    new ScenarioVariableRange(new ScenarioVariableId(1), Min: 0, Max: 10),
                    new ScenarioVariableClause(ScenarioVariableOperator.And, new ScenarioVariableRange(new ScenarioVariableId(0), Min: 1, Max: 3))),
                new ScenarioEventTransformingLandCondition(60),
                new ScenarioEventDiplomacyRelationsCondition(new WorldPlayerId(2), new WorldPlayerId(3), WorldRelationLevel.Neutral),
                new ScenarioEventAllianceCondition(new WorldPlayerId(2), new WorldPlayerId(3)),
                new ScenarioEventOwningResourceCondition(new WorldResourceSet(300, 0, 0, 50, 0, 0), AtLeast: true),
                new ScenarioEventGameModeCondition(ScenarioEventGameMode.SinglePlayer),
                new ScenarioEventPlayerTypeCondition(IsAi: false),
                new ScenarioEventVariableComparisonCondition(new ScenarioVariableId(0), new ScenarioVariableId(1), ScenarioVariableComparisonType.LessOrEqual),
                new ScenarioEventScriptCondition(
                    "local loc = scenario:getLocation('S417LO0000')\nif loc == nil then\n    return false\nend\nlocal pos = loc.position\nlocal r = math.floor(loc.radius / 2)\nfor x = pos.x - r, pos.x + r do\n    for y = pos.y - r, pos.y + r do\n        local stack = scenario:getStack(x, y)\n        if stack ~= nil and stack.owner.race == Race.Human then\n            return true\n        end\n    end\nend\nreturn false",
                    "A human stack stands at the crossing")
            ],
            [
                new ScenarioEventPopupEffect(
                    new ScenarioTextId("S200EV0009:POPUP_TXT:0"),
                    ScenarioEventPopupAudience.AllPlayers,
                    PortraitId: null,
                    IsPortraitLeft: false,
                    IsPortraitTriggerer: false)
            ],
            Enabled: false,
            OccurOnce: false,
            Chance: 50,
            Order: 2)));
    }

    [Test]
    public void LoadHotseatGameModeTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioEventConditions = [.. file.Tables.ScenarioEventConditions.Select(condition => condition with { Mode = 1 })]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables());

        Assert.That(scenario.Provider.GetEvent(new ScenarioEventId("S200EV0009")), Is.EqualTo(new ScenarioEventDefinition(
            new ScenarioEventId("S200EV0009"),
            [WorldRace.Dwarf, WorldRace.Undead],
            [WorldRace.Human],
            [
                new ScenarioEventFrequencyCondition(2),
                new ScenarioEventVariableInRangeCondition(
                    new ScenarioVariableRange(new ScenarioVariableId(1), Min: 0, Max: 10),
                    new ScenarioVariableClause(ScenarioVariableOperator.And, new ScenarioVariableRange(new ScenarioVariableId(0), Min: 1, Max: 3))),
                new ScenarioEventTransformingLandCondition(60),
                new ScenarioEventDiplomacyRelationsCondition(new WorldPlayerId(2), new WorldPlayerId(3), WorldRelationLevel.Neutral),
                new ScenarioEventAllianceCondition(new WorldPlayerId(2), new WorldPlayerId(3)),
                new ScenarioEventOwningResourceCondition(new WorldResourceSet(300, 0, 0, 50, 0, 0), AtLeast: true),
                new ScenarioEventGameModeCondition(ScenarioEventGameMode.Hotseat),
                new ScenarioEventPlayerTypeCondition(IsAi: false),
                new ScenarioEventVariableComparisonCondition(new ScenarioVariableId(0), new ScenarioVariableId(1), ScenarioVariableComparisonType.LessOrEqual),
                new ScenarioEventScriptCondition(
                    "local loc = scenario:getLocation('S417LO0000')\nif loc == nil then\n    return false\nend\nlocal pos = loc.position\nlocal r = math.floor(loc.radius / 2)\nfor x = pos.x - r, pos.x + r do\n    for y = pos.y - r, pos.y + r do\n        local stack = scenario:getStack(x, y)\n        if stack ~= nil and stack.owner.race == Race.Human then\n            return true\n        end\n    end\nend\nreturn false",
                    "A human stack stands at the crossing")
            ],
            [
                new ScenarioEventPopupEffect(
                    new ScenarioTextId("S200EV0009:POPUP_TXT:0"),
                    ScenarioEventPopupAudience.AllPlayers,
                    PortraitId: null,
                    IsPortraitLeft: false,
                    IsPortraitTriggerer: false)
            ],
            Enabled: false,
            OccurOnce: false,
            Chance: 50,
            Order: 2)));
    }

    [Test]
    public void LoadOnlineGameModeTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioEventConditions = [.. file.Tables.ScenarioEventConditions.Select(condition => condition with { Mode = 2 })]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);

        Assert.That(
            () => ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Event condition 'S200EV0009' (GameMode) has an unsupported game mode."));
    }

    [Test]
    public void LoadUnknownVariableComparisonTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioEventConditions = [.. file.Tables.ScenarioEventConditions.Select(condition => condition with { Comparison = 6 })]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);

        Assert.That(
            () => ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Event condition 'S200EV0009' (VariableComparison) has an unexpected comparison."));
    }

    [Test]
    public void LoadUnknownComparedVariableTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioEventConditions = [.. file.Tables.ScenarioEventConditions.Select(condition => condition with { Variable2 = 2 })]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);

        Assert.That(
            () => ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Event condition 'S200EV0009' (VariableComparison) has an unexpected variable."));
    }

    [Test]
    public void LoadMissingResourceTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioEventConditions = [.. file.Tables.ScenarioEventConditions.Select(condition => condition with { Bank = null })]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);

        Assert.That(
            () => ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Event condition 'S200EV0009' (OwningResource) is missing a required field."));
    }

    [Test]
    public void LoadSitesTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([file.Tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        WorldState state = ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()).State;

        WorldSite[] expectedSites =
        [
            new WorldMerchantSite(
                new WorldSiteId("S200SI0000"),
                new WorldFootprint(new WorldPosition(26, 20), 3, 3),
                Variant: new WorldObjectVariant(0),
                TitleTextId: new ScenarioTextId("S200SI0000:TXT_TITLE:0"),
                GreetingTextId: new ScenarioTextId("S200SI0000:TXT_DESC:0"),
                [
                    new WorldMerchantItem(new ItemDefinitionId("G000IG0001"), 2),
                    new WorldMerchantItem(new ItemDefinitionId("G000IG0005"), 5),
                    new WorldMerchantItem(new ItemDefinitionId("G000IG5002"), 1)
                ],
                VisitorIds: [],
                AiPriority: 3),
            new WorldMageSite(
                new WorldSiteId("S200SI0001"),
                new WorldFootprint(new WorldPosition(6, 36), 3, 3),
                Variant: new WorldObjectVariant(1),
                TitleTextId: new ScenarioTextId("S200SI0001:TXT_TITLE:0"),
                GreetingTextId: new ScenarioTextId("S200SI0001:TXT_DESC:0"),
                [
                    new WorldSpellDefinitionId("G000SS0001"),
                    new WorldSpellDefinitionId("G000SS0007")
                ],
                VisitorIds: [],
                AiPriority: 2),
            new WorldTrainerSite(
                new WorldSiteId("S200SI0002"),
                new WorldFootprint(new WorldPosition(14, 6), 3, 3),
                Variant: new WorldObjectVariant(2),
                TitleTextId: new ScenarioTextId("S200SI0002:TXT_TITLE:0"),
                GreetingTextId: new ScenarioTextId("S200SI0002:TXT_DESC:0"),
                VisitorIds: [],
                AiPriority: 3),
            new WorldMercenarySite(
                new WorldSiteId("S200SI0003"),
                new WorldFootprint(new WorldPosition(38, 22), 3, 3),
                Variant: new WorldObjectVariant(0),
                TitleTextId: new ScenarioTextId("S200SI0003:TXT_TITLE:0"),
                GreetingTextId: new ScenarioTextId("S200SI0003:TXT_DESC:0"),
                [
                    new WorldMercenaryUnit(new UnitDefinitionId("G000UU5003"), 1, IsUnique: false),
                    new WorldMercenaryUnit(new UnitDefinitionId("G000UU5015"), 2, IsUnique: true)
                ],
                VisitorIds: [],
                AiPriority: 3),
            new WorldMarketSite(
                new WorldSiteId("S200SI0004"),
                new WorldFootprint(new WorldPosition(16, 40), 3, 3),
                Variant: new WorldObjectVariant(0),
                TitleTextId: new ScenarioTextId("S200SI0004:TXT_TITLE:0"),
                GreetingTextId: new ScenarioTextId("S200SI0004:TXT_DESC:0"),
                new WorldResourceSet(Gold: 500, DeathMana: 0, RuneMana: 100, LifeMana: 0, InfernalMana: 0, GroveMana: 0),
                InfiniteResources: [WorldResourceType.InfernalMana],
                VisitorIds: [],
                AiPriority: 3)
        ];

        Assert.That(state.Sites.Values, Is.EqualTo(expectedSites));
    }

    [Test]
    public void LoadUnknownInfiniteResourceTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioSites = [.. file.Tables.ScenarioSites.Select(site => site with { Infinite = 64 })]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);

        Assert.That(
            () => ScenarioLoader.Load(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables()),
            Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Unexpected data in site 'S200SI0004'."));
    }

    [Test]
    public void LoadEmptyCapitalStartingLeaderTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioStacks =
            [
                .. file.Tables.ScenarioStacks.Where(stack => stack.StackId != new Db.Id("S200KC0001"))
            ]
        };

        ScenarioConfiguration configuration = new([new ScenarioPlayerConfiguration(WorldRace.Undead, LordCategory.Warrior, new WorldObjectVariant(1), new UnitDefinitionId("G000UU0096"), LeaderName: "Hero")], WorldDifficulty.Hard, Leader: null, ModId: null);

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Create(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables(), configuration);

        Assert.That(FormatRaceLeaders(scenario.State, definitions), Is.EqualTo([
            "S200KC0000 Dwarf G000UU0044 level 1 hp 225 xp 0 upgrades 0",
            "S200KC0005 Dwarf G000UU0047 level 2 hp 150 xp 40 upgrades 1",
            "S200KC0006 Undead G000UU0097 level 1 hp 90 xp 0 upgrades 0"
        ]));
    }

    [Test]
    public void LoadEmptyCapitalLeaderTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioStacks =
            [
                .. file.Tables.ScenarioStacks.Where(stack => stack.StackId != new Db.Id("S200KC0001"))
            ]
        };

        ScenarioLeader leader = new(
            new WorldUnit(new WorldUnitId("Hero"), new UnitDefinitionId("G000UU0096"), Hitpoints: 150, Experience: 0, Level: 10, [], Name: null, IsTypeLocked: false),
            LeaderEquipment.Empty,
            WorldInventory.Empty,
            PendingLeaderUpgrades: 0,
            BattlesWon: 0);
        ScenarioConfiguration configuration = new([new ScenarioPlayerConfiguration(WorldRace.Undead, LordCategory.Warrior, new WorldObjectVariant(1), null, LeaderName: "")], WorldDifficulty.Hard, leader, ModId: null);

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IGameDefinitionProvider definitions = new GameDefinitionProvider(globalDb, modId: null);
        Scenario scenario = ScenarioLoader.Create(globalDb, scenarioDb, campaignDb, new ScenarioId("S200SC0000"), definitions, new GlobalVariables(), configuration);

        UnitGrid<WorldUnit> expectedUnits = new UnitGrid<WorldUnit>.Builder()
            .Place(new WorldUnit(new WorldUnitId("Unit0001"), new UnitDefinitionId("G000UU0096"), Hitpoints: 285, Experience: 0, Level: 10, [new UnitModifier(new UnitModifierDefinitionId("g000um6001"), RemainingTurns: null) { Source = UnitModifierSource.Fortification }], Name: null, IsTypeLocked: false), GridPosition.FrontCenter, false)
            .Build();

        Assert.That(FormatRaceLeaders(scenario.State, definitions), Is.EqualTo([
            "S200KC0000 Dwarf G000UU0044 level 3 hp 255 xp 0 upgrades 2",
            "S200KC0005 Dwarf G000UU0047 level 2 hp 150 xp 40 upgrades 1",
            "S200KC0006 Undead G000UU0097 level 1 hp 90 xp 0 upgrades 0",
            "Stack0001 Undead G000UU0096 level 10 hp 285 xp 0 upgrades 0"
        ]));
        Assert.That(scenario.State.Stacks[new WorldStackId("Stack0001")], Is.EqualTo(new WorldStack(
            new WorldStackId("Stack0001"),
            new WorldPlayerId(3),
            new WorldPosition(45, 45),
            WorldStackDirection.South,
            expectedUnits,
            MovementPoints: 29,
            WorldInventory.Empty,
            LeaderEquipment.Empty,
            new WorldSubraceId("S200SR0002"),
            AiPriority: 3,
            AiIgnore: false,
            Concealed: false,
            WorldStackOrder.Normal.Instance,
            ExpirationTurn: null,
            PendingLeaderUpgrades: 0,
            BattlesWon: 0,
            SourceTemplateId: null)));
    }

    [Test]
    public void EnumerateEmptyCapitalTest()
    {
        using FileStream stream = File.OpenRead(TestScenarios.GreywaterCrossingPath);

        ScenarioFile file = ScenarioFileLoader.Load(stream, TestScenarios.Encoding, new Db.ScenarioId("S200SC0000"));
        ScenarioFileTables tables = file.Tables with
        {
            ScenarioStacks =
            [
                .. file.Tables.ScenarioStacks.Where(stack => stack.StackId != new Db.Id("S200KC0001"))
            ],
            ScenarioFortifications =
            [
                .. file.Tables.ScenarioFortifications.Select(fortification => fortification.Stack == new Db.Id("S200KC0001") ? fortification with { Stack = null } : fortification)
            ]
        };

        GlobalDatabase globalDb = GlobalDatabaseLoader.Load(GameDataCommon.Path);
        CampaignDatabase campaignDb = CampaignDatabaseLoader.Load(GameDataCommon.Path);
        ScenarioDatabase scenarioDb = ScenarioFileDatabaseLoader.Load([tables]);
        IReadOnlyList<ScenarioCampaign> campaigns = ScenarioLoader.EnumerateCampaigns(globalDb, scenarioDb, campaignDb);

        ScenarioCampaign campaign = campaigns[0];

        Assert.That(campaign.Scenarios.Select(scenario => scenario.EmptyCapitalRaces), Is.EqualTo(new[] { new[] { WorldRace.Undead } }));
    }
}
