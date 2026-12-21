using System.Collections.Immutable;
using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class WorldScreenQuickcastTests
{
    private static List<string> FormatQuickcast(IReadOnlyList<WorldQuickcastSlotViewModel> slots)
    {
        List<string> rows = [];

        foreach (WorldQuickcastSlotViewModel slot in slots)
        {
            if (slot.CastCommand.CanExecute(null))
            {
                rows.Add($"{slot.Hotkey} | {slot.SpellId.Value} | {FormatStatus(slot.Status)} | enabled");
            }
            else
            {
                rows.Add($"{slot.Hotkey} | {slot.SpellId.Value} | {FormatStatus(slot.Status)} | disabled");
            }
        }

        return rows;
    }

    private static string FormatStatus(OfferStatusViewModel status)
    {
        if (status.IsReasonVisible)
        {
            return Assert.NotNull(status.UnavailableReason);
        }
        else
        {
            return FormatPrice(Assert.NotNull(status.Price));
        }
    }

    private static string FormatPrice(OfferPriceViewModel price)
    {
        List<string> items = [];

        foreach (OfferPriceItemViewModel item in price.Items)
        {
            if (item.IsUnaffordable)
            {
                items.Add($"{item.Resource.Value} {item.Resource.Name.ToLowerInvariant()} (unaffordable)");
            }
            else
            {
                items.Add($"{item.Resource.Value} {item.Resource.Name.ToLowerInvariant()}");
            }
        }

        return string.Join(", ", items);
    }

    [Test]
    public async Task OrderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldSpellDefinitionId restoreId = new("restore");
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");

        WorldSpellDefinition restore = new(
            restoreId,
            new GlobalTextId("Restoration"),
            new GlobalTextId("Restores movement points"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        WorldSpellDefinition haste = new(
            hasteId,
            new GlobalTextId("Haste"),
            new GlobalTextId("Restores movement points everywhere"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: null,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        WorldSpellDefinition plague = new(
            plagueId,
            new GlobalTextId("Plague"),
            new GlobalTextId("Restores movement points at a price"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 2,
            new WorldResourceSet(0, 50, 0, 0, 0, 0),
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(100, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([], []),
            Spellbook = new WorldPlayerSpellbook([], [restoreId, hasteId, plagueId])
            {
                CastCounts = ImmutableSortedDictionary<WorldSpellDefinitionId, int>.Empty
                    .Add(plagueId, 2)
                    .Add(restoreId, 1)
            }
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(restore)
            .WithDefinition(haste)
            .WithDefinition(plague)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        session.World.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 0), AvoidBattles: false));

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | plague | Not enough resources | disabled",
            "2 | restore | 0 gold | enabled",
            "3 | haste | 0 gold | enabled"
        ]));

        await gameModel.World.DispatchCommandAsync(new WorldCastSpellCommand(hasteId, Target: null));

        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | plague | Not enough resources | disabled",
            "2 | haste | This spell has already been cast this turn | disabled",
            "3 | restore | 0 gold | enabled"
        ]));
    }

    [Test]
    public async Task LimitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);

        WorldSpellDefinition first = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("a"), new WorldRestoreMovementSpellEffect(10)) with { Level = 2 };
        WorldSpellDefinition second = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("b"), new WorldRestoreMovementSpellEffect(10)) with { Level = 1 };
        WorldSpellDefinition third = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("c"), new WorldRestoreMovementSpellEffect(10)) with { Level = 1 };
        WorldSpellDefinition fourth = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("d"), new WorldRestoreMovementSpellEffect(10)) with { Level = 3 };
        WorldSpellDefinition fifth = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("e"), new WorldRestoreMovementSpellEffect(10)) with { Level = 1 };
        WorldSpellDefinition sixth = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("f"), new WorldRestoreMovementSpellEffect(10)) with { Level = 2 };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Buildings = new WorldPlayerBuildings([], []),
            Spellbook = new WorldPlayerSpellbook([], [first.Id, second.Id, third.Id, fourth.Id, fifth.Id, sixth.Id])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(first)
            .WithDefinition(second)
            .WithDefinition(third)
            .WithDefinition(fourth)
            .WithDefinition(fifth)
            .WithDefinition(sixth)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        session.World.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 0), AvoidBattles: false));

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | b | 0 gold | enabled",
            "2 | c | 0 gold | enabled",
            "3 | e | 0 gold | enabled",
            "4 | a | 0 gold | enabled",
            "5 | f | 0 gold | enabled"
        ]));

        await gameModel.World.DispatchCommandAsync(new WorldCastSpellCommand(fourth.Id, new WorldSpellTarget(new WorldPosition(1, 0), Radius: 0)));

        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | d | This spell has already been cast this turn | disabled",
            "2 | b | 0 gold | enabled",
            "3 | c | 0 gold | enabled",
            "4 | e | 0 gold | enabled",
            "5 | a | 0 gold | enabled"
        ]));
    }

    [Test]
    public async Task TargetedCastTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldSpellDefinitionId restoreId = new("restore");
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");

        WorldSpellDefinition restore = new(
            restoreId,
            new GlobalTextId("Restoration"),
            new GlobalTextId("Restores movement points"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        WorldSpellDefinition haste = new(
            hasteId,
            new GlobalTextId("Haste"),
            new GlobalTextId("Restores movement points everywhere"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: null,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        WorldSpellDefinition plague = new(
            plagueId,
            new GlobalTextId("Plague"),
            new GlobalTextId("Restores movement points at a price"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 2,
            new WorldResourceSet(0, 50, 0, 0, 0, 0),
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(100, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([], []),
            Spellbook = new WorldPlayerSpellbook([], [restoreId, hasteId, plagueId])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(restore)
            .WithDefinition(haste)
            .WithDefinition(plague)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        session.World.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 0), AvoidBattles: false));

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.QuickcastSlots[1].CastCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.ActionPromptText, Is.EqualTo("Select a target for the spell on the map."));
        Assert.That(session.World.State.Stacks[stack.Id].MovementPoints, Is.EqualTo(8));
        Assert.That(world.QuickcastSlots.Select(slot => slot.IsSelected), Is.EqualTo([false, true, false]));

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);

        Assert.That(session.World.State.Stacks[stack.Id].MovementPoints, Is.EqualTo(9));
        Assert.That(world.Game.Alert.Current, Is.Null);
        Assert.That(world.QuickcastSlots.Select(slot => slot.IsSelected), Is.EqualTo([false, false, false]));
        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | restore | This spell has already been cast this turn | disabled",
            "2 | haste | 0 gold | enabled",
            "3 | plague | Not enough resources | disabled"
        ]));
    }

    [Test]
    public async Task GlobalCastTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldSpellDefinitionId restoreId = new("restore");
        WorldSpellDefinitionId hasteId = new("haste");
        WorldSpellDefinitionId plagueId = new("plague");

        WorldSpellDefinition restore = new(
            restoreId,
            new GlobalTextId("Restoration"),
            new GlobalTextId("Restores movement points"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        WorldSpellDefinition haste = new(
            hasteId,
            new GlobalTextId("Haste"),
            new GlobalTextId("Restores movement points everywhere"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: null,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        WorldSpellDefinition plague = new(
            plagueId,
            new GlobalTextId("Plague"),
            new GlobalTextId("Restores movement points at a price"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 2,
            new WorldResourceSet(0, 50, 0, 0, 0, 0),
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(100, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([], []),
            Spellbook = new WorldPlayerSpellbook([], [restoreId, hasteId, plagueId])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(restore)
            .WithDefinition(haste)
            .WithDefinition(plague)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        session.World.DispatchCommand(new WorldMoveStackCommand(stack.Id, new WorldPosition(1, 0), AvoidBattles: false));

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.QuickcastSlots[0].CastCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.ActionPromptText, Is.Null);
        Assert.That(session.World.State.Stacks[stack.Id].MovementPoints, Is.EqualTo(9));
        Assert.That(world.Game.Alert.Current, Is.Null);
        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | haste | This spell has already been cast this turn | disabled",
            "2 | restore | 0 gold | enabled",
            "3 | plague | Not enough resources | disabled"
        ]));
    }

    [Test]
    public async Task EnemyTurnTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 2);
        WorldSpellDefinitionId restoreId = new("restore");

        WorldSpellDefinition restore = new(
            restoreId,
            new GlobalTextId("Restoration"),
            new GlobalTextId("Restores movement points"),
            new GlobalTextId("+ 10% Move points"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [restoreId])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("HumanStack"),
            human.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack aiStack = TestHelpers.SimpleStack(
                new WorldStackId("AiStack"),
                ai.Id,
                new WorldPosition(2, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader3"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 6) with
            {
                Order = WorldStackOrder.Stand.Instance
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(restore)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | restore | 0 gold | enabled"
        ]));

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | restore | Not your turn | disabled"
        ]));
    }

    [Test]
    public async Task PinTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);

        WorldSpellDefinition first = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("a"), new WorldRestoreMovementSpellEffect(10));
        WorldSpellDefinition second = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("b"), new WorldRestoreMovementSpellEffect(10));
        WorldSpellDefinition third = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("c"), new WorldRestoreMovementSpellEffect(10));
        WorldSpellDefinition fourth = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("d"), new WorldRestoreMovementSpellEffect(10));

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Buildings = new WorldPlayerBuildings([], []),
            Spellbook = new WorldPlayerSpellbook([], [first.Id, second.Id, third.Id, fourth.Id])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(first)
            .WithDefinition(second)
            .WithDefinition(third)
            .WithDefinition(fourth)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldPinQuickcastSpellCommand(player.Id, 3, fourth.Id));
        await gameModel.World.DispatchCommandAsync(new WorldPinQuickcastSpellCommand(player.Id, 0, third.Id));

        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | c | 0 gold | enabled",
            "2 | a | 0 gold | enabled",
            "3 | b | 0 gold | enabled",
            "4 | d | 0 gold | enabled"
        ]));

        await gameModel.World.DispatchCommandAsync(new WorldUnpinQuickcastSpellCommand(player.Id, third.Id));

        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | a | 0 gold | enabled",
            "2 | b | 0 gold | enabled",
            "3 | c | 0 gold | enabled",
            "4 | d | 0 gold | enabled"
        ]));

        await gameModel.World.DispatchCommandAsync(new WorldPinQuickcastSpellCommand(player.Id, 4, first.Id));

        Assert.That(FormatQuickcast(world.QuickcastSlots), Is.EqualTo([
            "1 | b | 0 gold | enabled",
            "2 | c | 0 gold | enabled",
            "4 | d | 0 gold | enabled",
            "5 | a | 0 gold | enabled"
        ]));
    }
}
