using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class ExchangeTabViewModelTests
{
    private static UnitGridSlotViewModel FindSlot(UnitGridViewModel grid, GridPosition position)
    {
        foreach (UnitGridSlotViewModel slot in grid.Slots)
        {
            if (slot.Position == position)
            {
                return slot;
            }
        }

        throw new InvalidOperationException($"Slot ({position.Line}, {position.Flank}) was not found.");
    }

    private static IReadOnlyList<string> FormatUnitGrid(UnitGridViewModel grid)
    {
        List<string> rows = [];

        for (int row = 0; row < GridPosition.FlankCount; row++)
        {
            List<string> slots = [];

            for (int column = 0; column < GridPosition.LineCount; column++)
            {
                foreach (UnitGridSlotViewModel slot in grid.Slots)
                {
                    if (slot.IsVisible && slot.Row == row && slot.Column == column)
                    {
                        slots.Add(FormatSlot(slot));
                    }
                }
            }

            rows.Add(string.Join(" | ", slots));
        }

        return rows;
    }

    private static string FormatSlot(UnitGridSlotViewModel slot)
    {
        string content;

        if (slot.UnitId is { } unitId)
        {
            content = unitId.Value;
        }
        else if (slot.ShowsPurchaseHint)
        {
            content = "purchase hint";
        }
        else
        {
            content = "empty";
        }

        if (slot.IsSelected)
        {
            content = $"{content} (selected)";
        }

        if (slot.IsHighlighted)
        {
            content = $"{content} (highlighted)";
        }

        return content;
    }

    private static ItemDefinition Item(string name, ItemCategory category)
    {
        return new ItemDefinition(
            new ItemDefinitionId(name),
            new GlobalTextId(name),
            new GlobalTextId("desc"),
            category,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
    }

    private static LeaderEquipmentSlotViewModel FindEquipmentSlot(LeaderEquipmentViewModel equipment, LeaderEquipmentSlot slot)
    {
        foreach (LeaderEquipmentSlotViewModel candidate in equipment.Slots)
        {
            if (candidate.Slot == slot)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException($"Equipment slot {slot} was not found.");
    }

    private static IReadOnlyList<string> FormatEquipment(LeaderEquipmentViewModel equipment)
    {
        List<string> rows = [];

        foreach (LeaderEquipmentSlotViewModel slot in equipment.Slots)
        {
            string row = $"{slot.Slot}:";

            if (slot.ItemId is { } itemId)
            {
                row = $"{row} {itemId.Value}";
            }

            if (slot.IsHighlighted)
            {
                row = $"{row} (highlighted)";
            }

            rows.Add(row);
        }

        return rows;
    }

    [Test]
    public async Task UnitToOtherStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        UnitGridSlotViewModel source = FindSlot(screen.StackGrid, GridPosition.FrontCenter);
        UnitGridSlotViewModel target = FindSlot(screen.OtherStackGrid, GridPosition.FrontCenter);

        screen.DragDrop.BeginDrag(source.Reference);

        Assert.That(FormatUnitGrid(screen.StackGrid), Is.EqualTo([
            "empty (highlighted) | empty (highlighted)",
            "empty (highlighted) | soldier",
            "empty (highlighted) | leader (highlighted)"
        ]));
        Assert.That(FormatUnitGrid(screen.OtherStackGrid), Is.EqualTo([
            "empty (highlighted) | empty (highlighted)",
            "empty (highlighted) | empty (highlighted)",
            "otherLeader | empty (highlighted)"
        ]));

        await screen.DragDrop.DropAsync(target.Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];
        WorldStack updatedOtherStack = session.World.State.Stacks[otherStack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Units = TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)])
        }));
        Assert.That(updatedOtherStack, Is.EqualTo(otherStack with
        {
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (otherLeader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ])
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task UnitRepositionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        UnitGridSlotViewModel source = FindSlot(screen.StackGrid, GridPosition.FrontCenter);
        UnitGridSlotViewModel target = FindSlot(screen.StackGrid, GridPosition.BackCenter);

        screen.DragDrop.BeginDrag(source.Reference);
        await screen.DragDrop.DropAsync(target.Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.BackCenter)
                ])
        }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task ItemToOtherStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        ItemDefinition potionDefinition = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("Potion"),
            new GlobalTextId("Potion description"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem potionItem = new(new WorldItemId("Potion"), potionDefinition.Id, Charges: null);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potionItem])
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potionDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        InventoryItemViewModel source = screen.InventoryTransfer.Inventory.Items[0];
        InventoryViewModel target = screen.InventoryTransfer.OtherInventory;

        screen.DragDrop.BeginDrag(source.Reference);

        Assert.That(target.IsHighlighted, Is.True);
        Assert.That(screen.InventoryTransfer.Inventory.IsHighlighted, Is.False);

        await screen.DragDrop.DropAsync(target.DropReference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Inventory = WorldInventory.Empty }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Inventory = new WorldInventory([potionItem]) }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task ItemFromOtherStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        ItemDefinition potionDefinition = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("Potion"),
            new GlobalTextId("Potion description"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem potionItem = new(new WorldItemId("Potion"), potionDefinition.Id, Charges: null);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
                new WorldStackId("Hugin"),
                player.Id,
                new WorldPosition(5, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(otherLeader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potionItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potionDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        InventoryItemViewModel source = screen.InventoryTransfer.OtherInventory.Items[0];
        InventoryViewModel target = screen.InventoryTransfer.Inventory;

        screen.DragDrop.BeginDrag(source.Reference);
        await screen.DragDrop.DropAsync(target.DropReference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Inventory = new WorldInventory([potionItem]) }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Inventory = WorldInventory.Empty }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public void BothStacksTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        Assert.That(screen.TabHeader, Is.EqualTo("Exchange"));
        Assert.That(screen.Leader, Is.EqualTo(new StackLeaderViewModel(
            management,
            stack.Id,
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            [
                new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100 / 100"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Movement, null, "Movement", new StatValueViewModel(TextSpans.FromText("20 / 20"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Stack, null, "Units", new StatValueViewModel(TextSpans.FromText("2 / 3"), 0), null, null, null)
            ],
            new UnitDetailsViewModel(
                new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
                "name",
                TextSpans.FromText("description"),
                1,
                100,
                100,
                0,
                1000,
                0,
                false,
                false,
                false,
                false,
                new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), new UnitAttackAmountViewModel(new StatValueViewModel(TextSpans.FromText("10"), 0), false, null), false, null, null),
                null,
                null,
                [
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                ],
                null,
                null,
                new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
                [],
                new UnitPermanentModifierListViewModel([]),
                Summons: null,
                GrantedWards: null,
                BattleItems: []))));
        Assert.That(screen.OtherLeader, Is.EqualTo(new StackLeaderViewModel(
            management,
            otherStack.Id,
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            [
                new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100 / 100"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Movement, null, "Movement", new StatValueViewModel(TextSpans.FromText("20 / 20"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Stack, null, "Units", new StatValueViewModel(TextSpans.FromText("1 / 3"), 0), null, null, null)
            ],
            new UnitDetailsViewModel(
                new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
                "name",
                TextSpans.FromText("description"),
                1,
                100,
                100,
                0,
                1000,
                0,
                false,
                false,
                false,
                false,
                new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), new UnitAttackAmountViewModel(new StatValueViewModel(TextSpans.FromText("10"), 0), false, null), false, null, null),
                null,
                null,
                [
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                ],
                null,
                null,
                new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
                [],
                new UnitPermanentModifierListViewModel([]),
                Summons: null,
                GrantedWards: null,
                BattleItems: []))));
        Assert.That(FindSlot(screen.StackGrid, GridPosition.FrontBottom).HasUnit, Is.True);
        Assert.That(FindSlot(screen.StackGrid, GridPosition.FrontCenter).HasUnit, Is.True);
        Assert.That(FindSlot(screen.OtherStackGrid, GridPosition.FrontBottom).HasUnit, Is.True);
        Assert.That(FindSlot(screen.OtherStackGrid, GridPosition.FrontCenter).HasUnit, Is.False);
    }

    [Test]
    public async Task DisbandUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (otherLeader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindSlot(screen.StackGrid, GridPosition.FrontBottom).Reference);

        Assert.That(screen.DismissDropZone.IsVisible, Is.False);

        screen.DragDrop.EndDrag();
        screen.DragDrop.BeginDrag(FindSlot(screen.OtherStackGrid, GridPosition.FrontCenter).Reference);

        Assert.That(screen.DismissDropZone.IsVisible, Is.True);

        await screen.DragDrop.DropAsync(screen.DismissDropZone.DropReference);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with
        {
            Units = TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)])
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.TopScreen, Is.Null);
            Assert.That(screen.DismissDropZone.IsVisible, Is.False);
            Assert.That(screen.Game.Alert.Current, Is.Null);
        }
    }

    [Test]
    public async Task ItemGroupToOtherStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        ItemDefinition potionDefinition = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("Potion"),
            new GlobalTextId("Potion description"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
        ItemDefinition elixirDefinition = new(
            new ItemDefinitionId("elixir"),
            new GlobalTextId("Elixir"),
            new GlobalTextId("Elixir description"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem firstPotionItem = new(new WorldItemId("Potion1"), potionDefinition.Id, Charges: null);
        WorldItem elixirItem = new(new WorldItemId("Elixir"), elixirDefinition.Id, Charges: null);
        WorldItem secondPotionItem = new(new WorldItemId("Potion2"), potionDefinition.Id, Charges: null);
        WorldItem thirdPotionItem = new(new WorldItemId("Potion3"), potionDefinition.Id, Charges: null);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([firstPotionItem, elixirItem, secondPotionItem, thirdPotionItem])
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potionDefinition)
            .WithDefinition(elixirDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].GroupReference);
        await screen.DragDrop.DropAsync(screen.InventoryTransfer.OtherInventory.DropReference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Inventory = new WorldInventory([elixirItem]) }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Inventory = new WorldInventory([firstPotionItem, secondPotionItem, thirdPotionItem]) }));
        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => (item.Index, item.ItemId, item.Count)), Is.EqualTo([
            (Index: 0, new WorldItemId("Elixir"), Count: 1)
        ]));
        Assert.That(screen.InventoryTransfer.OtherInventory.Items.Select(item => (item.Index, item.ItemId, item.Count)), Is.EqualTo([
            (Index: 0, new WorldItemId("Potion3"), Count: 3)
        ]));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task TransferAllItemsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        ItemDefinition potionDefinition = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("Potion"),
            new GlobalTextId("Potion description"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem potionItem = new(new WorldItemId("Potion"), potionDefinition.Id, Charges: null);
        WorldItem secondPotionItem = new(new WorldItemId("SecondPotion"), potionDefinition.Id, Charges: null);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potionItem, secondPotionItem])
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potionDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        Assert.That(screen.TransferAllCommand.CanExecute(InventoryTransferDirection.ToOther), Is.True);
        Assert.That(screen.TransferAllCommand.CanExecute(InventoryTransferDirection.FromOther), Is.False);

        await screen.TransferAllCommand.ExecuteAsync(InventoryTransferDirection.ToOther);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Inventory = WorldInventory.Empty }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Inventory = new WorldInventory([potionItem, secondPotionItem]) }));
        Assert.That(screen.TransferAllCommand.CanExecute(InventoryTransferDirection.ToOther), Is.False);
        Assert.That(screen.TransferAllCommand.CanExecute(InventoryTransferDirection.FromOther), Is.True);
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task TransferItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        ItemDefinition potionDefinition = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("Potion"),
            new GlobalTextId("Potion description"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem potionItem = new(new WorldItemId("Potion"), potionDefinition.Id, Charges: null);
        WorldItem secondPotionItem = new(new WorldItemId("SecondPotion"), potionDefinition.Id, Charges: null);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potionItem, secondPotionItem])
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potionDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        await screen.InventoryTransfer.TransferItemAsync(screen.InventoryTransfer.Inventory.Items[0].GroupReference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Inventory = WorldInventory.Empty }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Inventory = new WorldInventory([potionItem, secondPotionItem]) }));

        await screen.InventoryTransfer.TransferItemAsync(screen.InventoryTransfer.OtherInventory.Items[0].GroupReference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Inventory = new WorldInventory([potionItem, secondPotionItem]) }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Inventory = WorldInventory.Empty }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task ItemOnUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        ItemDefinition potionDefinition = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("Potion"),
            new GlobalTextId("Potion description"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);

        WorldItem potionItem = new(new WorldItemId("Potion"), potionDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherSoldier = new(new WorldUnitId("otherSoldier"), soldierDefinition.Id, 30, 0, soldierDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
                new WorldStackId("Hugin"),
                player.Id,
                new WorldPosition(5, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [
                        (otherLeader, GridPosition.FrontBottom),
                        (otherSoldier, GridPosition.FrontCenter)
                    ]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potionItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Mage))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(potionDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.OtherInventory.Items[0].Reference);

        Assert.That(FormatUnitGrid(screen.StackGrid), Is.EqualTo([
            "empty | empty",
            "empty | soldier",
            "empty | leader"
        ]));
        Assert.That(FormatUnitGrid(screen.OtherStackGrid), Is.EqualTo([
            "empty | empty",
            "otherSoldier (highlighted) | empty",
            "otherLeader | empty"
        ]));

        await screen.DragDrop.DropAsync(FindSlot(screen.OtherStackGrid, GridPosition.FrontCenter).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with
        {
            Inventory = WorldInventory.Empty,
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (otherLeader, GridPosition.FrontBottom),
                    (otherSoldier with { Hitpoints = 35 }, GridPosition.FrontCenter)
                ])
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task ItemOnOtherStackUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        ItemDefinition potionDefinition = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("Potion"),
            new GlobalTextId("Potion description"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);

        WorldItem potionItem = new(new WorldItemId("Potion"), potionDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 30, 0, soldierDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherSoldier = new(new WorldUnitId("otherSoldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
                new WorldStackId("Hugin"),
                player.Id,
                new WorldPosition(5, 4),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [
                        (otherLeader, GridPosition.FrontBottom),
                        (otherSoldier, GridPosition.FrontCenter)
                    ]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potionItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Mage))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(potionDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.OtherInventory.Items[0].Reference);

        Assert.That(FormatUnitGrid(screen.StackGrid), Is.EqualTo([
            "empty | empty",
            "empty | soldier (highlighted)",
            "empty | leader"
        ]));
        Assert.That(FormatUnitGrid(screen.OtherStackGrid), Is.EqualTo([
            "empty | empty",
            "otherSoldier | empty",
            "otherLeader | empty"
        ]));

        await screen.DragDrop.DropAsync(FindSlot(screen.StackGrid, GridPosition.FrontCenter).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier with { Hitpoints = 35 }, GridPosition.FrontCenter)
                ])
        }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Inventory = WorldInventory.Empty }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task RenameOtherLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        management.RenameLeaderCommand.Execute(screen.OtherLeader);

        TextPromptViewModel prompt = Assert.IsOfType<TextPromptViewModel>(gameViewModel.TopScreen);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(prompt.Title, Is.EqualTo(new TextSpans([new TextSpan("Hero name", TextStyle.None)])));
            Assert.That(prompt.Message, Is.EqualTo("Enter a new name for your hero."));
            Assert.That(prompt.Text, Is.EqualTo("name"));
            Assert.That(prompt.MaxLength, Is.EqualTo(20));
        }

        prompt.Text = "Ardobert";

        await prompt.ConfirmCommand.ExecuteAsync(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
            Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with
            {
                Units = TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader with { Name = new LiteralUnitName("Ardobert") }, GridPosition.FrontBottom)])
            }));
            Assert.That(gameViewModel.TopScreen, Is.Null);
            Assert.That(screen.Game.Alert.Current, Is.Null);
            Assert.That(screen.StackGridTitle, Is.EqualTo("name's party"));
            Assert.That(screen.OtherStackGridTitle, Is.EqualTo("Ardobert's party"));
        }
    }

    [Test]
    public void EquipmentToggleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("potion", ItemCategory.PotionHeal);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, item)
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
                new WorldStackId("Hugin"),
                player.Id,
                new WorldPosition(5, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([item])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        Assert.That(screen.IsEquipmentVisible, Is.False);

        screen.ToggleEquipmentCommand.Execute(null);

        Assert.That(screen.IsEquipmentVisible, Is.True);
        Assert.That(FormatEquipment(screen.Equipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: potion",
            "Battle2:",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));
        Assert.That(FormatEquipment(screen.OtherEquipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1:",
            "Battle2:",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));

        screen.ToggleEquipmentCommand.Execute(null);

        Assert.That(screen.IsEquipmentVisible, Is.False);
    }

    [Test]
    public async Task EquipItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("potion", ItemCategory.PotionHeal);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([item])
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(FormatEquipment(screen.Equipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: (highlighted)",
            "Battle2: (highlighted)",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));
        Assert.That(FormatEquipment(screen.OtherEquipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: (highlighted)",
            "Battle2: (highlighted)",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.IsHighlighted, Is.False);
        Assert.That(screen.InventoryTransfer.OtherInventory.IsHighlighted, Is.True);

        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen.Equipment, LeaderEquipmentSlot.Battle2).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = WorldInventory.Empty,
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle2, item)
        }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task EquipItemOnOtherLeaderFromOwnInventoryTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("potion", ItemCategory.PotionHeal);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
                new WorldStackId("Hugin"),
                player.Id,
                new WorldPosition(5, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([item])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.OtherInventory.Items[0].Reference);

        Assert.That(FormatEquipment(screen.Equipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: (highlighted)",
            "Battle2: (highlighted)",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));
        Assert.That(FormatEquipment(screen.OtherEquipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: (highlighted)",
            "Battle2: (highlighted)",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.IsHighlighted, Is.True);
        Assert.That(screen.InventoryTransfer.OtherInventory.IsHighlighted, Is.False);

        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen.OtherEquipment, LeaderEquipmentSlot.Battle1).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with
        {
            Inventory = WorldInventory.Empty,
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, item)
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task MoveEquippedItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("potion", ItemCategory.PotionHeal);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, item)
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen.Equipment, LeaderEquipmentSlot.Battle1).Reference);

        Assert.That(FormatEquipment(screen.Equipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: potion",
            "Battle2: (highlighted)",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));
        Assert.That(FormatEquipment(screen.OtherEquipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: (highlighted)",
            "Battle2: (highlighted)",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.IsHighlighted, Is.True);
        Assert.That(screen.InventoryTransfer.OtherInventory.IsHighlighted, Is.True);

        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen.Equipment, LeaderEquipmentSlot.Battle2).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle2, item) }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task UnequipItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("potion", ItemCategory.PotionHeal);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, item)
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen.Equipment, LeaderEquipmentSlot.Battle1).Reference);

        Assert.That(screen.InventoryTransfer.Inventory.IsHighlighted, Is.True);
        Assert.That(screen.InventoryTransfer.OtherInventory.IsHighlighted, Is.True);

        await screen.DragDrop.DropAsync(screen.InventoryTransfer.Inventory.DropReference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([item]),
            Equipment = LeaderEquipment.Empty
        }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task EquippedItemToOtherInventoryTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("potion", ItemCategory.PotionHeal);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, item)
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen.Equipment, LeaderEquipmentSlot.Battle1).Reference);

        Assert.That(screen.InventoryTransfer.Inventory.IsHighlighted, Is.True);
        Assert.That(screen.InventoryTransfer.OtherInventory.IsHighlighted, Is.True);

        await screen.DragDrop.DropAsync(screen.InventoryTransfer.OtherInventory.DropReference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Equipment = LeaderEquipment.Empty }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Inventory = new WorldInventory([item]) }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task EquippedItemFromOtherLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("potion", ItemCategory.PotionHeal);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        WorldStack otherStack = TestHelpers.SimpleStack(
                new WorldStackId("Hugin"),
                player.Id,
                new WorldPosition(5, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, item)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen.OtherEquipment, LeaderEquipmentSlot.Battle1).Reference);

        Assert.That(FormatEquipment(screen.Equipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: (highlighted)",
            "Battle2: (highlighted)",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));
        Assert.That(FormatEquipment(screen.OtherEquipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: potion",
            "Battle2: (highlighted)",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.IsHighlighted, Is.True);
        Assert.That(screen.InventoryTransfer.OtherInventory.IsHighlighted, Is.True);

        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen.Equipment, LeaderEquipmentSlot.Battle2).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle2, item) }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Equipment = LeaderEquipment.Empty }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task InventoryItemToOtherLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("potion", ItemCategory.PotionHeal);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([item])
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(FormatEquipment(screen.OtherEquipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1: (highlighted)",
            "Battle2: (highlighted)",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));

        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen.OtherEquipment, LeaderEquipmentSlot.Battle1).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with { Inventory = WorldInventory.Empty }));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack with { Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, item) }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task MismatchedOtherLeaderSlotTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("potion", ItemCategory.PotionHeal);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, item)
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen.Equipment, LeaderEquipmentSlot.Battle1).Reference);

        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen.OtherEquipment, LeaderEquipmentSlot.Banner).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack));
        Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Error, IconMoniker.Warning, "The item cannot go in that slot", Details: null)));
    }

    [Test]
    public async Task OtherLeaderWithoutAbilityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.BannerUse
            };
        UnitDefinition otherLeaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("otherLeader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition itemDefinition = Item("banner", ItemCategory.Banner);
        WorldItem item = new(new WorldItemId("Item"), itemDefinition.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit otherLeader = new(new WorldUnitId("otherLeader"), otherLeaderDefinition.Id, 100, 0, otherLeaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(otherLeaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Banner, item)
            };

        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Hugin"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(otherLeader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(otherLeaderDefinition)
            .WithDefinition(itemDefinition)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Exchange, null, ScreenMusic.Keep, null, owner => new ExchangeTabViewModel(gameModel, gameViewModel, owner, stack.Id, otherStack.Id));
        ExchangeTabViewModel screen = Assert.IsOfType<ExchangeTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen.Equipment, LeaderEquipmentSlot.Banner).Reference);

        Assert.That(FormatEquipment(screen.OtherEquipment), Is.EqualTo([
            "Banner:",
            "Tome:",
            "Battle1:",
            "Battle2:",
            "Artifact1:",
            "Artifact2:",
            "Boots:"
        ]));

        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen.OtherEquipment, LeaderEquipmentSlot.Banner).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
        Assert.That(session.World.State.Stacks[otherStack.Id], Is.EqualTo(otherStack));
        Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Error, IconMoniker.Warning, "The leader lacks the ability to use this item", Details: null)));
    }
}
