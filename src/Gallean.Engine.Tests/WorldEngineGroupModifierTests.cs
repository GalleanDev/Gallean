namespace Gallean.Engine.Tests;

public sealed class WorldEngineGroupModifierTests
{
    [Test]
    public void EquipTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 10, leadership: 6) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse
            };
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 40, damage: 5);

        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(5, 0, 0) },
            GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, shield.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)])]
        };

        ItemDefinition armor = new(
            new ItemDefinitionId("armor1"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Armor,
            WorldResourceSet.Empty,
            EquipmentModifierId: aura.Id,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem armorItem = new(new WorldItemId("Armor"), armor.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, 1, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, soldierDefinition.MaxHitpoints, 0, 1, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player.Id,
                new WorldPosition(0, 0),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Place(soldier, GridPosition.BackBottom, false)
                    .Build(),
                movementPoints: 10) with
            {
                Inventory = new WorldInventory([armorItem])
            };

        (WorldEngine engine, IEngineContext context) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(shield)
            .WithDefinition(aura)
            .WithDefinition(armor)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .BuildEngineWithContext();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, armorItem.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemEquippedEvent(stack.Id, armorItem, LeaderEquipmentSlot.Artifact1)]);

        WorldUnit auraLeader = leader with { Modifiers = [UnitModifier.FromEquipment(aura.Id), UnitModifier.FromGroup(shield.Id)] };
        WorldUnit auraSoldier = soldier with { Modifiers = [UnitModifier.FromGroup(shield.Id)] };

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Stacks = engine.State.Stacks.SetItem(stack.Id, stack with
                {
                    Inventory = WorldInventory.Empty,
                    Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, armorItem),
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(auraLeader, GridPosition.FrontBottom, false)
                        .Place(auraSoldier, GridPosition.BackBottom, false)
                        .Build()
                })
            }));

        Assert.That(context.UnitStats.GetWorldUnitStats(auraLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 5,
            Regeneration: 5,
            Initiative: 55,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        Assert.That(context.UnitStats.GetWorldUnitStats(auraSoldier), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 5,
            Regeneration: 5,
            Initiative: 40,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        engine.CheckCommand(
            new WorldUnequipItemCommand(stack.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemUnequippedEvent(stack.Id, LeaderEquipmentSlot.Artifact1)]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Stacks = engine.State.Stacks.SetItem(stack.Id, stack)
            }));
    }

    [Test]
    public void ResumeGameTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".^^^^^^",
            "^^^^^^^",
            "^^^^^^^",
            "^^^^^^^",
            "^^^^..."
        ]);

        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, shield.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)])] };
        UnitModifierDefinition staleModifier = TestHelpers.SimpleModifier("stale");

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition giant = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 50, initiative: 40, damage: 5) with
        {
            NativeModifierIds = [aura.Id]
        };
        UnitDefinition militia = TestHelpers.SimpleUnitDefinition("militia", maxHitpoints: 30, initiative: 30, damage: 5);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldUnit stackLeader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader);
        WorldUnit firstGiant = TestHelpers.SimpleUnit(new WorldUnitId("firstGiant"), giant);
        WorldUnit secondGiant = TestHelpers.SimpleUnit(new WorldUnitId("secondGiant"), giant);
        WorldUnit deadGiant = TestHelpers.SimpleUnit(new WorldUnitId("deadGiant"), giant) with { Hitpoints = 0 };
        WorldUnit deadMilitia = TestHelpers.SimpleUnit(new WorldUnitId("deadMilitia"), militia) with
        {
            Hitpoints = 0,
            Modifiers = [UnitModifier.FromGroup(shield.Id)]
        };
        WorldUnit garrisonMilitia = TestHelpers.SimpleUnit(new WorldUnitId("garrisonMilitia"), militia) with
        {
            Modifiers = [UnitModifier.FromGroup(staleModifier.Id)]
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(stackLeader, GridPosition.FrontBottom, false)
                .Place(firstGiant, GridPosition.FrontCenter, false)
                .Place(secondGiant, GridPosition.FrontTop, false)
                .Place(deadGiant, GridPosition.BackBottom, false)
                .Place(deadMilitia, GridPosition.BackCenter, false)
                .Build(),
            movementPoints: 4);
        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(garrisonMilitia, GridPosition.FrontBottom, false)
                .Build());

        (WorldEngine engine, IEngineContext context) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(giant)
            .WithDefinition(militia)
            .WithDefinition(shield)
            .WithDefinition(aura)
            .WithDefinition(staleModifier)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithCapital(capital)
            .BuildEngineWithContext();

        WorldState initialState = engine.State;

        engine.CheckCommand(new WorldResumeGameCommand(), [
            new WorldGameResumedEvent(player.Id)
        ]);

        WorldUnit shieldedLeader = stackLeader with { Modifiers = [UnitModifier.FromGroup(shield.Id), UnitModifier.FromGroup(shield.Id)] };

        Assert.That(engine.State, Is.EqualTo(initialState with
        {
            Stacks = initialState.Stacks.SetItem(stack.Id, stack with
            {
                Units = new UnitGrid<WorldUnit>.Builder()
                    .Place(shieldedLeader, GridPosition.FrontBottom, false)
                    .Place(firstGiant with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(shield.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontCenter, false)
                    .Place(secondGiant with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(shield.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontTop, false)
                    .Place(deadGiant with { Modifiers = [UnitModifier.Native(aura.Id)] }, GridPosition.BackBottom, false)
                    .Place(deadMilitia with { Modifiers = [] }, GridPosition.BackCenter, false)
                    .Build()
            }),
            Fortifications = initialState.Fortifications.SetItem(capital.Id, capital with
            {
                Garrison = new UnitGrid<WorldUnit>.Builder()
                    .Place(garrisonMilitia with { Modifiers = [] }, GridPosition.FrontBottom, false)
                    .Build()
            })
        }));

        Assert.That(context.UnitStats.GetWorldUnitStats(shieldedLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void TransferTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, shield.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)])] };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);
        UnitDefinition giant = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 50, initiative: 40, damage: 5) with
        {
            NativeModifierIds = [aura.Id]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldUnit firstLeader = TestHelpers.SimpleUnit(new WorldUnitId("leader1"), leader);
        WorldUnit secondLeader = TestHelpers.SimpleUnit(new WorldUnitId("leader2"), leader);
        WorldUnit stackGiant = TestHelpers.SimpleUnit(new WorldUnitId("giant"), giant);

        WorldStack source = TestHelpers.SimpleStack(
            new WorldStackId("source"),
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(firstLeader with { Modifiers = [UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontBottom, false)
                .Place(stackGiant with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 10);

        WorldStack target = TestHelpers.SimpleStack(
            new WorldStackId("target"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(secondLeader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 10);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(giant)
            .WithDefinition(shield)
            .WithDefinition(aura)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(source)
            .WithStack(target)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldTransferUnitCommand(new WorldUnitGroup.Stack(source.Id), new WorldUnitGroup.Stack(target.Id), stackGiant.Id, GridPosition.FrontCenter),
            [
                new WorldUnitTransferredEvent(new WorldUnitGroup.Stack(source.Id), new WorldUnitGroup.Stack(target.Id), stackGiant.Id, GridPosition.FrontCenter)
            ]);

        Assert.That(engine.State.Stacks[source.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(firstLeader, GridPosition.FrontBottom, false)
            .Build()));

        Assert.That(engine.State.Stacks[target.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(secondLeader with { Modifiers = [UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontBottom, false)
            .Place(stackGiant with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontCenter, false)
            .Build()));
    }

    [Test]
    public void MoveUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitModifierDefinition cover = TestHelpers.SimpleModifier("cover") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition flank = TestHelpers.SimpleModifier("flank") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            GroupModifiers =
            [
                new UnitGroupModifier(UnitGroupModifierType.Behind, cover.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)]),
                new UnitGroupModifier(UnitGroupModifierType.LineNeighbor, flank.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)])
            ]
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 10, leadership: 6) with
            {
                NativeModifierIds = [aura.Id]
            };
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Native(aura.Id)] };
        WorldUnit soldier = TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldierDefinition);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Place(soldier with { Modifiers = [UnitModifier.FromGroup(cover.Id)] }, GridPosition.BackBottom, false)
                .Build(),
            movementPoints: 10);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(cover)
            .WithDefinition(flank)
            .WithDefinition(aura)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.FrontCenter),
            [
                new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.FrontCenter)
            ]);

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Place(soldier with { Modifiers = [UnitModifier.FromGroup(flank.Id)] }, GridPosition.FrontCenter, false)
            .Build()));

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.BackTop),
            [
                new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.BackTop)
            ]);

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Place(soldier, GridPosition.BackTop, false)
            .Build()));
    }

    [Test]
    public void WorldModifierTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitModifierDefinition courage = TestHelpers.SimpleModifier("courage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition frontLine = TestHelpers.SimpleModifier("frontLine") with
        {
            GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, courage.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)])]
        };
        UnitModifierDefinition banner = TestHelpers.SimpleModifier("banner") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.Position(GridPosition.FrontBottom), frontLine.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.Position(GridPosition.FrontCenter), frontLine.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.Position(GridPosition.FrontTop), frontLine.Id)
            ]
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(banner.Id)] };
        WorldUnit soldier = TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldierDefinition) with { Modifiers = [UnitModifier.Permanent(banner.Id)] };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Place(soldier, GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 10);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(courage)
            .WithDefinition(frontLine)
            .WithDefinition(banner)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.BackCenter),
            [
                new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.BackCenter)
            ]);

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(banner.Id), UnitModifier.FromWorld(frontLine.Id), UnitModifier.FromGroup(courage.Id)] }, GridPosition.FrontBottom, false)
            .Place(soldier with { Modifiers = [UnitModifier.Permanent(banner.Id), UnitModifier.FromGroup(courage.Id)] }, GridPosition.BackCenter, false)
            .Build()));

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.FrontTop),
            [
                new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.FrontTop)
            ]);

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(banner.Id), UnitModifier.FromWorld(frontLine.Id), UnitModifier.FromGroup(courage.Id), UnitModifier.FromGroup(courage.Id)] }, GridPosition.FrontBottom, false)
            .Place(soldier with { Modifiers = [UnitModifier.Permanent(banner.Id), UnitModifier.FromWorld(frontLine.Id), UnitModifier.FromGroup(courage.Id), UnitModifier.FromGroup(courage.Id)] }, GridPosition.FrontTop, false)
            .Build()));
    }

    [Test]
    public void MoveTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "..U"
        ]);

        UnitModifierDefinition dread = TestHelpers.SimpleModifier("dread") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition undeadGround = TestHelpers.SimpleModifier("undeadGround") with
        {
            GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, dread.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0)])]
        };
        UnitModifierDefinition necromancer = TestHelpers.SimpleModifier("necromancer") with
        {
            WorldModifiers = [new UnitWorldModifier(new UnitWorldModifierCondition.Terrain(WorldMapTerrain.Undead), undeadGround.Id)]
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(necromancer.Id)] };
        WorldUnit soldier = TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldierDefinition);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Place(soldier, GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(dread)
            .WithDefinition(undeadGround)
            .WithDefinition(necromancer)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());
        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(2, 0), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(necromancer.Id), UnitModifier.FromWorld(undeadGround.Id), UnitModifier.FromGroup(dread.Id)] }, GridPosition.FrontBottom, false)
            .Place(soldier with { Modifiers = [UnitModifier.FromGroup(dread.Id)] }, GridPosition.FrontCenter, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 0), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Place(soldier, GridPosition.FrontCenter, false)
            .Build()));
    }

    [Test]
    public void UnitLevelTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);

        UnitModifierDefinition hymn = TestHelpers.SimpleModifier("hymn") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { RegenerationPercent = 5 }
        };
        UnitModifierDefinition ballad = TestHelpers.SimpleModifier("ballad") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { RegenerationPercent = 8 }
        };
        UnitModifierDefinition anthem = TestHelpers.SimpleModifier("anthem") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { RegenerationPercent = 15 }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            GroupModifiers =
            [
                new UnitGroupModifier(UnitGroupModifierType.All, hymn.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 5)]),
                new UnitGroupModifier(UnitGroupModifierType.All, ballad.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 5), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 12)]),
                new UnitGroupModifier(UnitGroupModifierType.All, anthem.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 12)])
            ]
        };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition bard = TestHelpers.SimpleUnitDefinition("bard", maxHitpoints: 50, initiative: 40, damage: 5) with
        {
            Level = 2,
            NativeModifierIds = [aura.Id]
        };

        GlobalVariables globals = new();
        globals = globals with { ModifierStacking = globals.ModifierStacking with { RegenerationPercent = UnitModifierStackingType.Sum } };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldUnit noviceLeader = TestHelpers.SimpleUnit(new WorldUnitId("noviceLeader"), leader);
        WorldUnit noviceBard = TestHelpers.SimpleUnit(new WorldUnitId("noviceBard"), bard) with { Level = 2 };
        WorldStack noviceStack = TestHelpers.SimpleStack(
            new WorldStackId("novice"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(noviceLeader, GridPosition.FrontBottom, false)
                .Place(noviceBard, GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 4);

        WorldUnit veteranLeader = TestHelpers.SimpleUnit(new WorldUnitId("veteranLeader"), leader);
        WorldUnit veteranBard = TestHelpers.SimpleUnit(new WorldUnitId("veteranBard"), bard) with { Level = 5 };
        WorldStack veteranStack = TestHelpers.SimpleStack(
            new WorldStackId("veteran"),
            player.Id,
            new WorldPosition(1, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(veteranLeader, GridPosition.FrontBottom, false)
                .Place(veteranBard, GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 4);

        WorldUnit masterLeader = TestHelpers.SimpleUnit(new WorldUnitId("masterLeader"), leader);
        WorldUnit masterBard = TestHelpers.SimpleUnit(new WorldUnitId("masterBard"), bard) with { Level = 15 };
        WorldStack masterStack = TestHelpers.SimpleStack(
            new WorldStackId("master"),
            player.Id,
            new WorldPosition(2, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(masterLeader, GridPosition.FrontBottom, false)
                .Place(masterBard, GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 4);

        WorldUnit pairLeader = TestHelpers.SimpleUnit(new WorldUnitId("pairLeader"), leader);
        WorldUnit pairFirstBard = TestHelpers.SimpleUnit(new WorldUnitId("pairFirstBard"), bard) with { Level = 2 };
        WorldUnit pairSecondBard = TestHelpers.SimpleUnit(new WorldUnitId("pairSecondBard"), bard) with { Level = 5 };
        WorldStack pairStack = TestHelpers.SimpleStack(
            new WorldStackId("pair"),
            player.Id,
            new WorldPosition(3, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(pairLeader, GridPosition.FrontBottom, false)
                .Place(pairFirstBard, GridPosition.FrontCenter, false)
                .Place(pairSecondBard, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);

        WorldUnit fallenLeader = TestHelpers.SimpleUnit(new WorldUnitId("fallenLeader"), leader);
        WorldUnit fallenBard = TestHelpers.SimpleUnit(new WorldUnitId("fallenBard"), bard) with { Level = 5, Hitpoints = 0 };
        WorldStack fallenStack = TestHelpers.SimpleStack(
            new WorldStackId("fallen"),
            player.Id,
            new WorldPosition(4, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(fallenLeader, GridPosition.FrontBottom, false)
                .Place(fallenBard, GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 4);

        (WorldEngine engine, IEngineContext context) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(globals)
            .WithDefinition(leader)
            .WithDefinition(bard)
            .WithDefinition(hymn)
            .WithDefinition(ballad)
            .WithDefinition(anthem)
            .WithDefinition(aura)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(noviceStack)
            .WithStack(veteranStack)
            .WithStack(masterStack)
            .WithStack(pairStack)
            .WithStack(fallenStack)
            .BuildEngineWithContext();

        WorldState initialState = engine.State;

        engine.CheckCommand(new WorldResumeGameCommand(), [
            new WorldGameResumedEvent(player.Id)
        ]);

        WorldUnit blessedNoviceLeader = noviceLeader with { Modifiers = [UnitModifier.FromGroup(hymn.Id)] };
        WorldUnit blessedNoviceBard = noviceBard with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(hymn.Id)] };

        WorldUnit blessedVeteranLeader = veteranLeader with { Modifiers = [UnitModifier.FromGroup(ballad.Id)] };
        WorldUnit blessedVeteranBard = veteranBard with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(ballad.Id)] };

        WorldUnit blessedMasterLeader = masterLeader with { Modifiers = [UnitModifier.FromGroup(anthem.Id)] };
        WorldUnit blessedMasterBard = masterBard with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(anthem.Id)] };

        WorldUnit blessedPairLeader = pairLeader with { Modifiers = [UnitModifier.FromGroup(hymn.Id), UnitModifier.FromGroup(ballad.Id)] };
        WorldUnit blessedPairFirstBard = pairFirstBard with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(hymn.Id), UnitModifier.FromGroup(ballad.Id)] };
        WorldUnit blessedPairSecondBard = pairSecondBard with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(hymn.Id), UnitModifier.FromGroup(ballad.Id)] };

        Assert.That(engine.State, Is.EqualTo(initialState with
        {
            Stacks = initialState.Stacks
                .SetItem(noviceStack.Id, noviceStack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(blessedNoviceLeader, GridPosition.FrontBottom, false)
                        .Place(blessedNoviceBard, GridPosition.FrontCenter, false)
                        .Build()
                })
                .SetItem(veteranStack.Id, veteranStack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(blessedVeteranLeader, GridPosition.FrontBottom, false)
                        .Place(blessedVeteranBard, GridPosition.FrontCenter, false)
                        .Build()
                })
                .SetItem(masterStack.Id, masterStack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(blessedMasterLeader, GridPosition.FrontBottom, false)
                        .Place(blessedMasterBard, GridPosition.FrontCenter, false)
                        .Build()
                })
                .SetItem(pairStack.Id, pairStack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(blessedPairLeader, GridPosition.FrontBottom, false)
                        .Place(blessedPairFirstBard, GridPosition.FrontCenter, false)
                        .Place(blessedPairSecondBard, GridPosition.FrontTop, false)
                        .Build()
                })
                .SetItem(fallenStack.Id, fallenStack with
                {
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(fallenLeader, GridPosition.FrontBottom, false)
                        .Place(fallenBard with { Modifiers = [UnitModifier.Native(aura.Id)] }, GridPosition.FrontCenter, false)
                        .Build()
                })
        }));

        Assert.That(context.UnitStats.GetWorldUnitStats(blessedNoviceLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 10,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        Assert.That(context.UnitStats.GetWorldUnitStats(blessedVeteranLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 13,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        Assert.That(context.UnitStats.GetWorldUnitStats(blessedMasterLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 20,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        Assert.That(context.UnitStats.GetWorldUnitStats(blessedPairLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 18,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        Assert.That(context.UnitStats.GetWorldUnitStats(fallenLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void LevelGainedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        UnitModifierDefinition hymn = TestHelpers.SimpleModifier("hymn") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { RegenerationPercent = 5 }
        };
        UnitModifierDefinition ballad = TestHelpers.SimpleModifier("ballad") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { RegenerationPercent = 8 }
        };
        UnitModifierDefinition anthem = TestHelpers.SimpleModifier("anthem") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { RegenerationPercent = 15 }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            GroupModifiers =
            [
                new UnitGroupModifier(UnitGroupModifierType.All, hymn.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 5)]),
                new UnitGroupModifier(UnitGroupModifierType.All, ballad.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 5), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.Less, 12)]),
                new UnitGroupModifier(UnitGroupModifierType.All, anthem.Id, [new UnitModifierCondition.Hitpoints(UnitModifierCondition.ComparisonType.Greater, 0), new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 12)])
            ]
        };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        UnitDefinition bard = TestHelpers.SimpleUnitDefinition("bard", maxHitpoints: 50, initiative: 40, damage: 5) with
        {
            Level = 2,
            NativeModifierIds = [aura.Id]
        };

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true
        };

        WorldUnit aiLeader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leader);
        WorldUnit aiBard = TestHelpers.SimpleUnit(new WorldUnitId("bard"), bard) with { Level = 4, Experience = 990 };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("Human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("humanBard"), bard) with { Level = 8 }, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);
        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(aiLeader, GridPosition.FrontBottom, false)
                .Place(aiBard, GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 4);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDifficulty(WorldDifficulty.Average)
            .WithDefinition(leader)
            .WithDefinition(bard)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(bard.Id, UpgradeChangeLevel: 10, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithDefinition(hymn)
            .WithDefinition(ballad)
            .WithDefinition(anthem)
            .WithDefinition(aura)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .Build();

        _ = engine.DispatchCommand(new WorldResumeGameCommand());

        Assert.That(engine.State.Stacks[aiStack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(aiLeader with { Modifiers = [UnitModifier.FromGroup(hymn.Id)] }, GridPosition.FrontBottom, false)
            .Place(aiBard with { Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(hymn.Id)] }, GridPosition.FrontTop, false)
            .Build()));

        engine.CheckCommand(new WorldEndTurnCommand(), [
            new WorldTurnEndedEvent(human.Id),
            new WorldTurnStartingEvent(ai.Id),
            new WorldTurnStartedEvent(ai.Id),
            new WorldStackMovementRestoredEvent(aiStack.Id, 4),
            new WorldTurnResourcesGeneratedEvent(ai.Id, new WorldResourceSet(100, 0, 0, 0, 25, 0)),
            new WorldUnitExperienceGainedEvent(new WorldUnitGroup.Stack(aiStack.Id), aiLeader.Id, 20),
            new WorldUnitUpgradedEvent(new WorldUnitGroup.Stack(aiStack.Id), aiBard.Id, bard.Id, 5, 50)
        ]);

        Assert.That(engine.State.Stacks[aiStack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(aiLeader with { Experience = 20, Modifiers = [UnitModifier.FromGroup(ballad.Id)] }, GridPosition.FrontBottom, false)
            .Place(aiBard with { Level = 5, Experience = 0, Modifiers = [UnitModifier.Native(aura.Id), UnitModifier.FromGroup(ballad.Id)] }, GridPosition.FrontTop, false)
            .Build()));
    }

    [Test]
    public void SelfBehindFrontLineTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        UnitModifierDefinition penalty = TestHelpers.SimpleModifier("penalty") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(0, -50, 0) }
        };
        UnitModifierDefinition shy = TestHelpers.SimpleModifier("shy") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.Self, penalty.Id, [new UnitModifierCondition.BehindFrontLine()])] };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);
        UnitDefinition archerDefinition = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 100, initiative: 40, damage: 5) with
        {
            NativeModifierIds = [shy.Id]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition);
        WorldUnit archer = TestHelpers.SimpleUnit(new WorldUnitId("archer"), archerDefinition) with { Modifiers = [UnitModifier.Native(shy.Id)] };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Place(archer, GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 10);

        (WorldEngine engine, IEngineContext context) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(archerDefinition)
            .WithDefinition(penalty)
            .WithDefinition(shy)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .BuildEngineWithContext();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), archer.Id, GridPosition.BackTop),
            [new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), archer.Id, GridPosition.BackTop)]);

        WorldUnit slowArcher = archer with { Modifiers = [UnitModifier.Native(shy.Id), UnitModifier.FromGroup(penalty.Id)] };

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Place(slowArcher, GridPosition.BackTop, false)
            .Build()));

        Assert.That(context.UnitStats.GetWorldUnitStats(slowArcher), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 20,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), leader.Id, GridPosition.BackBottom),
            [new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), leader.Id, GridPosition.BackBottom)]);

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.BackBottom, false)
            .Place(archer, GridPosition.BackTop, false)
            .Build()));

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), archer.Id, GridPosition.FrontTop),
            [new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), archer.Id, GridPosition.FrontTop)]);

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.BackBottom, false)
            .Place(archer, GridPosition.FrontTop, false)
            .Build()));
    }
}
