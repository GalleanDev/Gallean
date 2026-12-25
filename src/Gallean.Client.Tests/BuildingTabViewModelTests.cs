using System.Collections.Immutable;
using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class BuildingTabViewModelTests
{
    private static WorldPlayerBuildingDefinition BuildingDefinition(
        WorldPlayerBuildingDefinitionId id,
        string name,
        WorldPlayerBuildingDefinitionId? requiredId,
        UnitBranch? unitBranch,
        int level,
        WorldResourceSet cost,
        ImmutableArray<UnitDefinitionId> unitIds)
    {
        return new WorldPlayerBuildingDefinition(
            Id: id,
            NameTextId: new GlobalTextId(name),
            DescriptionTextId: new GlobalTextId("description"),
            RequiredId: requiredId,
            Category: WorldPlayerBuildingCategory.Unit,
            UnitBranch: unitBranch,
            IsSideshow: false,
            Level: level,
            Cost: cost,
            UnitIds: unitIds);
    }

    private static IReadOnlyList<string> FormatGraph(BuildingTabViewModel screen)
    {
        BuildingGraphViewModel graph = screen.Graph;
        List<string> rows = [$"hub {graph.HubRadiusX:F2}x{graph.HubRadiusY:F2} size {graph.HubSize:F2} projection {graph.ProjectionY:F2} | extent {graph.ExtentX:F2}x{graph.ExtentY:F2}"];

        foreach (BuildingRingViewModel ring in graph.Rings)
        {
            rows.Add($"ring {ring.Title} {ring.Radius:F2}");
        }

        foreach (BuildingNodeViewModel node in graph.Nodes)
        {
            rows.Add($"{FormatSelection(node.IsSelected)}{FormatBranch(node)}{FormatRoot(node)} ({node.X:F2}, {node.Y:F2}): {FormatNode(node)} | {WorldResourceFormatter.Format(node.Cost)}");
        }

        foreach (BuildingLink link in graph.Links)
        {
            rows.Add($"{link.From.Name} -> {link.To.Name} | {link.Type}");
        }

        return rows;
    }

    private static string FormatBranch(BuildingNodeViewModel node)
    {
        return node.Branch is null ? "Common" : node.Branch.Type.ToString();
    }

    private static string FormatRoot(BuildingNodeViewModel node)
    {
        return node.IsBranchRoot ? " root" : string.Empty;
    }

    private static IReadOnlyList<string> FormatDetails(BuildingTabViewModel screen)
    {
        BuildingNodeViewModel selected = Assert.NotNull(screen.SelectedBuilding);
        List<string> rows = [$"{FormatNode(selected)} | {selected.LevelText} | {WorldResourceFormatter.Format(selected.Cost)} | {FormatOffer(selected.Offer)} | {selected.PortraitKey}"];

        if (selected.LockedText is not null)
        {
            rows.Add(selected.LockedText.Text);
        }

        JoinStringBuilder selectionLocked = new(", ");

        foreach (BuildingNodeViewModel node in screen.Graph.Nodes)
        {
            if (node.IsSelectionLocked)
            {
                selectionLocked.Add(node.Name);
            }
        }

        if (selectionLocked.Count > 0)
        {
            rows.Add($"selection-locked: {selectionLocked}");
        }

        rows.Add($"details: {FormatDetailsSource(selected)}");

        if (selected.SecondaryUnit is not null)
        {
            rows.Add($"secondary: {selected.SecondaryUnit.FaceKey} | details: {FormatDetailsSource(selected.SecondaryUnit)}");
        }

        return rows;
    }

    private static string FormatDetailsSource(IDetailsSource source)
    {
        if (source.DetailsContent is BuildingDetailsViewModel building)
        {
            return $"{building.Name} | {building.IconKey} | {building.Description.Text}";
        }
        else
        {
            return Assert.IsOfType<UnitDetailsViewModel>(source.DetailsContent).Name;
        }
    }

    private static string FormatOffer(OfferStatusViewModel offer)
    {
        if (offer.UnavailableReason is not null)
        {
            return $"reason: {offer.UnavailableReason}";
        }
        else if (Assert.NotNull(offer.Price).IsUnaffordable)
        {
            return "short";
        }
        else
        {
            return "affordable";
        }
    }

    private static string FormatNode(BuildingNodeViewModel node)
    {
        JoinStringBuilder units = new(", ");

        foreach (BuildingUnitViewModel unit in node.Units)
        {
            units.Add(unit.Name);
        }

        return $"{node.Name} | {FormatStatus(node)} | {units}";
    }

    private static string FormatStatus(BuildingNodeViewModel node)
    {
        return node.Status switch
        {
            BuildingStatus.Constructible => "constructible",
            BuildingStatus.Built => "built",
            BuildingStatus.BranchLocked => $"branch-locked: {node.StatusText}",
            BuildingStatus.MissingPrerequisite => $"missing: {node.StatusText}",
            BuildingStatus.ScenarioLocked => $"scenario-locked: {node.StatusText}",
            BuildingStatus.Unavailable => $"unavailable: {node.StatusText}"
        };
    }

    private static string FormatSelection(bool isSelected)
    {
        return isSelected ? "*" : string.Empty;
    }

    [Test]
    public void TreeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldResourceSet cost = new(100, 0, 0, 0, 0, 0);
        WorldPlayerBuildingDefinitionId stableId = new("bb01");
        WorldPlayerBuildingDefinitionId imperialStableId = new("bb02");
        WorldPlayerBuildingDefinitionId shrineId = new("bb03");
        WorldPlayerBuildingDefinitionId holyStatueId = new("bb04");
        WorldPlayerBuildingDefinitionId chapelId = new("bb05");
        WorldPlayerBuildingDefinitionId fountainId = new("bb06");
        WorldPlayerBuildingDefinitionId dungeonId = new("bb07");
        WorldPlayerBuildingDefinitionId tortureChamberId = new("bb08");
        WorldPlayerBuildingDefinitionId magistrateId = new("bb09");
        WorldPlayerBuildingDefinitionId libraryId = new("bb12");
        WorldPlayerBuildingDefinitionId ruinedTempleId = new("bb22");
        WorldPlayerBuildingDefinitionId templeId = new("bb23");
        WorldPlayerBuildingDefinitionId citadelId = new("bb30");

        UnitDefinition squire = TestHelpers.SimpleUnitDefinition("Squire", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            NameTextId = new GlobalTextId("Squire")
        };

        UnitDefinition knight = TestHelpers.SimpleUnitDefinition("Knight", maxHitpoints: 150, initiative: 50, damage: 40) with
        {
            NameTextId = new GlobalTextId("Knight"),
            PreviousUnitId = squire.Id
        };

        UnitDefinition apprentice = TestHelpers.SimpleUnitDefinition("Apprentice", maxHitpoints: 35, initiative: 40, damage: 15) with
        {
            NameTextId = new GlobalTextId("Apprentice")
        };

        UnitDefinition mage = TestHelpers.SimpleUnitDefinition("Mage", maxHitpoints: 65, initiative: 40, damage: 30) with
        {
            NameTextId = new GlobalTextId("Mage"),
            PreviousUnitId = apprentice.Id
        };

        UnitDefinition paladin = TestHelpers.SimpleUnitDefinition("Paladin", maxHitpoints: 100, initiative: 50, damage: 35) with
        {
            NameTextId = new GlobalTextId("Paladin")
        };

        UnitDefinition holyAvenger = TestHelpers.SimpleUnitDefinition("HolyAvenger", maxHitpoints: 150, initiative: 50, damage: 50) with
        {
            NameTextId = new GlobalTextId("Holy Avenger")
        };

        UnitDefinition titan = TestHelpers.SimpleUnitDefinition("Titan", maxHitpoints: 300, initiative: 40, damage: 75) with
        {
            NameTextId = new GlobalTextId("Titan"),
            RequiredBuildingId = ruinedTempleId
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(5000, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings(
                [
                    stableId,
                    imperialStableId,
                    shrineId,
                    holyStatueId,
                    chapelId,
                    fountainId,
                    dungeonId,
                    tortureChamberId,
                    magistrateId,
                    libraryId,
                    ruinedTempleId,
                    templeId
                ],
                [stableId, imperialStableId])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior) with
            {
                BuildingIds = [stableId, imperialStableId, shrineId, holyStatueId, chapelId, fountainId, dungeonId, tortureChamberId, magistrateId, libraryId, ruinedTempleId, templeId, citadelId]
            })
            .WithPlayer(player)
            .WithDefinition(BuildingDefinition(citadelId, "Citadel", holyStatueId, UnitBranch.Fighter, 6, cost, []))
            .WithDefinition(BuildingDefinition(stableId, "Stable", null, UnitBranch.Fighter, 2, cost, [knight.Id]))
            .WithDefinition(BuildingDefinition(imperialStableId, "Imperial Stable", stableId, UnitBranch.Fighter, 3, cost, []))
            .WithDefinition(BuildingDefinition(shrineId, "Shrine", imperialStableId, UnitBranch.Fighter, 4, cost, [paladin.Id]))
            .WithDefinition(BuildingDefinition(holyStatueId, "Holy Statue", shrineId, UnitBranch.Fighter, 5, cost, [holyAvenger.Id]))
            .WithDefinition(BuildingDefinition(chapelId, "Chapel", shrineId, UnitBranch.Fighter, 5, cost, []))
            .WithDefinition(BuildingDefinition(fountainId, "Fountain of Life", imperialStableId, UnitBranch.Fighter, 4, cost, []))
            .WithDefinition(BuildingDefinition(dungeonId, "Dungeon", null, UnitBranch.Fighter, 2, cost, []))
            .WithDefinition(BuildingDefinition(tortureChamberId, "Torture Chamber", dungeonId, UnitBranch.Fighter, 3, cost, []))
            .WithDefinition(BuildingDefinition(magistrateId, "Magistrate", tortureChamberId, UnitBranch.Fighter, 4, cost, []))
            .WithDefinition(BuildingDefinition(libraryId, "Library", null, UnitBranch.Mage, 2, cost, [mage.Id]))
            .WithDefinition(BuildingDefinition(ruinedTempleId, "Ruined Temple", libraryId, UnitBranch.Mage, 3, cost, [titan.Id]) with { IsSideshow = true })
            .WithDefinition(BuildingDefinition(templeId, "Temple", null, null, 2, cost, []))
            .WithDefinition(squire)
            .WithDefinition(knight)
            .WithDefinition(apprentice)
            .WithDefinition(mage)
            .WithDefinition(paladin)
            .WithDefinition(holyAvenger)
            .WithDefinition(titan)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, owner => new BuildingTabViewModel(gameModel, gameViewModel, owner));
        BuildingTabViewModel screen = Assert.IsOfType<BuildingTabViewModel>(management.Tab);

        Assert.That(
            FormatGraph(screen),
            Is.EqualTo([
                "hub 1.70x1.90 size 0.00 projection 0.80 | extent 9.50x7.72",
                "ring Tier 1 2.65",
                "ring Tier 2 3.90",
                "ring Tier 3 5.15",
                "ring Tier 4 6.40",
                "ring Tier 5 7.65",
                "ring Tier 6 8.90",
                "Common (0.00, 0.00): Temple | constructible |  | 100 gold",
                "Fighter root (-1.77, -1.58): Squire | built | Squire | 0 gold",
                "Fighter (-3.05, -1.94): Stable | built | Knight | 100 gold",
                "Fighter (-4.03, -2.56): Imperial Stable | built |  | 100 gold",
                "Fighter (-5.60, -2.48): Shrine | constructible | Paladin | 100 gold",
                "Fighter (-7.21, -2.04): Holy Statue | missing: Requires Shrine | Holy Avenger | 100 gold",
                "Fighter (-8.39, -2.38): Citadel | scenario-locked: Not available in this quest |  | 100 gold",
                "Fighter (-5.99, -3.81): Chapel | missing: Requires Shrine |  | 100 gold",
                "Fighter (-3.44, -4.32): Fountain of Life | constructible |  | 100 gold",
                "Fighter (-0.91, -3.03): Dungeon | branch-locked: Branch closed |  | 100 gold",
                "Fighter (-1.20, -4.01): Torture Chamber | branch-locked: Branch closed |  | 100 gold",
                "Fighter (-1.49, -4.98): Magistrate | branch-locked: Branch closed |  | 100 gold",
                "Mage root (-1.77, 1.58): Apprentice | built | Apprentice | 0 gold",
                "Mage (-2.61, 2.32): Library | constructible | Mage | 100 gold",
                "Mage (-3.45, 3.06): Ruined Temple | missing: Requires Library | Titan | 100 gold",
                "Squire -> Stable | Upgrade",
                "Stable -> Imperial Stable | Upgrade",
                "Imperial Stable -> Shrine | Upgrade",
                "Shrine -> Holy Statue | Upgrade",
                "Holy Statue -> Citadel | Upgrade",
                "Shrine -> Chapel | Upgrade",
                "Imperial Stable -> Fountain of Life | Upgrade",
                "Squire -> Dungeon | Upgrade",
                "Dungeon -> Torture Chamber | Upgrade",
                "Torture Chamber -> Magistrate | Upgrade",
                "Apprentice -> Library | Upgrade",
                "Library -> Ruined Temple | Requirement"
            ]));

        Assert.That(screen.SelectedBuilding, Is.Null);
        Assert.That(screen.ConstructCommand.CanExecute(null), Is.False);

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[4]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Shrine | constructible | Paladin | Tier 4 | 100 gold | affordable | unit-face/paladin",
                "Permanently locks out Fountain of Life",
                "selection-locked: Fountain of Life",
                "details: Paladin"
            ]));

        Assert.That(
            screen.Graph.Nodes[4].LockedText,
            Is.EqualTo(new TextSpans([
                new TextSpan("Permanently locks out Fountain of Life", TextStyle.None)
            ])));
        Assert.That(screen.Graph.Nodes[4].IsSelected, Is.True);
        Assert.That(screen.ConstructCommand.CanExecute(null), Is.True);

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[13]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Library | constructible | Mage | Tier 2 | 100 gold | affordable | unit-face/mage",
                "details: Mage"
            ]));

        Assert.That(screen.Graph.Nodes[4].IsSelected, Is.False);
        Assert.That(screen.Graph.Nodes[13].IsSelected, Is.True);

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[14]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Ruined Temple | missing: Requires Library | Titan | Tier 3 | 100 gold | reason: Requires Library | unit-face/titan",
                "details: Titan"
            ]));

        Assert.That(screen.ConstructCommand.CanExecute(null), Is.False);

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[10]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Torture Chamber | branch-locked: Branch closed |  | Tier 3 | 100 gold | reason: Branch closed | building-icon/bb08",
                "details: Torture Chamber | building-icon/bb08 | description"
            ]));

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[6]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Citadel | scenario-locked: Not available in this quest |  | Tier 6 | 100 gold | reason: Not available in this quest | building-icon/bb30",
                "details: Citadel | building-icon/bb30 | description"
            ]));

        Assert.That(screen.ConstructCommand.CanExecute(null), Is.False);

        screen.ClearSelectionCommand.Execute(null);

        Assert.That(screen.SelectedBuilding, Is.Null);
        Assert.That(screen.Graph.Nodes[10].IsSelected, Is.False);
    }

    [Test]
    public async Task ConstructBuildingTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldResourceSet cost = new(100, 0, 0, 0, 0, 0);
        WorldPlayerBuildingDefinitionId barracksId = new("Barracks");
        WorldPlayerBuildingDefinitionId advancedBarracksId = new("AdvancedBarracks");
        WorldPlayerBuildingDefinitionId mageGuildId = new("MageGuild");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([barracksId, advancedBarracksId, mageGuildId], [])
        };

        UnitDefinition fighter = TestHelpers.SimpleUnitDefinition("Fighter", maxHitpoints: 120, initiative: 50, damage: 25) with
        {
            NameTextId = new GlobalTextId("Fighter")
        };

        UnitDefinition zombie = TestHelpers.SimpleUnitDefinition("Zombie", maxHitpoints: 170, initiative: 50, damage: 40) with
        {
            NameTextId = new GlobalTextId("Zombie"),
            PreviousUnitId = fighter.Id
        };

        UnitDefinition templar = TestHelpers.SimpleUnitDefinition("Templar", maxHitpoints: 220, initiative: 50, damage: 60) with
        {
            NameTextId = new GlobalTextId("Templar"),
            PreviousUnitId = zombie.Id
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(BuildingDefinition(barracksId, "Barracks", null, UnitBranch.Fighter, 2, cost, [zombie.Id]))
            .WithDefinition(BuildingDefinition(advancedBarracksId, "Advanced barracks", barracksId, UnitBranch.Fighter, 3, cost, [templar.Id]))
            .WithDefinition(BuildingDefinition(mageGuildId, "Mage guild", null, null, 1, cost, []))
            .WithDefinition(fighter)
            .WithDefinition(zombie)
            .WithDefinition(templar)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, owner => new BuildingTabViewModel(gameModel, gameViewModel, owner));
        BuildingTabViewModel screen = Assert.IsOfType<BuildingTabViewModel>(management.Tab);

        Assert.That(
            FormatGraph(screen),
            Is.EqualTo([
                "hub 1.70x1.90 size 0.00 projection 0.80 | extent 5.75x4.72",
                "ring Tier 1 2.65",
                "ring Tier 2 3.90",
                "ring Tier 3 5.15",
                "Common (0.00, 0.00): Mage guild | constructible |  | 100 gold",
                "Fighter root (-1.77, -1.58): Fighter | built | Fighter | 0 gold",
                "Fighter (-2.61, -2.32): Barracks | constructible | Zombie | 100 gold",
                "Fighter (-3.45, -3.06): Advanced barracks | missing: Requires Barracks | Templar | 100 gold",
                "Fighter -> Barracks | Upgrade",
                "Barracks -> Advanced barracks | Upgrade"
            ]));

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[2]);

        await screen.ConstructCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Players[player.Id].Buildings.Acquired, Is.EqualTo([barracksId]));
        Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Info, IconMoniker.Buildings, "Building constructed", "Barracks")));
        Assert.That(screen.SelectedBuilding, Is.Null);

        Assert.That(
            FormatGraph(screen),
            Is.EqualTo([
                "hub 1.70x1.90 size 0.00 projection 0.80 | extent 5.75x4.72",
                "ring Tier 1 2.65",
                "ring Tier 2 3.90",
                "ring Tier 3 5.15",
                "Common (0.00, 0.00): Mage guild | unavailable: You have already constructed a building this turn |  | 100 gold",
                "Fighter root (-1.77, -1.58): Fighter | built | Fighter | 0 gold",
                "Fighter (-2.61, -2.32): Barracks | built | Zombie | 100 gold",
                "Fighter (-3.45, -3.06): Advanced barracks | unavailable: You have already constructed a building this turn | Templar | 100 gold",
                "Fighter -> Barracks | Upgrade",
                "Barracks -> Advanced barracks | Upgrade"
            ]));

        Assert.That(screen.ConstructCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void InsufficientResourcesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldPlayerBuildingDefinitionId mageGuildId = new("MageGuild");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Buildings = new WorldPlayerBuildings([mageGuildId], [])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(BuildingDefinition(mageGuildId, "Mage guild", null, null, 1, new WorldResourceSet(200, 0, 0, 0, 0, 0), []))
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, owner => new BuildingTabViewModel(gameModel, gameViewModel, owner));
        BuildingTabViewModel screen = Assert.IsOfType<BuildingTabViewModel>(management.Tab);

        Assert.That(
            FormatGraph(screen),
            Is.EqualTo([
                "hub 1.70x1.90 size 0.00 projection 0.80 | extent 2.30x2.50",
                "Common (0.00, 0.00): Mage guild | unavailable: Not enough resources |  | 200 gold"
            ]));

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[0]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Mage guild | unavailable: Not enough resources |  | Building | 200 gold | reason: Not enough resources | building-icon/mageguild",
                "details: Mage guild | building-icon/mageguild | description"
            ]));

        Assert.That(screen.ConstructCommand.CanExecute(null), Is.False);
    }

    [Test]
    public async Task CapitalConstructBuildingTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);
        WorldResourceSet cost = new(100, 0, 0, 0, 0, 0);
        WorldPlayerBuildingDefinitionId towerId = new("G000BB0012");
        WorldPlayerBuildingDefinitionId hallId = new("G000BB0023");

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([towerId, hallId], [hallId])
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);

        WorldRaceDefinition raceDefinition = new(
            Race: WorldRace.Human,
            NameTextId: new GlobalTextId("Human"),
            Income: WorldResourceSet.Empty,
            NativeTerrain: WorldMapTerrain.Human,
            IsPlayable: true,
            CapitalRegeneration: 35,
            CapitalProtectionModifierId: null,
            Cities: [],
            Leaders: [leaderDefinition.Id],
            Units: [soldierDefinition.Id],
            MaleLeaderNameCount: 0,
            FemaleLeaderNameCount: 0);

        WorldCapitalSceneDefinition capitalScene = new(
            WorldRace.Human,
            [
                new WorldCapitalSceneLayer.Background(0),
                new WorldCapitalSceneLayer.Background(1),
                new WorldCapitalSceneLayer.Animation(0),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0012")),
                new WorldCapitalSceneLayer.Background(2),
                new WorldCapitalSceneLayer.Animation(1),
                new WorldCapitalSceneLayer.Building(new WorldPlayerBuildingDefinitionId("G000BB0023"))
            ]);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(soldier, GridPosition.FrontCenter, false)
                .Build());

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(BuildingDefinition(towerId, "Tower", null, null, 1, cost, []))
            .WithDefinition(BuildingDefinition(hallId, "Hall", null, null, 1, cost, []))
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(capitalScene)
            .WithRace(raceDefinition)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel cityManagement = new(gameModel, gameViewModel, ManagementScreenType.City, null, ScreenMusic.Keep, null, owner => new CityTabViewModel(gameModel, gameViewModel, owner, capital.Id));
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, owner => new BuildingTabViewModel(gameModel, gameViewModel, owner));
        CityTabViewModel city = Assert.IsOfType<CityTabViewModel>(cityManagement.Tab);
        BuildingTabViewModel screen = Assert.IsOfType<BuildingTabViewModel>(management.Tab);

        Assert.That(
            FormatGraph(screen),
            Is.EqualTo([
                "hub 1.90x1.90 size 0.00 projection 0.80 | extent 2.50x2.50",
                "Common (-0.80, 0.00): Tower | constructible |  | 100 gold",
                "Common (0.80, 0.00): Hall | built |  | 100 gold"
            ]));

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[0]);

        await screen.ConstructCommand.ExecuteAsync(null);

        Assert.That(management.Tab, Is.SameAs(screen));
        Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Info, IconMoniker.Buildings, "Building constructed", "Tower")));
        Assert.That(screen.IsUiVisible, Is.False);

        CapitalSceneViewModel scene = Assert.NotNull(screen.CapitalScene);

        Assert.That(scene.Layers, Is.EqualTo([
            new CapitalSceneLayerViewModel(
                new AssetSpriteKey.CapitalBackground(WorldRace.Human, 0) { ModId = null },
                AnimationKey: null,
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                new AssetSpriteKey.CapitalBackground(WorldRace.Human, 1) { ModId = null },
                AnimationKey: null,
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                SpriteKey: null,
                AnimationKey: new AssetAnimationKey.CapitalBackgroundOverlay(WorldRace.Human, 0) { ModId = null },
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                SpriteKey: null,
                AnimationKey: new AssetAnimationKey.CapitalBuilding(towerId) { ModId = null },
                Building: new CapitalBuildingViewModel(new AssetSpriteKey.BuildingIcon(towerId) { ModId = null }, "Tower", TextSpans.FromText("description"), []),
                IsConstructed: true),
            new CapitalSceneLayerViewModel(
                new AssetSpriteKey.CapitalBackground(WorldRace.Human, 2) { ModId = null },
                AnimationKey: null,
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                SpriteKey: null,
                AnimationKey: new AssetAnimationKey.CapitalBackgroundOverlay(WorldRace.Human, 1) { ModId = null },
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                SpriteKey: null,
                AnimationKey: new AssetAnimationKey.CapitalBuilding(hallId) { ModId = null },
                Building: new CapitalBuildingViewModel(new AssetSpriteKey.BuildingIcon(hallId) { ModId = null }, "Hall", TextSpans.FromText("description"), []),
                IsConstructed: false)
        ]));

        CapitalSceneViewModel cityScene = Assert.NotNull(city.CapitalScene);

        Assert.That(cityScene.Layers, Is.EqualTo([
            new CapitalSceneLayerViewModel(
                new AssetSpriteKey.CapitalBackground(WorldRace.Human, 0) { ModId = null },
                AnimationKey: null,
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                new AssetSpriteKey.CapitalBackground(WorldRace.Human, 1) { ModId = null },
                AnimationKey: null,
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                SpriteKey: null,
                AnimationKey: new AssetAnimationKey.CapitalBackgroundOverlay(WorldRace.Human, 0) { ModId = null },
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                SpriteKey: null,
                AnimationKey: new AssetAnimationKey.CapitalBuilding(towerId) { ModId = null },
                Building: new CapitalBuildingViewModel(new AssetSpriteKey.BuildingIcon(towerId) { ModId = null }, "Tower", TextSpans.FromText("description"), []),
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                new AssetSpriteKey.CapitalBackground(WorldRace.Human, 2) { ModId = null },
                AnimationKey: null,
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                SpriteKey: null,
                AnimationKey: new AssetAnimationKey.CapitalBackgroundOverlay(WorldRace.Human, 1) { ModId = null },
                Building: null,
                IsConstructed: false),
            new CapitalSceneLayerViewModel(
                SpriteKey: null,
                AnimationKey: new AssetAnimationKey.CapitalBuilding(hallId) { ModId = null },
                Building: new CapitalBuildingViewModel(new AssetSpriteKey.BuildingIcon(hallId) { ModId = null }, "Hall", TextSpans.FromText("description"), []),
                IsConstructed: false)
        ]));

        screen.ShowUiCommand.Execute(null);

        Assert.That(screen.IsUiVisible, Is.True);
    }

    [Test]
    public void RootSideshowTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldResourceSet cost = new(100, 0, 0, 0, 0, 0);
        WorldPlayerBuildingDefinitionId libraryId = new("bb12");
        WorldPlayerBuildingDefinitionId oldTempleId = new("bb22");
        WorldPlayerBuildingDefinitionId trainingGroundId = new("bb84");

        UnitDefinition apprentice = TestHelpers.SimpleUnitDefinition("Apprentice", maxHitpoints: 35, initiative: 40, damage: 15) with
        {
            NameTextId = new GlobalTextId("Apprentice")
        };

        UnitDefinition mage = TestHelpers.SimpleUnitDefinition("Mage", maxHitpoints: 65, initiative: 40, damage: 30) with
        {
            NameTextId = new GlobalTextId("Mage"),
            PreviousUnitId = apprentice.Id
        };

        UnitDefinition titan = TestHelpers.SimpleUnitDefinition("Titan", maxHitpoints: 300, initiative: 40, damage: 75) with
        {
            NameTextId = new GlobalTextId("Titan"),
            RequiredBuildingId = oldTempleId
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(5000, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([libraryId, oldTempleId, trainingGroundId], [])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior) with
            {
                BuildingIds = [libraryId, oldTempleId, trainingGroundId]
            })
            .WithPlayer(player)
            .WithDefinition(BuildingDefinition(libraryId, "Library", null, UnitBranch.Mage, 2, cost, [mage.Id]))
            .WithDefinition(BuildingDefinition(oldTempleId, "Old Temple", null, UnitBranch.Mage, 2, cost, [titan.Id]) with { IsSideshow = true })
            .WithDefinition(BuildingDefinition(trainingGroundId, "Training Ground", null, null, 2, cost, []) with { IsSideshow = true })
            .WithDefinition(apprentice)
            .WithDefinition(mage)
            .WithDefinition(titan)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, owner => new BuildingTabViewModel(gameModel, gameViewModel, owner));
        BuildingTabViewModel screen = Assert.IsOfType<BuildingTabViewModel>(management.Tab);

        Assert.That(
            FormatGraph(screen),
            Is.EqualTo([
                "hub 1.70x1.90 size 0.00 projection 0.80 | extent 4.50x3.72",
                "ring Tier 1 2.65",
                "ring Tier 2 3.90",
                "Mage root (-1.77, 1.58): Apprentice | built | Apprentice | 0 gold",
                "Mage (-1.52, 2.87): Library | constructible | Mage | 100 gold",
                "Mage (-3.41, 1.51): Old Temple | constructible | Titan | 100 gold",
                "Custom (3.90, 0.00): Training Ground | constructible |  | 100 gold",
                "Apprentice -> Library | Upgrade",
                "Apprentice -> Old Temple | Requirement"
            ]));
    }

    [Test]
    public void SecondaryUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldResourceSet cost = new(100, 0, 0, 0, 0, 0);
        WorldPlayerBuildingDefinitionId stableId = new("bb01");
        WorldPlayerBuildingDefinitionId imperialStableId = new("bb02");
        WorldPlayerBuildingDefinitionId shrineId = new("bb03");

        UnitDefinition squire = TestHelpers.SimpleUnitDefinition("Squire", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            NameTextId = new GlobalTextId("Squire")
        };

        UnitDefinition knight = TestHelpers.SimpleUnitDefinition("Knight", maxHitpoints: 150, initiative: 50, damage: 40) with
        {
            NameTextId = new GlobalTextId("Knight"),
            PreviousUnitId = squire.Id
        };

        UnitDefinition imperialKnight = TestHelpers.SimpleUnitDefinition("ImperialKnight", maxHitpoints: 200, initiative: 50, damage: 55) with
        {
            NameTextId = new GlobalTextId("Imperial Knight"),
            PreviousUnitId = knight.Id
        };

        UnitDefinition adherent = TestHelpers.SimpleUnitDefinition("Adherent", maxHitpoints: 180, initiative: 50, damage: 60) with
        {
            NameTextId = new GlobalTextId("Adherent"),
            PreviousUnitId = knight.Id
        };

        UnitDefinition paladin = TestHelpers.SimpleUnitDefinition("Paladin", maxHitpoints: 250, initiative: 50, damage: 75) with
        {
            NameTextId = new GlobalTextId("Paladin"),
            PreviousUnitId = imperialKnight.Id
        };

        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("Defender", maxHitpoints: 275, initiative: 50, damage: 70) with
        {
            NameTextId = new GlobalTextId("Defender"),
            PreviousUnitId = adherent.Id
        };

        UnitDefinition angel = TestHelpers.SimpleUnitDefinition("Angel", maxHitpoints: 225, initiative: 50, damage: 125) with
        {
            NameTextId = new GlobalTextId("Angel"),
            PreviousUnitId = adherent.Id
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([stableId, imperialStableId, shrineId], [stableId])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(BuildingDefinition(stableId, "Stable", null, UnitBranch.Fighter, 2, cost, [knight.Id]))
            .WithDefinition(BuildingDefinition(imperialStableId, "Imperial Stable", stableId, UnitBranch.Fighter, 3, cost, [imperialKnight.Id, adherent.Id]))
            .WithDefinition(BuildingDefinition(shrineId, "Shrine", imperialStableId, UnitBranch.Fighter, 4, cost, [paladin.Id, defender.Id, angel.Id]))
            .WithDefinition(squire)
            .WithDefinition(knight)
            .WithDefinition(imperialKnight)
            .WithDefinition(adherent)
            .WithDefinition(paladin)
            .WithDefinition(defender)
            .WithDefinition(angel)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, owner => new BuildingTabViewModel(gameModel, gameViewModel, owner));
        BuildingTabViewModel screen = Assert.IsOfType<BuildingTabViewModel>(management.Tab);

        Assert.That(
            FormatGraph(screen),
            Is.EqualTo([
                "hub 1.70x1.90 size 0.00 projection 0.80 | extent 7.00x5.72",
                "ring Tier 1 2.65",
                "ring Tier 2 3.90",
                "ring Tier 3 5.15",
                "ring Tier 4 6.40",
                "Fighter root (-1.77, -1.58): Squire | built | Squire | 0 gold",
                "Fighter (-2.61, -2.32): Stable | built | Knight | 100 gold",
                "Fighter (-3.45, -3.06): Imperial Stable | constructible | Imperial Knight, Adherent | 100 gold",
                "Fighter (-4.28, -3.80): Shrine | missing: Requires Imperial Stable | Paladin, Defender, Angel | 100 gold",
                "Squire -> Stable | Upgrade",
                "Stable -> Imperial Stable | Upgrade",
                "Imperial Stable -> Shrine | Upgrade"
            ]));

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[1]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Stable | built | Knight | Tier 2 | 100 gold | affordable | unit-face/knight",
                "details: Knight"
            ]));

        Assert.That(screen.Graph.Nodes[1].SecondaryUnit, Is.Null);

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[2]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Imperial Stable | constructible | Imperial Knight, Adherent | Tier 3 | 100 gold | affordable | unit-face/imperialknight",
                "details: Imperial Knight",
                "secondary: unit-face/adherent | details: Adherent"
            ]));

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[3]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Shrine | missing: Requires Imperial Stable | Paladin, Defender, Angel | Tier 4 | 100 gold | reason: Requires Imperial Stable | unit-face/paladin",
                "details: Paladin",
                "secondary: unit-face/defender | details: Defender"
            ]));
    }

    [Test]
    public void SideshowPrerequisiteTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldResourceSet cost = new(100, 0, 0, 0, 0, 0);
        WorldPlayerBuildingDefinitionId portalId = new("bb50");
        WorldPlayerBuildingDefinitionId towerId = new("bb51");
        WorldPlayerBuildingDefinitionId templeId = new("bb72");
        WorldPlayerBuildingDefinitionId magicTowerId = new("bb73");
        WorldPlayerBuildingDefinitionId guildId = new("bb74");
        WorldPlayerBuildingDefinitionId barrowId = new("bb80");
        WorldPlayerBuildingDefinitionId furySigilId = new("bb82");
        WorldPlayerBuildingDefinitionId sinSigilId = new("bb84");
        WorldPlayerBuildingDefinitionId gatesId = new("bb92");

        UnitDefinition possessed = TestHelpers.SimpleUnitDefinition("Possessed", maxHitpoints: 120, initiative: 50, damage: 25) with
        {
            NameTextId = new GlobalTextId("Possessed")
        };

        UnitDefinition berserker = TestHelpers.SimpleUnitDefinition("Berserker", maxHitpoints: 170, initiative: 50, damage: 50) with
        {
            NameTextId = new GlobalTextId("Berserker"),
            PreviousUnitId = possessed.Id
        };

        UnitDefinition antiPaladin = TestHelpers.SimpleUnitDefinition("AntiPaladin", maxHitpoints: 220, initiative: 50, damage: 75) with
        {
            NameTextId = new GlobalTextId("Anti-Paladin"),
            PreviousUnitId = berserker.Id
        };

        UnitDefinition legionnaire = TestHelpers.SimpleUnitDefinition("Legionnaire", maxHitpoints: 270, initiative: 50, damage: 100) with
        {
            NameTextId = new GlobalTextId("Legionnaire"),
            PreviousUnitId = antiPaladin.Id
        };

        UnitDefinition maiden = TestHelpers.SimpleUnitDefinition("Maiden", maxHitpoints: 140, initiative: 40, damage: 60) with
        {
            NameTextId = new GlobalTextId("Maiden")
        };

        UnitDefinition keymaster = TestHelpers.SimpleUnitDefinition("Keymaster", maxHitpoints: 90, initiative: 40, damage: 30) with
        {
            NameTextId = new GlobalTextId("Keymaster")
        };

        UnitDefinition gatekeeper = TestHelpers.SimpleUnitDefinition("Gatekeeper", maxHitpoints: 130, initiative: 40, damage: 45) with
        {
            NameTextId = new GlobalTextId("Gatekeeper"),
            PreviousUnitId = keymaster.Id
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Heretic, map) with
        {
            Resources = new WorldResourceSet(5000, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([portalId, towerId, templeId, magicTowerId, guildId, barrowId, furySigilId, sinSigilId, gatesId], [])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior) with
            {
                BuildingIds = [portalId, towerId, templeId, magicTowerId, guildId, barrowId, furySigilId, sinSigilId, gatesId]
            })
            .WithPlayer(player)
            .WithDefinition(BuildingDefinition(portalId, "Portal", null, UnitBranch.Fighter, 2, cost, [berserker.Id]))
            .WithDefinition(BuildingDefinition(towerId, "Tower", portalId, UnitBranch.Fighter, 3, cost, [antiPaladin.Id]))
            .WithDefinition(BuildingDefinition(templeId, "Temple", null, null, 2, cost, [keymaster.Id]))
            .WithDefinition(BuildingDefinition(magicTowerId, "Magic Tower", null, null, 2, cost, []))
            .WithDefinition(BuildingDefinition(guildId, "Guild", null, null, 2, cost, []))
            .WithDefinition(BuildingDefinition(barrowId, "Barrow", null, UnitBranch.Fighter, 3, cost, []) with { IsSideshow = true })
            .WithDefinition(BuildingDefinition(furySigilId, "Sigil of Fury", barrowId, UnitBranch.Fighter, 1, cost, [legionnaire.Id]) with { IsSideshow = true })
            .WithDefinition(BuildingDefinition(sinSigilId, "Sigil of Sin", barrowId, UnitBranch.Fighter, 1, cost, [maiden.Id]) with { IsSideshow = true })
            .WithDefinition(BuildingDefinition(gatesId, "Gates", templeId, null, 3, cost, [gatekeeper.Id]) with { IsSideshow = true })
            .WithDefinition(possessed)
            .WithDefinition(berserker)
            .WithDefinition(antiPaladin)
            .WithDefinition(legionnaire)
            .WithDefinition(maiden)
            .WithDefinition(keymaster)
            .WithDefinition(gatekeeper)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, owner => new BuildingTabViewModel(gameModel, gameViewModel, owner));
        BuildingTabViewModel screen = Assert.IsOfType<BuildingTabViewModel>(management.Tab);

        Assert.That(
            FormatGraph(screen),
            Is.EqualTo([
                "hub 2.70x1.90 size 5.81 projection 0.80 | extent 7.00x5.72",
                "ring Tier 1 2.65",
                "ring Tier 2 3.90",
                "ring Tier 3 5.15",
                "Common (0.00, -0.74): Temple | constructible | Keymaster | 100 gold",
                "Common (-1.01, 0.37): Magic Tower | constructible |  | 100 gold",
                "Common (1.01, 0.37): Guild | constructible |  | 100 gold",
                "Fighter root (-1.77, -1.58): Possessed | built | Possessed | 0 gold",
                "Fighter (-3.60, -1.20): Portal | constructible | Berserker | 100 gold",
                "Fighter (-4.75, -1.59): Tower | missing: Requires Portal | Anti-Paladin | 100 gold",
                "Fighter (-2.52, -3.59): Barrow | constructible |  | 100 gold",
                "Fighter (-4.28, -3.80): Sigil of Fury | missing: Requires Barrow | Legionnaire | 100 gold",
                "Fighter (-1.84, -4.90): Sigil of Sin | missing: Requires Barrow | Maiden | 100 gold",
                "Custom (5.15, 0.00): Gates | missing: Requires Temple | Gatekeeper | 100 gold",
                "Possessed -> Portal | Upgrade",
                "Portal -> Tower | Upgrade",
                "Possessed -> Barrow | Requirement",
                "Barrow -> Sigil of Fury | Requirement",
                "Barrow -> Sigil of Sin | Requirement",
                "Temple -> Gates | Upgrade"
            ]));
    }

    [Test]
    public void CommonBuildingUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldResourceSet cost = new(100, 0, 0, 0, 0, 0);
        WorldPlayerBuildingDefinitionId templeId = new("bb01");
        WorldPlayerBuildingDefinitionId magicTowerId = new("bb02");
        WorldPlayerBuildingDefinitionId trainingGroundId = new("bb03");

        UnitDefinition acolyte = TestHelpers.SimpleUnitDefinition("Acolyte", maxHitpoints: 50, initiative: 10, damage: 20) with
        {
            NameTextId = new GlobalTextId("Acolyte")
        };

        UnitDefinition priest = TestHelpers.SimpleUnitDefinition("Priest", maxHitpoints: 75, initiative: 10, damage: 40) with
        {
            NameTextId = new GlobalTextId("Priest"),
            PreviousUnitId = acolyte.Id
        };

        UnitDefinition cleric = TestHelpers.SimpleUnitDefinition("Cleric", maxHitpoints: 70, initiative: 10, damage: 20) with
        {
            NameTextId = new GlobalTextId("Cleric"),
            PreviousUnitId = acolyte.Id
        };

        UnitDefinition spearman = TestHelpers.SimpleUnitDefinition("Spearman", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            NameTextId = new GlobalTextId("Spearman"),
            RequiredBuildingId = trainingGroundId
        };

        UnitDefinition militia = TestHelpers.SimpleUnitDefinition("Militia", maxHitpoints: 90, initiative: 50, damage: 20) with
        {
            NameTextId = new GlobalTextId("Militia"),
            RequiredBuildingId = trainingGroundId
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(500, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([templeId, magicTowerId, trainingGroundId], [])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(BuildingDefinition(templeId, "Temple", null, null, 1, cost, [priest.Id, cleric.Id]) with { Category = WorldPlayerBuildingCategory.Heal })
            .WithDefinition(BuildingDefinition(magicTowerId, "Magic Tower", null, null, 1, cost, []) with { Category = WorldPlayerBuildingCategory.Spell })
            .WithDefinition(BuildingDefinition(trainingGroundId, "Training Ground", null, null, 1, cost, [spearman.Id, militia.Id]))
            .WithDefinition(acolyte)
            .WithDefinition(priest)
            .WithDefinition(cleric)
            .WithDefinition(spearman)
            .WithDefinition(militia)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Buildings, null, ScreenMusic.Keep, null, owner => new BuildingTabViewModel(gameModel, gameViewModel, owner));
        BuildingTabViewModel screen = Assert.IsOfType<BuildingTabViewModel>(management.Tab);

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[0]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Temple | constructible | Priest, Cleric | Building | 100 gold | affordable | building-icon/bb01",
                "details: Temple | building-icon/bb01 | description",
                "secondary: unit-face/priest | details: Priest"
            ]));

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[1]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Magic Tower | constructible |  | Building | 100 gold | affordable | building-icon/bb02",
                "details: Magic Tower | building-icon/bb02 | description"
            ]));

        Assert.That(screen.Graph.Nodes[1].SecondaryUnit, Is.Null);

        screen.SelectBuildingCommand.Execute(screen.Graph.Nodes[2]);

        Assert.That(
            FormatDetails(screen),
            Is.EqualTo([
                "Training Ground | constructible | Spearman, Militia | Building | 100 gold | affordable | unit-face/spearman",
                "details: Spearman",
                "secondary: unit-face/militia | details: Militia"
            ]));
    }
}
