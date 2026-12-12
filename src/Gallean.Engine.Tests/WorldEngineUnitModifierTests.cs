using Gallean.Common;

namespace Gallean.Engine.Tests;

public sealed class WorldEngineUnitModifierTests
{
    [Test]
    public void LeadershipModifierTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^..."
        ]);

        UnitDefinition leaderDefinition = TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 2
        };

        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        UnitModifierDefinition leadershipModifier = TestHelpers.SimpleModifier("leadership-modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Leadership = new UnitStatModifier(1, 0, 0)
            }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Undead, 1),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city1"),
            cityDefinition,
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldierDefinition), new GridPosition(0, 0), false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier2"), soldierDefinition), new GridPosition(0, 1), false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack1"),
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(leadershipModifier.Id)] }, new GridPosition(0, 0), false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier3"), soldierDefinition), new GridPosition(0, 1), false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(leadershipModifier)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldTransferUnitCommand(
                new WorldUnitGroup.Fortification(city.Id),
                new WorldUnitGroup.Stack(stack.Id),
                new WorldUnitId("soldier"),
                new GridPosition(0, 2)),
            [
                new WorldUnitTransferredEvent(new WorldUnitGroup.Fortification(city.Id), new WorldUnitGroup.Stack(stack.Id), new WorldUnitId("soldier"), new GridPosition(0, 2))
            ]);

        engine.CheckCommandError(
            new WorldTransferUnitCommand(
                new WorldUnitGroup.Fortification(city.Id),
                new WorldUnitGroup.Stack(stack.Id),
                new WorldUnitId("soldier2"),
                new GridPosition(1, 0)),
            WorldCommandError.LeadershipExceeded);
    }

    [Test]
    public void VisionRadiusModifierTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 5, leadership: 6) with
            {
                VisionRadius = 1
            };

        UnitModifierDefinition visionModifier = TestHelpers.SimpleModifier("vision-modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                VisionRadius = new UnitStatModifier(2, 0, 0)
            }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = ImmutableBitmap.Create(map.Width, map.Height, false)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("s1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(visionModifier.Id)] }, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 5);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(visionModifier)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        Assert.That(TestHelpers.SerializeFogOfWar(engine.State.Players[player.Id].FogOfWar), Is.EqualTo([
            "....?",
            "....?",
            "....?",
            "....?"
        ]));
    }

    [Test]
    public void VisionRadiusCapTest()
    {
        WorldMap map = TestHelpers.SimpleMap(20, 2);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 5, leadership: 6) with
            {
                VisionRadius = 5
            };

        UnitModifierDefinition visionModifier = TestHelpers.SimpleModifier("vision-modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                VisionRadius = new UnitStatModifier(5, 0, 0)
            }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = ImmutableBitmap.Create(map.Width, map.Height, false)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("s1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(visionModifier.Id)] }, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 5);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(visionModifier)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        Assert.That(TestHelpers.SerializeFogOfWar(engine.State.Players[player.Id].FogOfWar), Is.EqualTo([
            ".........???????????",
            ".........???????????"
        ]));
    }

    [Test]
    public void VisionRadiusUnderCapTest()
    {
        WorldMap map = TestHelpers.SimpleMap(20, 2);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 5, leadership: 6) with
            {
                VisionRadius = 5
            };

        UnitModifierDefinition visionModifier = TestHelpers.SimpleModifier("vision-modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                VisionRadius = new UnitStatModifier(2, 0, 0)
            }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = ImmutableBitmap.Create(map.Width, map.Height, false)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("s1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(visionModifier.Id)] }, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 5);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(visionModifier)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        Assert.That(TestHelpers.SerializeFogOfWar(engine.State.Players[player.Id].FogOfWar), Is.EqualTo([
            "........????????????",
            "........????????????"
        ]));
    }

    [Test]
    public void NonLeaderVisionModifierTest()
    {
        WorldMap map = TestHelpers.SimpleMap(20, 2);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 5, leadership: 6) with
            {
                VisionRadius = 1
            };

        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 50, damage: 10);

        UnitModifierDefinition visionModifier = TestHelpers.SimpleModifier("vision-modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                VisionRadius = new UnitStatModifier(3, 0, 0)
            }
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = ImmutableBitmap.Create(map.Width, map.Height, false)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("s1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldierDefinition) with { Modifiers = [UnitModifier.Permanent(visionModifier.Id)] }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 5);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(visionModifier)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        Assert.That(TestHelpers.SerializeFogOfWar(engine.State.Players[player.Id].FogOfWar), Is.EqualTo([
            "..??????????????????",
            "..??????????????????"
        ]));
    }

    [Test]
    public void LeaderWithoutVisionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(20, 2);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 5, leadership: 6);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = ImmutableBitmap.Create(map.Width, map.Height, false)
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("s1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 5);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        Assert.That(TestHelpers.SerializeFogOfWar(engine.State.Players[player.Id].FogOfWar), Is.EqualTo([
            "..??????????????????",
            "..??????????????????"
        ]));
    }

    [Test]
    public void NeutralDurationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer neutral = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map) with { IsAi = true };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 3);

        UnitModifierDefinition expiringDefinition = TestHelpers.SimpleModifier("expiring") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Damage = new UnitStatModifier(0, 30, 0)
            }
        };
        UnitModifierDefinition lastingDefinition = expiringDefinition with { Id = new UnitModifierDefinitionId("lasting") };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Neutral"),
            neutral.Id,
            new WorldPosition(2, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(
                    TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with
                    {
                        Modifiers =
                        [
                            new UnitModifier(expiringDefinition.Id, RemainingTurns: 1),
                            UnitModifier.FromPotion(lastingDefinition.Id, 3)
                        ]
                    },
                    GridPosition.FrontBottom,
                    false)
                .Build(),
            movementPoints: 6);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(expiringDefinition)
            .WithDefinition(lastingDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(neutral.LordId, neutral.Race, LordCategory.Warrior))
            .WithPlayer(neutral)
            .WithStack(stack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(player1.Id),
            new WorldTurnStartingEvent(neutral.Id),
            new WorldUnitModifierExpiredEvent(new WorldUnitGroup.Stack(stack.Id), new WorldUnitId("leader"), expiringDefinition.Id),
            new WorldUnitModifierDurationDecreasedEvent(new WorldUnitGroup.Stack(stack.Id), new WorldUnitId("leader"), lastingDefinition.Id, 2),
            new WorldTurnStartedEvent(neutral.Id),
            new WorldStackMovementRestoredEvent(stack.Id, 6),
            new WorldTurnResourcesGeneratedEvent(neutral.Id, WorldResourceSet.Empty)
        ]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(
                    TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with
                    {
                        Modifiers = [UnitModifier.FromPotion(lastingDefinition.Id, 2)]
                    },
                    GridPosition.FrontBottom,
                    false)
                .Build()
        }));
    }

    [Test]
    public void HitpointsExpireTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer neutral = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map) with { IsAi = true };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 3);

        UnitModifierDefinition boonDefinition = TestHelpers.SimpleModifier("boon") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(50, 0, 0)
            }
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Neutral"),
            neutral.Id,
            new WorldPosition(2, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(
                    TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with
                    {
                        Hitpoints = 150,
                        Modifiers = [new UnitModifier(boonDefinition.Id, RemainingTurns: 1)]
                    },
                    GridPosition.FrontBottom,
                    false)
                .Build(),
            movementPoints: 6);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(boonDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(neutral.LordId, neutral.Race, LordCategory.Warrior))
            .WithPlayer(neutral)
            .WithStack(stack)
            .Build();

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(player1.Id),
            new WorldTurnStartingEvent(neutral.Id),
            new WorldUnitModifierExpiredEvent(new WorldUnitGroup.Stack(stack.Id), new WorldUnitId("leader"), boonDefinition.Id),
            new WorldTurnStartedEvent(neutral.Id),
            new WorldStackMovementRestoredEvent(stack.Id, 6),
            new WorldTurnResourcesGeneratedEvent(neutral.Id, WorldResourceSet.Empty)
        ]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(
                    TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with
                    {
                        Hitpoints = 100
                    },
                    GridPosition.FrontBottom,
                    false)
                .Build()
        }));
    }

    [Test]
    public void ConditionalLeadershipModifierTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^..."
        ]);

        UnitDefinition leaderDefinition = TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 2,
            Level = 3
        };

        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        UnitModifierDefinition leadershipModifier = TestHelpers.SimpleModifier("leadership-modifier") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Greater, 2)],
                    TestHelpers.SimpleModifierEffects() with { Leadership = new UnitStatModifier(1, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Undead, 1),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city1"),
            cityDefinition,
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldierDefinition), new GridPosition(0, 0), false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier2"), soldierDefinition), new GridPosition(0, 1), false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack1"),
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Level = 3, Modifiers = [UnitModifier.Permanent(leadershipModifier.Id)] }, new GridPosition(0, 0), false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier3"), soldierDefinition), new GridPosition(0, 1), false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(leadershipModifier)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldTransferUnitCommand(
                new WorldUnitGroup.Fortification(city.Id),
                new WorldUnitGroup.Stack(stack.Id),
                new WorldUnitId("soldier"),
                new GridPosition(0, 2)),
            [
                new WorldUnitTransferredEvent(new WorldUnitGroup.Fortification(city.Id), new WorldUnitGroup.Stack(stack.Id), new WorldUnitId("soldier"), new GridPosition(0, 2))
            ]);

        engine.CheckCommandError(
            new WorldTransferUnitCommand(
                new WorldUnitGroup.Fortification(city.Id),
                new WorldUnitGroup.Stack(stack.Id),
                new WorldUnitId("soldier2"),
                new GridPosition(1, 0)),
            WorldCommandError.LeadershipExceeded);
    }

    [Test]
    public void MovementAfterHealTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^^..",
            "^^^^.."
        ]);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3) with
        {
            HealCost = new WorldResourceSet(1, 0, 0, 0, 0, 0)
        };

        UnitModifierDefinition boots = TestHelpers.SimpleModifier("boots") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { MaxMovement = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: true)
            ]
        };

        WorldPlayerBuildingDefinition temple = new(
            Id: new WorldPlayerBuildingDefinitionId("temple"),
            NameTextId: new GlobalTextId("name"),
            DescriptionTextId: new GlobalTextId("description"),
            RequiredId: null,
            Category: WorldPlayerBuildingCategory.Heal,
            UnitBranch: null,
            IsSideshow: false,
            Level: 1,
            Cost: WorldResourceSet.Empty,
            UnitIds: []);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(100, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([temple.Id], [temple.Id]),
            Spellbook = new WorldPlayerSpellbook([], [])
        };

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Hitpoints = 50, Modifiers = [UnitModifier.Permanent(boots.Id)] }, GridPosition.BackBottom, false)
                .Build(),
            movementPoints: 25);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(boots)
            .WithDefinition(temple)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .WithStack(stack)
            .Build();

        engine.CheckCommand(
            new WorldHealUnitCommand(new WorldUnitGroup.Stack(stack.Id), new WorldUnitId("leader")),
            [
                new WorldUnitHealedEvent(new WorldUnitGroup.Stack(stack.Id), new WorldUnitId("leader"), 100, new WorldResourceSet(50, 0, 0, 0, 0, 0)),
                new WorldStackMovementConsumedEvent(stack.Id, 20)
            ]);
    }

    [Test]
    public void MovementAfterBattleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);
        UnitDefinition defenderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);

        UnitModifierDefinition boots = TestHelpers.SimpleModifier("boots") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { MaxMovement = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: true)
            ]
        };

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack stack1 = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player1.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Hitpoints = 50, Modifiers = [UnitModifier.Permanent(boots.Id)] }, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 25);
        WorldStack stack2 = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            player2.Id,
            new WorldPosition(2, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("defender"), defenderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(boots)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack1)
            .WithStack(stack2)
            .Build();

        BattleUnit healedLeader = new(
            Id: new BattleUnitId(0),
            WorldUnitId: new WorldUnitId("leader"),
            DefinitionId: leaderDefinition.Id,
            Side: BattleSide.Attacker,
            Hitpoints: 100,
            Experience: 0,
            ExperienceGained: 0,
            Level: 1,
            Modifiers: [UnitModifier.Permanent(boots.Id)],
            StatusEffects: [],
            SummonerId: null,
            EquipmentAttackIds: [],
            Name: null,
            IsTypeLocked: false);

        BattleUnit deadDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), new WorldUnitId("defender"), defenderDefinition.Id, BattleSide.Defender, hitpoints: 0);

        BattleState finalBattleState = new(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(healedLeader, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(deadDefender, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(new BattleUnitId(0), BattleUnitTurnType.Normal),
            TurnQueue: [],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: new BattleOutcome(BattleSide.Attacker),
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo());

        UnitGrid<WorldUnit> survivingDefenderGrid = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("defender"), defenderDefinition) with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Build();
        UnitGrid<WorldUnit> survivingAttackerGrid = new UnitGrid<WorldUnit>.Builder()
            .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Hitpoints = 100, Modifiers = [UnitModifier.Permanent(boots.Id)] }, GridPosition.FrontBottom, false)
            .Build();

        engine.CheckCommand(new WorldResolveStackBattleCommand(stack1.Id, stack2.Id, finalBattleState, IsDuel: false), [
            new WorldStackBattleEndingEvent(stack1.Id, stack2.Id, new WorldPosition(2, 0), BattleSide.Attacker, survivingAttackerGrid, survivingDefenderGrid),
            new WorldStackDestroyedEvent(stack2.Id, new WorldUnitGroup.Stack(stack1.Id), stack1.OwnerId),
            new WorldStackBattleEndedEvent(stack1.Id, stack2.Id, new WorldPosition(2, 0), BattleSide.Attacker),
            new WorldStackMovementConsumedEvent(stack1.Id, 20)
        ]);
    }
}
