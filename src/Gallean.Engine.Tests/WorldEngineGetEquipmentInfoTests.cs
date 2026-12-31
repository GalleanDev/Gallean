namespace Gallean.Engine.Tests;

public sealed class WorldEngineGetEquipmentInfoTests
{
    private static ItemDefinition Item(string id, ItemCategory category)
    {
        return new ItemDefinition(
            new ItemDefinitionId(id),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            category,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
    }

    [Test]
    public void SlotsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6) with
        {
            LeaderAbilities = LeaderAbility.WeaponArmorUse | LeaderAbility.BannerUse
        };

        ItemDefinition weapon = Item("weapon", ItemCategory.Weapon);
        ItemDefinition banner = Item("banner", ItemCategory.Banner);
        ItemDefinition potion = Item("potion", ItemCategory.PotionHeal);
        ItemDefinition valuable = Item("valuable", ItemCategory.Valuable);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 10);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(weapon)
            .WithDefinition(banner)
            .WithDefinition(potion)
            .WithDefinition(valuable)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        WorldGetEquipmentInfoCommand.Result weaponInfo = engine.CheckCommand(new WorldGetEquipmentInfoCommand(stack.Id, weapon.Id), []);
        WorldGetEquipmentInfoCommand.Result bannerInfo = engine.CheckCommand(new WorldGetEquipmentInfoCommand(stack.Id, banner.Id), []);
        WorldGetEquipmentInfoCommand.Result potionInfo = engine.CheckCommand(new WorldGetEquipmentInfoCommand(stack.Id, potion.Id), []);
        WorldGetEquipmentInfoCommand.Result valuableInfo = engine.CheckCommand(new WorldGetEquipmentInfoCommand(stack.Id, valuable.Id), []);

        Assert.That(weaponInfo, Is.EqualTo(new WorldGetEquipmentInfoCommand.Result([LeaderEquipmentSlot.Artifact1, LeaderEquipmentSlot.Artifact2])));
        Assert.That(bannerInfo, Is.EqualTo(new WorldGetEquipmentInfoCommand.Result([LeaderEquipmentSlot.Banner])));
        Assert.That(potionInfo, Is.EqualTo(new WorldGetEquipmentInfoCommand.Result([LeaderEquipmentSlot.Battle1, LeaderEquipmentSlot.Battle2])));
        Assert.That(valuableInfo, Is.EqualTo(new WorldGetEquipmentInfoCommand.Result([])));
    }

    [Test]
    public void MissingLeaderAbilityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);

        ItemDefinition weapon = Item("weapon", ItemCategory.Weapon);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 10);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(weapon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommandError(
            new WorldGetEquipmentInfoCommand(stack.Id, weapon.Id),
            WorldCommandError.MissingLeaderAbility);
    }

    [Test]
    public void StackNotFoundTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 2);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 6);

        ItemDefinition weapon = Item("weapon", ItemCategory.Weapon);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 10);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(weapon)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommandError(
            new WorldGetEquipmentInfoCommand(new WorldStackId("Missing"), weapon.Id),
            WorldCommandError.StackNotFound);
    }
}
