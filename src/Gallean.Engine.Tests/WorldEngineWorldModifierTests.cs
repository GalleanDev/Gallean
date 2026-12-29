namespace Gallean.Engine.Tests;

public sealed class WorldEngineWorldModifierTests
{
    [Test]
    public void MoveTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "..U+"
        ]);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);

        UnitModifierDefinition undeadArmor = TestHelpers.SimpleModifier("undeadArmor") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition forestInitiative = TestHelpers.SimpleModifier("forestInitiative") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition ranger = TestHelpers.SimpleModifier("ranger") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.Terrain(WorldMapTerrain.Undead), undeadArmor.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.Feature(WorldMapFeature.Forest), forestInitiative.Id)
            ]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(ranger.Id)] };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        (WorldEngine engine, IEngineContext context) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(undeadArmor)
            .WithDefinition(forestInitiative)
            .WithDefinition(ranger)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .BuildEngineWithContext();

        _ = engine.DispatchCommand(new WorldStartGameCommand());
        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(2, 0), AvoidBattles: false));

        WorldUnit undeadLeader = leader with { Modifiers = [UnitModifier.Permanent(ranger.Id), UnitModifier.FromWorld(undeadArmor.Id)] };

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(undeadLeader, GridPosition.FrontBottom, false)
            .Build()));

        Assert.That(context.UnitStats.GetWorldUnitStats(undeadLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 10,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(3, 0), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(ranger.Id), UnitModifier.FromWorld(forestInitiative.Id)] }, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 0), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Build()));
    }

    [Test]
    public void EnterAndLeaveCityTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^...",
            "^^^...",
            "^^^..."
        ]);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        UnitModifierDefinition walls = TestHelpers.SimpleModifier("walls") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition defender = TestHelpers.SimpleModifier("defender") with
        {
            WorldModifiers = [new UnitWorldModifier(new UnitWorldModifierCondition.Fortification(OwnerRace: null), walls.Id)]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(defender.Id)] };
        WorldUnit guard = TestHelpers.SimpleUnit(new WorldUnitId("guard"), soldierDefinition) with { Modifiers = [UnitModifier.Permanent(defender.Id)] };

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Undead, 1), WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDefinition,
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(guard, GridPosition.FrontBottom, false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(5, 5),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 10);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(walls)
            .WithDefinition(defender)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithCity(city)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());
        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(3, 3), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(defender.Id), UnitModifier.FromWorld(walls.Id)] }, GridPosition.FrontBottom, false)
            .Build()));

        Assert.That(engine.State.Fortifications[city.Id].Garrison, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(guard with { Modifiers = [UnitModifier.Permanent(defender.Id), UnitModifier.FromWorld(walls.Id)] }, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(4, 4), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Build()));
    }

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

        UnitModifierDefinition warriorArmor = TestHelpers.SimpleModifier("warriorArmor") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition mageInitiative = TestHelpers.SimpleModifier("mageInitiative") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition banner = TestHelpers.SimpleModifier("banner") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.Lord(LordCategory.Mage), mageInitiative.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.Lord(LordCategory.Warrior), warriorArmor.Id)
            ]
        };

        ItemDefinition armor = new(
            new ItemDefinitionId("armor1"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Armor,
            WorldResourceSet.Empty,
            EquipmentModifierId: banner.Id,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem armorItem = new(new WorldItemId("Armor"), armor.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, 1, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player.Id,
                new WorldPosition(0, 0),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 10) with
            {
                Inventory = new WorldInventory([armorItem])
            };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(warriorArmor)
            .WithDefinition(mageInitiative)
            .WithDefinition(banner)
            .WithDefinition(armor)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, armorItem.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemEquippedEvent(stack.Id, armorItem, LeaderEquipmentSlot.Artifact1)]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                Stacks = engine.State.Stacks.SetItem(stack.Id, stack with
                {
                    Inventory = WorldInventory.Empty,
                    Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, armorItem),
                    Units = new UnitGrid<WorldUnit>.Builder()
                        .Place(leader with { Modifiers = [UnitModifier.FromEquipment(banner.Id), UnitModifier.FromWorld(warriorArmor.Id)] }, GridPosition.FrontBottom, false)
                        .Build()
                })
            }));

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
    public void MoveUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitModifierDefinition rear = TestHelpers.SimpleModifier("rear") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition drill = TestHelpers.SimpleModifier("drill") with
        {
            WorldModifiers = [new UnitWorldModifier(new UnitWorldModifierCondition.Position(GridPosition.BackBottom), rear.Id)]
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5) with
        {
            NativeModifierIds = [drill.Id]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition);
        WorldUnit soldier = TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldierDefinition) with { Modifiers = [UnitModifier.Native(drill.Id)] };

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
            .WithDefinition(rear)
            .WithDefinition(drill)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.BackBottom),
            [
                new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.BackBottom)
            ]);

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Place(soldier with { Modifiers = [UnitModifier.Native(drill.Id), UnitModifier.FromWorld(rear.Id)] }, GridPosition.BackBottom, false)
            .Build()));

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.BackCenter),
            [
                new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), soldier.Id, GridPosition.BackCenter)
            ]);

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Place(soldier, GridPosition.BackCenter, false)
            .Build()));
    }

    [Test]
    public void NearbyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(9, 9);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);

        UnitModifierDefinition banner = TestHelpers.SimpleModifier("banner");
        UnitModifierDefinition curse = TestHelpers.SimpleModifier("curse");
        UnitModifierDefinition bannerDamage = TestHelpers.SimpleModifier("bannerDamage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 50, 0) }
        };
        UnitModifierDefinition curseDamage = TestHelpers.SimpleModifier("curseDamage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, -30, 0) }
        };
        UnitModifierDefinition summon = TestHelpers.SimpleModifier("summon") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.Nearby(banner.Id, 2, false), bannerDamage.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.Nearby(curse.Id, 1, true), curseDamage.Id)
            ]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemyPlayer = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);

        WorldUnit summonLeader = TestHelpers.SimpleUnit(new WorldUnitId("summon"), leaderDefinition) with
        {
            Modifiers = [UnitModifier.Permanent(summon.Id), UnitModifier.FromWorld(curseDamage.Id)]
        };
        WorldUnit bannerLeader = TestHelpers.SimpleUnit(new WorldUnitId("banner"), leaderDefinition) with
        {
            Modifiers = [UnitModifier.Permanent(banner.Id), UnitModifier.Permanent(banner.Id)]
        };
        WorldUnit curseLeader = TestHelpers.SimpleUnit(new WorldUnitId("curse"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(curse.Id)] };

        WorldStack summonStack = TestHelpers.SimpleStack(
            new WorldStackId("summon"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(summonLeader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);
        WorldStack bannerStack = TestHelpers.SimpleStack(
            new WorldStackId("banner"),
            player.Id,
            new WorldPosition(0, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(bannerLeader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);
        WorldStack curseStack = TestHelpers.SimpleStack(
            new WorldStackId("curse"),
            enemyPlayer.Id,
            new WorldPosition(5, 5),
            new UnitGrid<WorldUnit>.Builder()
                .Place(curseLeader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(banner)
            .WithDefinition(curse)
            .WithDefinition(bannerDamage)
            .WithDefinition(curseDamage)
            .WithDefinition(summon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(enemyPlayer.LordId, enemyPlayer.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithPlayer(enemyPlayer)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(summonStack)
            .WithStack(bannerStack)
            .WithStack(curseStack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());
        _ = engine.DispatchCommand(new WorldMoveStackCommand(bannerStack.Id, new WorldPosition(2, 4), AvoidBattles: false));

        WorldUnit bannerSummonLeader = summonLeader with
        {
            Modifiers =
            [
                UnitModifier.Permanent(summon.Id),
                UnitModifier.FromWorld(bannerDamage.Id),
                UnitModifier.FromWorld(bannerDamage.Id),
                UnitModifier.FromWorld(curseDamage.Id)
            ]
        };

        Assert.That(engine.State.Stacks[summonStack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(bannerSummonLeader, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(bannerStack.Id, new WorldPosition(1, 4), AvoidBattles: false));

        Assert.That(engine.State.Stacks[summonStack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(summonLeader, GridPosition.FrontBottom, false)
            .Build()));
    }

    [Test]
    public void EquipmentTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 10, leadership: 6) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse
            };

        UnitModifierDefinition equipped = TestHelpers.SimpleModifier("equipped");
        UnitModifierDefinition ringFirst = TestHelpers.SimpleModifier("ringFirst");
        UnitModifierDefinition ringSecond = TestHelpers.SimpleModifier("ringSecond");
        UnitModifierDefinition emptyFirst = TestHelpers.SimpleModifier("emptyFirst");
        UnitModifierDefinition emptySecond = TestHelpers.SimpleModifier("emptySecond");
        UnitModifierDefinition emptyBoots = TestHelpers.SimpleModifier("emptyBoots");
        UnitModifierDefinition emptyBattle = TestHelpers.SimpleModifier("emptyBattle");
        ItemDefinitionId ringId = new("ring");
        UnitModifierDefinition perk = TestHelpers.SimpleModifier("perk") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentOccupied([LeaderEquipmentSlot.Artifact1]), equipped.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentItem([LeaderEquipmentSlot.Artifact1], ringId), ringFirst.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentItem([LeaderEquipmentSlot.Artifact2], ringId), ringSecond.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentEmpty([LeaderEquipmentSlot.Artifact1]), emptyFirst.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentEmpty([LeaderEquipmentSlot.Artifact2]), emptySecond.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentEmpty([LeaderEquipmentSlot.Boots]), emptyBoots.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentEmpty([LeaderEquipmentSlot.Battle1]), emptyBattle.Id)
            ]
        };

        ItemDefinition armor = new(
            new ItemDefinitionId("armor"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Armor,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
        ItemDefinition ring = new(
            ringId,
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Armor,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem armorItem = new(new WorldItemId("Armor"), armor.Id, Charges: null);
        WorldItem ringItem = new(new WorldItemId("Ring"), ring.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, 1, [UnitModifier.Permanent(perk.Id)], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player.Id,
                new WorldPosition(0, 0),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 10) with
            {
                Inventory = new WorldInventory([armorItem, ringItem])
            };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(equipped)
            .WithDefinition(ringFirst)
            .WithDefinition(ringSecond)
            .WithDefinition(emptyFirst)
            .WithDefinition(emptySecond)
            .WithDefinition(emptyBoots)
            .WithDefinition(emptyBattle)
            .WithDefinition(perk)
            .WithDefinition(armor)
            .WithDefinition(ring)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, armorItem.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemEquippedEvent(stack.Id, armorItem, LeaderEquipmentSlot.Artifact1)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([ringItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, armorItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(perk.Id), UnitModifier.FromWorld(equipped.Id), UnitModifier.FromWorld(emptySecond.Id), UnitModifier.FromWorld(emptyBattle.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));

        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, ringItem.Id, LeaderEquipmentSlot.Artifact2),
            [new WorldItemEquippedEvent(stack.Id, ringItem, LeaderEquipmentSlot.Artifact2)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = WorldInventory.Empty,
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, armorItem).With(LeaderEquipmentSlot.Artifact2, ringItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(perk.Id), UnitModifier.FromWorld(equipped.Id), UnitModifier.FromWorld(ringSecond.Id), UnitModifier.FromWorld(emptyBattle.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));

        engine.CheckCommand(
            new WorldUnequipItemCommand(stack.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemUnequippedEvent(stack.Id, LeaderEquipmentSlot.Artifact1)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([armorItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact2, ringItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(perk.Id), UnitModifier.FromWorld(ringSecond.Id), UnitModifier.FromWorld(emptyFirst.Id), UnitModifier.FromWorld(emptyBattle.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));
    }

    [Test]
    public void EquipmentSlotsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 10, leadership: 6) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse
            };

        UnitModifierDefinition occupied = TestHelpers.SimpleModifier("occupied");
        UnitModifierDefinition rings = TestHelpers.SimpleModifier("rings");
        UnitModifierDefinition empty = TestHelpers.SimpleModifier("empty");
        ItemDefinitionId ringId = new("ring");
        UnitModifierDefinition perk = TestHelpers.SimpleModifier("perk") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentOccupied([LeaderEquipmentSlot.Artifact1, LeaderEquipmentSlot.Artifact2]), occupied.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentItem([LeaderEquipmentSlot.Artifact1, LeaderEquipmentSlot.Artifact2], ringId), rings.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentEmpty([LeaderEquipmentSlot.Artifact1, LeaderEquipmentSlot.Artifact2, LeaderEquipmentSlot.Boots]), empty.Id)
            ]
        };

        ItemDefinition armor = new(
            new ItemDefinitionId("armor"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Armor,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
        ItemDefinition ring = new(
            ringId,
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Armor,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem armorItem = new(new WorldItemId("Armor"), armor.Id, Charges: null);
        WorldItem firstRingItem = new(new WorldItemId("Ring1"), ring.Id, Charges: null);
        WorldItem secondRingItem = new(new WorldItemId("Ring2"), ring.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, 1, [UnitModifier.Permanent(perk.Id)], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player.Id,
                new WorldPosition(0, 0),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 10) with
            {
                Inventory = new WorldInventory([armorItem, firstRingItem, secondRingItem])
            };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(occupied)
            .WithDefinition(rings)
            .WithDefinition(empty)
            .WithDefinition(perk)
            .WithDefinition(armor)
            .WithDefinition(ring)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, armorItem.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemEquippedEvent(stack.Id, armorItem, LeaderEquipmentSlot.Artifact1)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([firstRingItem, secondRingItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, armorItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(perk.Id), UnitModifier.FromWorld(occupied.Id), UnitModifier.FromWorld(empty.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));

        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, firstRingItem.Id, LeaderEquipmentSlot.Artifact2),
            [new WorldItemEquippedEvent(stack.Id, firstRingItem, LeaderEquipmentSlot.Artifact2)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([secondRingItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, armorItem).With(LeaderEquipmentSlot.Artifact2, firstRingItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(perk.Id), UnitModifier.FromWorld(occupied.Id), UnitModifier.FromWorld(occupied.Id), UnitModifier.FromWorld(rings.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));

        engine.CheckCommand(
            new WorldUnequipItemCommand(stack.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemUnequippedEvent(stack.Id, LeaderEquipmentSlot.Artifact1)]);
        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, secondRingItem.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemEquippedEvent(stack.Id, secondRingItem, LeaderEquipmentSlot.Artifact1)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([armorItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, secondRingItem).With(LeaderEquipmentSlot.Artifact2, firstRingItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(perk.Id), UnitModifier.FromWorld(occupied.Id), UnitModifier.FromWorld(occupied.Id), UnitModifier.FromWorld(rings.Id), UnitModifier.FromWorld(rings.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));
    }

    [Test]
    public void PickTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        UnitModifierDefinition first = TestHelpers.SimpleModifier("first");
        UnitModifierDefinition second = TestHelpers.SimpleModifier("second");
        UnitModifierDefinition third = TestHelpers.SimpleModifier("third");
        UnitModifierDefinition trait = TestHelpers.SimpleModifier("trait") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.Pick(0, 3), first.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.Pick(1, 3), second.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.Pick(2, 3), third.Id)
            ]
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5) with
        {
            NativeModifierIds = [trait.Id]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition);
        WorldUnit swordsman = TestHelpers.SimpleUnit(new WorldUnitId("S001UN0003"), soldierDefinition) with { Modifiers = [UnitModifier.Native(trait.Id)] };
        WorldUnit spearman = TestHelpers.SimpleUnit(new WorldUnitId("S001UN0004"), soldierDefinition) with { Modifiers = [UnitModifier.Native(trait.Id)] };
        WorldUnit archer = TestHelpers.SimpleUnit(new WorldUnitId("S001UN0005"), soldierDefinition) with { Modifiers = [UnitModifier.Native(trait.Id)] };
        WorldUnit slinger = TestHelpers.SimpleUnit(new WorldUnitId("S001UN000A"), soldierDefinition) with { Modifiers = [UnitModifier.Native(trait.Id)] };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Place(swordsman, GridPosition.FrontCenter, false)
                .Place(spearman, GridPosition.FrontTop, false)
                .Place(archer, GridPosition.BackTop, false)
                .Place(slinger, GridPosition.BackCenter, false)
                .Build(),
            movementPoints: 10);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(first)
            .WithDefinition(second)
            .WithDefinition(third)
            .WithDefinition(trait)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldRepositionUnitCommand(new WorldUnitGroup.Stack(stack.Id), swordsman.Id, GridPosition.BackBottom),
            [
                new WorldUnitRepositionedEvent(new WorldUnitGroup.Stack(stack.Id), swordsman.Id, GridPosition.BackBottom)
            ]);

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Place(swordsman with { Modifiers = [UnitModifier.Native(trait.Id), UnitModifier.FromWorld(first.Id)] }, GridPosition.BackBottom, false)
            .Place(spearman with { Modifiers = [UnitModifier.Native(trait.Id), UnitModifier.FromWorld(second.Id)] }, GridPosition.FrontTop, false)
            .Place(archer with { Modifiers = [UnitModifier.Native(trait.Id), UnitModifier.FromWorld(third.Id)] }, GridPosition.BackTop, false)
            .Place(slinger with { Modifiers = [UnitModifier.Native(trait.Id), UnitModifier.FromWorld(second.Id)] }, GridPosition.BackCenter, false)
            .Build()));
    }

    [Test]
    public void OwnTerrainTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "..UU",
            "..UU"
        ]);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);

        UnitModifierDefinition stride = TestHelpers.SimpleModifier("stride");
        UnitModifierDefinition boots = TestHelpers.SimpleModifier("boots") with
        {
            WorldModifiers = [new UnitWorldModifier(new UnitWorldModifierCondition.OwnTerrain(), stride.Id)]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(boots.Id)] };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(stride)
            .WithDefinition(boots)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(2, 0), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(boots.Id), UnitModifier.FromWorld(stride.Id)] }, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 1), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Build()));
    }

    [Test]
    public void RuinTest()
    {
        WorldMap map = TestHelpers.SimpleMap(9, 9);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        UnitModifierDefinition rubble = TestHelpers.SimpleModifier("rubble");
        UnitModifierDefinition siege = TestHelpers.SimpleModifier("siege");
        UnitModifierDefinition guardian = TestHelpers.SimpleModifier("guardian") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.Ruin(), rubble.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.NearbyRuin(1), siege.Id)
            ]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(guardian.Id)] };
        WorldUnit guard = TestHelpers.SimpleUnit(new WorldUnitId("guard"), soldierDefinition) with { Modifiers = [UnitModifier.Permanent(guardian.Id)] };

        WorldRuin ruin = new(
            Id: new WorldFortificationId("ruin"),
            NameTextId: new ScenarioTextId("Ruin"),
            Footprint: FortificationCalculator.CreateFootprint(new WorldPosition(6, 6), FortificationCalculator.RuinFootprint),
            Variant: new WorldObjectVariant(0),
            Garrison: new UnitGrid<WorldUnit>.Builder()
                .Place(guard, GridPosition.FrontBottom, false)
                .Build(),
            Resources: new WorldResourceSet(200, 0, 0, 0, 0, 0),
            Item: null,
            LooterId: null,
            AiPriority: 3);
        WorldRuin lootedRuin = new(
            Id: new WorldFortificationId("looted"),
            NameTextId: new ScenarioTextId("Ruin"),
            Footprint: FortificationCalculator.CreateFootprint(new WorldPosition(2, 2), FortificationCalculator.RuinFootprint),
            Variant: new WorldObjectVariant(0),
            Garrison: UnitGrid<WorldUnit>.Empty,
            Resources: WorldResourceSet.Empty,
            Item: null,
            LooterId: player.Id,
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(0, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(rubble)
            .WithDefinition(siege)
            .WithDefinition(guardian)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithRuin(ruin)
            .WithRuin(lootedRuin)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());
        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 3), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Build()));
        Assert.That(engine.State.Fortifications[ruin.Id].Garrison, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(guard with { Modifiers = [UnitModifier.Permanent(guardian.Id), UnitModifier.FromWorld(rubble.Id)] }, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(3, 5), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(guardian.Id), UnitModifier.FromWorld(siege.Id)] }, GridPosition.FrontBottom, false)
            .Build()));

        BattleUnit battleLeader = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), leader.Id, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100) with
        {
            Modifiers = [UnitModifier.Permanent(guardian.Id), UnitModifier.FromWorld(siege.Id)]
        };
        IGameDefinitionProvider battleDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(guardian)
            .AddUnitModifier(siege)
            .Build();
        BattleState battleState = new BattleStateBuilder(battleDefinitions)
                .Add(battleLeader, GridPosition.FrontBottom)
                .Build(new BattleModifiers(
                        Attacker: BattleSideModifiers.None,
                        Defender: new BattleSideModifiers(ExperiencePercent: 0, AccuracyBonus: 0, RandomDamageBonus: 0, CanRetreat: false)),
                    TestHelpers.SimpleBattleInfo()) with
            {
                Outcome = new BattleOutcome(BattleSide.Attacker)
            };

        _ = engine.DispatchCommand(new WorldResolveFortificationBattleCommand(stack.Id, ruin.Id, battleState));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Build()));
    }

    [Test]
    public void NearbyFortificationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(9, 9);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);

        UnitModifierDefinition siege = TestHelpers.SimpleModifier("siege");
        UnitModifierDefinition grimoire = TestHelpers.SimpleModifier("grimoire") with
        {
            WorldModifiers = [new UnitWorldModifier(new UnitWorldModifierCondition.NearbyFortification(1), siege.Id)]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(grimoire.Id)] };

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Undead, 1), WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDefinition,
            player.Id,
            new WorldPosition(6, 6),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(8, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(siege)
            .WithDefinition(grimoire)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithCity(city)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(7, 5), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(grimoire.Id), UnitModifier.FromWorld(siege.Id)] }, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(6, 6), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.FrontBottom, false)
            .Build()));
    }

    [Test]
    public void NearbyResourceNodeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(9, 9);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);

        UnitModifierDefinition vein = TestHelpers.SimpleModifier("vein");
        UnitModifierDefinition amulet = TestHelpers.SimpleModifier("amulet") with
        {
            WorldModifiers = [new UnitWorldModifier(new UnitWorldModifierCondition.NearbyResourceNode(2), vein.Id)]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map);
        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(amulet.Id)] };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(0, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(vein)
            .WithDefinition(amulet)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithResourceNode(new WorldResourceNode(
                Id: new WorldResourceNodeId("mine"),
                Position: new WorldPosition(4, 2),
                ResourceType: WorldResourceType.Gold,
                AiPriority: 1))
            .WithResourceNode(new WorldResourceNode(
                Id: new WorldResourceNodeId("crystal"),
                Position: new WorldPosition(6, 6),
                ResourceType: WorldResourceType.RuneMana,
                AiPriority: 1))
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());
        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(2, 4), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(amulet.Id), UnitModifier.FromWorld(vein.Id)] }, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(4, 4), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(amulet.Id), UnitModifier.FromWorld(vein.Id), UnitModifier.FromWorld(vein.Id)] }, GridPosition.FrontBottom, false)
            .Build()));

        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(4, 7), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader with { Modifiers = [UnitModifier.Permanent(amulet.Id), UnitModifier.FromWorld(vein.Id)] }, GridPosition.FrontBottom, false)
            .Build()));
    }

    [Test]
    public void ScenarioVariableTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);

        UnitModifierDefinition ignoreArmor = TestHelpers.SimpleModifier("ignoreArmor");
        UnitModifierDefinition ignoreInitiative = TestHelpers.SimpleModifier("ignoreInitiative");
        UnitModifierDefinition ignoreAll = TestHelpers.SimpleModifier("ignoreAll");
        UnitModifierDefinition armor = TestHelpers.SimpleModifier("armor") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(1, 0, 0) }
        };
        UnitModifierDefinition initiative = TestHelpers.SimpleModifier("initiative") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(0, 0, 1) }
        };
        UnitModifierDefinition common = TestHelpers.SimpleModifier("common") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.ScenarioVariable("ARMOR_FLAT", [ignoreArmor.Id, ignoreAll.Id]), armor.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.ScenarioVariable("INITIATIVE_MULTI", [ignoreInitiative.Id, ignoreAll.Id]), initiative.Id)
            ]
        };

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer undead = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);
        WorldPlayer elf = TestHelpers.SimplePlayer(new WorldPlayerId(3), WorldRace.Elf, map);

        WorldUnit humanLeader = TestHelpers.SimpleUnit(new WorldUnitId("humanLeader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(common.Id)] };
        WorldUnit undeadLeader = TestHelpers.SimpleUnit(new WorldUnitId("undeadLeader"), leaderDefinition) with
        {
            Modifiers = [UnitModifier.Permanent(common.Id), UnitModifier.Permanent(ignoreArmor.Id)]
        };
        WorldUnit elfLeader = TestHelpers.SimpleUnit(new WorldUnitId("elfLeader"), leaderDefinition) with
        {
            Modifiers = [UnitModifier.Permanent(common.Id), UnitModifier.Permanent(ignoreArmor.Id)]
        };

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("human"),
            human.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder().Place(humanLeader, GridPosition.FrontBottom, false).Build(),
            movementPoints: 20);
        WorldStack undeadStack = TestHelpers.SimpleStack(
            new WorldStackId("undead"),
            undead.Id,
            new WorldPosition(1, 0),
            new UnitGrid<WorldUnit>.Builder().Place(undeadLeader, GridPosition.FrontBottom, false).Build(),
            movementPoints: 20);
        WorldStack elfStack = TestHelpers.SimpleStack(
            new WorldStackId("elf"),
            elf.Id,
            new WorldPosition(2, 0),
            new UnitGrid<WorldUnit>.Builder().Place(elfLeader, GridPosition.FrontBottom, false).Build(),
            movementPoints: 20);

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventFrequencyCondition(1)],
            [new ScenarioEventModifyVariableEffect(new ScenarioVariableId(1), ScenarioVariableOperation.Subtract, 50)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (WorldEngine engine, IEngineContext context) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(ignoreArmor)
            .WithDefinition(ignoreInitiative)
            .WithDefinition(ignoreAll)
            .WithDefinition(armor)
            .WithDefinition(initiative)
            .WithDefinition(common)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(undead.LordId, undead.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(elf.LordId, elf.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithPlayer(undead)
            .WithPlayer(elf)
            .WithStack(humanStack)
            .WithStack(undeadStack)
            .WithStack(elfStack)
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(1), "EMPIRE_INITIATIVE_MULTI", 120))
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(2), "HORDES_ARMOR_FLAT", 125))
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(3), "HORDES_INITIATIVE_MULTI", 110))
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(4), "ELVES_ARMOR_FLAT", 105))
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(5), "ELVES_INITIATIVE_MULTI", 110))
            .WithScenarioVariable(new ScenarioVariableDefinition(new ScenarioVariableId(6), "ELVES_IGNORANCE_MODE", 1))
            .WithScenarioEvent(scenarioEvent)
            .BuildEngineWithContext();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        WorldUnit slowHumanLeader = humanLeader with
        {
            Modifiers = [UnitModifier.Permanent(common.Id), UnitModifier.FromWorld(initiative.Id) with { Multiplier = -30 }]
        };
        WorldUnit fastUndeadLeader = undeadLeader with
        {
            Modifiers = [UnitModifier.Permanent(common.Id), UnitModifier.Permanent(ignoreArmor.Id), UnitModifier.FromWorld(initiative.Id) with { Multiplier = 10 }]
        };
        WorldUnit armoredElfLeader = elfLeader with
        {
            Modifiers = [UnitModifier.Permanent(common.Id), UnitModifier.Permanent(ignoreArmor.Id), UnitModifier.FromWorld(armor.Id) with { Multiplier = 5 }]
        };

        Assert.That(engine.State.Stacks[humanStack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(slowHumanLeader, GridPosition.FrontBottom, false)
            .Build()));
        Assert.That(engine.State.Stacks[undeadStack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(fastUndeadLeader, GridPosition.FrontBottom, false)
            .Build()));
        Assert.That(engine.State.Stacks[elfStack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(armoredElfLeader, GridPosition.FrontBottom, false)
            .Build()));

        Assert.That(context.UnitStats.GetWorldUnitStats(slowHumanLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 0,
            Regeneration: 5,
            Initiative: 35,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
        Assert.That(context.UnitStats.GetWorldUnitStats(armoredElfLeader), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 5,
            Regeneration: 5,
            Initiative: 50,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1000,
            AttacksTwice: false)));
    }

    [Test]
    public void NearbyRuinGarrisonTest()
    {
        WorldMap map = TestHelpers.SimpleMap(9, 9);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        UnitModifierDefinition mark = TestHelpers.SimpleModifier("mark");
        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing");
        UnitModifierDefinition curse = TestHelpers.SimpleModifier("curse");
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.Nearby(mark.Id, 1, false), blessing.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.Nearby(mark.Id, 1, true), curse.Id)
            ]
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer neutralPlayer = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Neutral, map);

        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with
        {
            Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.Permanent(mark.Id)]
        };
        WorldUnit neutralLeader = TestHelpers.SimpleUnit(new WorldUnitId("neutral"), leaderDefinition) with
        {
            Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.Permanent(mark.Id)]
        };
        WorldUnit guard = TestHelpers.SimpleUnit(new WorldUnitId("guard"), soldierDefinition) with
        {
            Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.Permanent(mark.Id)]
        };

        WorldRuin ruin = new(
            Id: new WorldFortificationId("ruin"),
            NameTextId: new ScenarioTextId("Ruin"),
            Footprint: FortificationCalculator.CreateFootprint(new WorldPosition(4, 4), FortificationCalculator.RuinFootprint),
            Variant: new WorldObjectVariant(0),
            Garrison: new UnitGrid<WorldUnit>.Builder()
                .Place(guard, GridPosition.FrontBottom, false)
                .Build(),
            Resources: new WorldResourceSet(200, 0, 0, 0, 0, 0),
            Item: null,
            LooterId: null,
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);
        WorldStack neutralStack = TestHelpers.SimpleStack(
            new WorldStackId("neutral"),
            neutralPlayer.Id,
            new WorldPosition(5, 5),
            new UnitGrid<WorldUnit>.Builder()
                .Place(neutralLeader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(mark)
            .WithDefinition(blessing)
            .WithDefinition(curse)
            .WithDefinition(aura)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(neutralPlayer.LordId, neutralPlayer.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithPlayer(neutralPlayer)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithStack(neutralStack)
            .WithRuin(ruin)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());
        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 1), AvoidBattles: false));

        WorldUnit cursedLeader = leader with
        {
            Modifiers =
            [
                UnitModifier.Permanent(aura.Id),
                UnitModifier.Permanent(mark.Id),
                UnitModifier.FromWorld(blessing.Id),
                UnitModifier.FromWorld(curse.Id)
            ]
        };
        WorldUnit blessedNeutralLeader = neutralLeader with
        {
            Modifiers =
            [
                UnitModifier.Permanent(aura.Id),
                UnitModifier.Permanent(mark.Id),
                UnitModifier.FromWorld(blessing.Id),
                UnitModifier.FromWorld(blessing.Id)
            ]
        };
        WorldUnit blessedGuard = guard with
        {
            Modifiers =
            [
                UnitModifier.Permanent(aura.Id),
                UnitModifier.Permanent(mark.Id),
                UnitModifier.FromWorld(blessing.Id),
                UnitModifier.FromWorld(blessing.Id),
                UnitModifier.FromWorld(curse.Id)
            ]
        };

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(cursedLeader, GridPosition.FrontBottom, false)
            .Build()));
        Assert.That(engine.State.Stacks[neutralStack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(blessedNeutralLeader, GridPosition.FrontBottom, false)
            .Build()));
        Assert.That(engine.State.Fortifications[ruin.Id].Garrison, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(blessedGuard, GridPosition.FrontBottom, false)
            .Build()));
    }

    [Test]
    public void FortificationOwnerRaceTest()
    {
        WorldMap map = TestHelpers.SimpleMap(9, 9);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 50, initiative: 40, damage: 5);

        UnitModifierDefinition grove = TestHelpers.SimpleModifier("grove");
        UnitModifierDefinition crypt = TestHelpers.SimpleModifier("crypt");
        UnitModifierDefinition dweller = TestHelpers.SimpleModifier("dweller") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.Fortification(WorldRace.Elf), grove.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.Fortification(WorldRace.Undead), crypt.Id)
            ]
        };

        WorldPlayer elfPlayer = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map);
        WorldPlayer undeadPlayer = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);

        WorldUnit elfLeader = TestHelpers.SimpleUnit(new WorldUnitId("elfLeader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(dweller.Id)] };
        WorldUnit elfGuard = TestHelpers.SimpleUnit(new WorldUnitId("elfGuard"), soldierDefinition) with { Modifiers = [UnitModifier.Permanent(dweller.Id)] };
        WorldUnit undeadGuard = TestHelpers.SimpleUnit(new WorldUnitId("undeadGuard"), soldierDefinition) with { Modifiers = [UnitModifier.Permanent(dweller.Id)] };

        WorldCityDefinition elfCityDefinition = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Elf, 1), WorldResourceSet.Empty);
        WorldCityDefinition undeadCityDefinition = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Undead, 1), WorldResourceSet.Empty);
        WorldCity elfCity = TestHelpers.SimpleCity(
            new WorldFortificationId("elfCity"),
            elfCityDefinition,
            elfPlayer.Id,
            new WorldPosition(3, 3),
            new UnitGrid<WorldUnit>.Builder()
                .Place(elfGuard, GridPosition.FrontBottom, false)
                .Build());
        WorldCity undeadCity = TestHelpers.SimpleCity(
            new WorldFortificationId("undeadCity"),
            undeadCityDefinition,
            undeadPlayer.Id,
            new WorldPosition(8, 8),
            new UnitGrid<WorldUnit>.Builder()
                .Place(undeadGuard, GridPosition.FrontBottom, false)
                .Build());

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            elfPlayer.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(elfLeader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(grove)
            .WithDefinition(crypt)
            .WithDefinition(dweller)
            .WithDefinition(elfCityDefinition)
            .WithDefinition(undeadCityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(elfPlayer.LordId, elfPlayer.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(undeadPlayer.LordId, undeadPlayer.Race, LordCategory.Warrior))
            .WithPlayer(elfPlayer)
            .WithPlayer(undeadPlayer)
            .WithStack(stack)
            .WithCity(elfCity)
            .WithCity(undeadCity)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());
        _ = engine.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(3, 3), AvoidBattles: false));

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(elfLeader with { Modifiers = [UnitModifier.Permanent(dweller.Id), UnitModifier.FromWorld(grove.Id)] }, GridPosition.FrontBottom, false)
            .Build()));
        Assert.That(engine.State.Fortifications[elfCity.Id].Garrison, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(elfGuard with { Modifiers = [UnitModifier.Permanent(dweller.Id), UnitModifier.FromWorld(grove.Id)] }, GridPosition.FrontBottom, false)
            .Build()));
        Assert.That(engine.State.Fortifications[undeadCity.Id].Garrison, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(undeadGuard with { Modifiers = [UnitModifier.Permanent(dweller.Id), UnitModifier.FromWorld(crypt.Id)] }, GridPosition.FrontBottom, false)
            .Build()));
    }

    [Test]
    public void EquipmentValueTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 10, leadership: 6) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse
            };

        UnitModifierDefinition valuable = TestHelpers.SimpleModifier("valuable");
        UnitModifierDefinition precious = TestHelpers.SimpleModifier("precious");
        UnitModifierDefinition perk = TestHelpers.SimpleModifier("perk") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentValue([LeaderEquipmentSlot.Artifact1, LeaderEquipmentSlot.Artifact2], 3000), valuable.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.EquipmentValue([LeaderEquipmentSlot.Artifact1, LeaderEquipmentSlot.Artifact2], 6000), precious.Id)
            ]
        };

        ItemDefinition armor = new(
            new ItemDefinitionId("armor"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Armor,
            new WorldResourceSet(2999, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
        ItemDefinition ring = new(
            new ItemDefinitionId("ring"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Armor,
            new WorldResourceSet(3001, 9000, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
        ItemDefinition potion = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.PotionHeal,
            new WorldResourceSet(5000, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem armorItem = new(new WorldItemId("Armor"), armor.Id, Charges: null);
        WorldItem ringItem = new(new WorldItemId("Ring"), ring.Id, Charges: null);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, leaderDefinition.MaxHitpoints, 0, 1, [UnitModifier.Permanent(perk.Id)], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player.Id,
                new WorldPosition(0, 0),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 10) with
            {
                Inventory = new WorldInventory([armorItem, ringItem, potionItem])
            };

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(valuable)
            .WithDefinition(precious)
            .WithDefinition(perk)
            .WithDefinition(armor)
            .WithDefinition(ring)
            .WithDefinition(potion)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, armorItem.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemEquippedEvent(stack.Id, armorItem, LeaderEquipmentSlot.Artifact1)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([ringItem, potionItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, armorItem)
        }));

        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, ringItem.Id, LeaderEquipmentSlot.Artifact2),
            [new WorldItemEquippedEvent(stack.Id, ringItem, LeaderEquipmentSlot.Artifact2)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([potionItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, armorItem).With(LeaderEquipmentSlot.Artifact2, ringItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(perk.Id), UnitModifier.FromWorld(valuable.Id), UnitModifier.FromWorld(precious.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));

        engine.CheckCommand(
            new WorldEquipItemCommand(stack.Id, potionItem.Id, LeaderEquipmentSlot.Battle1),
            [new WorldItemEquippedEvent(stack.Id, potionItem, LeaderEquipmentSlot.Battle1)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = WorldInventory.Empty,
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, armorItem).With(LeaderEquipmentSlot.Artifact2, ringItem).With(LeaderEquipmentSlot.Battle1, potionItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(perk.Id), UnitModifier.FromWorld(valuable.Id), UnitModifier.FromWorld(precious.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));

        engine.CheckCommand(
            new WorldUnequipItemCommand(stack.Id, LeaderEquipmentSlot.Artifact1),
            [new WorldItemUnequippedEvent(stack.Id, LeaderEquipmentSlot.Artifact1)]);

        Assert.That(engine.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([armorItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact2, ringItem).With(LeaderEquipmentSlot.Battle1, potionItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(perk.Id), UnitModifier.FromWorld(valuable.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));
    }

    [Test]
    public void TotalExperienceTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^^..",
            "^^^^.."
        ]);

        UnitModifierDefinition armor = TestHelpers.SimpleModifier("armor") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(1, 0, 0) }
        };
        UnitModifierDefinition elixir = TestHelpers.SimpleModifier("elixir") with
        {
            WorldModifiers =
            [
                new UnitWorldModifier(new UnitWorldModifierCondition.TotalExperience(999), armor.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.TotalExperience(1000), armor.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.TotalExperience(2150), armor.Id),
                new UnitWorldModifier(new UnitWorldModifierCondition.TotalExperience(2151), armor.Id)
            ]
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 40, damage: 10) with
        {
            TrainingCost = new WorldResourceSet(1, 0, 0, 0, 0, 0)
        };

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(1000, 0, 0, 0, 0, 0)
        };

        WorldTrainerSite site = new(
            Id: new WorldSiteId("trainer"),
            Footprint: new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            VisitorIds: [],
            AiPriority: 3);

        WorldUnit leader = TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(elixir.Id)] };
        WorldUnit recruit = TestHelpers.SimpleUnit(new WorldUnitId("recruit"), soldierDefinition) with
        {
            Experience = 850,
            Modifiers = [UnitModifier.Permanent(elixir.Id)]
        };
        WorldUnit veteran = TestHelpers.SimpleUnit(new WorldUnitId("veteran"), soldierDefinition) with
        {
            Level = 3,
            Experience = 50,
            Modifiers = [UnitModifier.Permanent(elixir.Id)]
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.BackBottom, false)
                .Place(recruit, GridPosition.FrontBottom, false)
                .Place(veteran, GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 6);

        (WorldEngine engine, IEngineContext context) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                soldierDefinition.Id,
                UpgradeChangeLevel: 2,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { ExperienceNextLevel = 100 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { ExperienceNextLevel = 10 }))
            .WithDefinition(armor)
            .WithDefinition(elixir)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .WithStack(stack)
            .BuildEngineWithContext();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(
            new WorldTrainUnitCommand(stack.Id, recruit.Id),
            [
                new WorldStackUnitTrainedEvent(stack.Id, recruit.Id, 999, new WorldResourceSet(149, 0, 0, 0, 0, 0))
            ]);

        WorldUnit trainedRecruit = recruit with
        {
            Experience = 999,
            Modifiers = [UnitModifier.Permanent(elixir.Id), UnitModifier.FromWorld(armor.Id)]
        };
        WorldUnit armoredVeteran = veteran with
        {
            Modifiers = [UnitModifier.Permanent(elixir.Id), UnitModifier.FromWorld(armor.Id), UnitModifier.FromWorld(armor.Id), UnitModifier.FromWorld(armor.Id)]
        };

        Assert.That(engine.State.Stacks[stack.Id].Units, Is.EqualTo(new UnitGrid<WorldUnit>.Builder()
            .Place(leader, GridPosition.BackBottom, false)
            .Place(trainedRecruit, GridPosition.FrontBottom, false)
            .Place(armoredVeteran, GridPosition.FrontCenter, false)
            .Build()));

        Assert.That(context.UnitStats.GetWorldUnitStats(armoredVeteran), Is.EqualTo(new UnitStats(
            MaxHitpoints: 100,
            Armor: 3,
            Regeneration: 5,
            Initiative: 40,
            ExperienceKilled: 0,
            ExperienceNextLevel: 1110,
            AttacksTwice: false)));
    }
}
