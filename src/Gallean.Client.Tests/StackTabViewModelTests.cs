using System.Collections.Immutable;
using System.Collections.Specialized;
using System.IO.Compression;
using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class StackTabViewModelTests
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

    private static LeaderEquipmentSlotViewModel FindEquipmentSlot(StackTabViewModel screen, LeaderEquipmentSlot slot)
    {
        foreach (LeaderEquipmentSlotViewModel candidate in screen.Equipment.Slots)
        {
            if (candidate.Slot == slot)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException($"Equipment slot {slot} was not found.");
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

    private static UnitModifierDefinition WeaponModifier()
    {
        return TestHelpers.SimpleModifier("weapon-mod") with { Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(20, 0, 0) } };
    }

    private static ItemDefinition Weapon(UnitModifierDefinitionId modifierId)
    {
        return new ItemDefinition(
            new ItemDefinitionId("weapon1"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Weapon,
            WorldResourceSet.Empty,
            EquipmentModifierId: modifierId,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);
    }

    private static ItemDefinition HealingPotion(ItemDefinitionId id, int hitpoints)
    {
        return new ItemDefinition(
            id,
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(hitpoints),
            AnimationUnitId: null);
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

    private static IReadOnlyList<string> FormatInventoryFilters(InventoryViewModel inventory)
    {
        List<string> rows = [];

        foreach (InventoryFilterViewModel filter in inventory.Filters)
        {
            string content = $"{filter.Type}: {filter.Count}";

            if (filter.IsHotkeyVisible)
            {
                content = $"[{filter.Hotkey}] {content}";
            }

            if (filter == inventory.SelectedFilter)
            {
                content = $"{content} (selected)";
            }

            rows.Add(content);
        }

        return rows;
    }

    private static InventoryFilterViewModel FindInventoryFilter(InventoryViewModel inventory, InventoryFilterType type)
    {
        foreach (InventoryFilterViewModel filter in inventory.Filters)
        {
            if (filter.Type == type)
            {
                return filter;
            }
        }

        throw new InvalidOperationException($"Inventory filter {type} was not found.");
    }

    private static IReadOnlyList<string> FormatInventory(InventoryViewModel inventory)
    {
        List<string> rows = [];

        foreach (InventoryItemViewModel item in inventory.Items)
        {
            rows.Add($"{item.Name} x{item.Count}");
        }

        return rows;
    }

    [Test]
    public async Task RepositionsUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitGridSlotViewModel source = FindSlot(screen.UnitGrid, GridPosition.FrontCenter);
        UnitGridSlotViewModel target = FindSlot(screen.UnitGrid, GridPosition.BackCenter);

        screen.DragDrop.BeginDrag(source.Reference);

        Assert.That(FormatUnitGrid(screen.UnitGrid), Is.EqualTo([
            "empty (highlighted) | empty (highlighted)",
            "empty (highlighted) | soldier",
            "empty (highlighted) | leader (highlighted)"
        ]));

        await screen.DragDrop.DropAsync(target.Reference);

        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontCenter), Is.Not.SameAs(source));
        Assert.That(FindSlot(screen.UnitGrid, GridPosition.BackCenter), Is.Not.SameAs(target));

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
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task SwapUnitsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitGridSlotViewModel source = FindSlot(screen.UnitGrid, GridPosition.FrontBottom);
        UnitGridSlotViewModel target = FindSlot(screen.UnitGrid, GridPosition.FrontCenter);

        screen.DragDrop.BeginDrag(source.Reference);
        await screen.DragDrop.DropAsync(target.Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (soldier, GridPosition.FrontBottom),
                    (leader, GridPosition.FrontCenter)
                ])
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public void LargeUnitGridTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition largeDefinition = TestHelpers.SimpleUnitDefinition("large", maxHitpoints: 80, initiative: 40, damage: 20) with
        {
            IsLarge = true
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit large = new(new WorldUnitId("large"), largeDefinition.Id, 80, 0, largeDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(largeDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (large, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(largeDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.UnitGrid.Slots.Select(slot => (slot.Position, slot.Row, slot.Column, slot.ColumnSpan, slot.HasUnit, slot.IsVisible)), Is.EqualTo([
            (GridPosition.FrontBottom, Row: 2, Column: 1, ColumnSpan: 1, HasUnit: true, IsVisible: true),
            (GridPosition.FrontCenter, Row: 1, Column: 0, ColumnSpan: 2, HasUnit: true, IsVisible: true),
            (GridPosition.FrontTop, Row: 0, Column: 1, ColumnSpan: 1, HasUnit: false, IsVisible: true),
            (GridPosition.BackBottom, Row: 2, Column: 0, ColumnSpan: 1, HasUnit: false, IsVisible: true),
            (GridPosition.BackCenter, Row: 1, Column: 0, ColumnSpan: 2, HasUnit: false, IsVisible: false),
            (GridPosition.BackTop, Row: 0, Column: 0, ColumnSpan: 1, HasUnit: false, IsVisible: true)
        ]));
    }

    [Test]
    public async Task EquipItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse
            };

        UnitModifierDefinition weaponModifier = WeaponModifier();
        ItemDefinition weapon = Weapon(weaponModifier.Id);
        WorldItem weaponItem = new(new WorldItemId("Weapon"), weapon.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([weaponItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(weaponModifier)
            .WithDefinition(weapon)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.Equipment.Slots.Select(slot => (slot.Slot, HasItem: slot.ItemId is not null, slot.IsHighlighted)), Is.EqualTo([
            (LeaderEquipmentSlot.Banner, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Tome, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Battle1, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Battle2, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Artifact1, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Artifact2, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Boots, HasItem: false, IsHighlighted: false)
        ]));

        InventoryItemViewModel item = screen.InventoryTransfer.Inventory.Items[0];
        screen.DragDrop.BeginDrag(item.Reference);

        Assert.That(screen.Equipment.Slots.Select(slot => (slot.Slot, HasItem: slot.ItemId is not null, slot.IsHighlighted)), Is.EqualTo([
            (LeaderEquipmentSlot.Banner, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Tome, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Battle1, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Battle2, HasItem: false, IsHighlighted: false),
            (LeaderEquipmentSlot.Artifact1, HasItem: false, IsHighlighted: true),
            (LeaderEquipmentSlot.Artifact2, HasItem: false, IsHighlighted: true),
            (LeaderEquipmentSlot.Boots, HasItem: false, IsHighlighted: false)
        ]));

        LeaderEquipmentSlotViewModel artifactSlot = FindEquipmentSlot(screen, LeaderEquipmentSlot.Artifact1);
        await screen.DragDrop.DropAsync(artifactSlot.Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Inventory = WorldInventory.Empty,
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, weaponItem),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.FromEquipment(weaponModifier.Id)] }, GridPosition.FrontBottom, false)
                .Build()
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task UnequipItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse
            };

        UnitModifierDefinition weaponModifier = WeaponModifier();
        ItemDefinition weapon = Weapon(weaponModifier.Id);
        WorldItem weaponItem = new(new WorldItemId("Weapon"), weapon.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([weaponItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(weaponModifier)
            .WithDefinition(weapon)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen, LeaderEquipmentSlot.Artifact2).Reference);

        Assert.That(session.World.State.Stacks[stack.Id].Equipment, Is.EqualTo(
            LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact2, weaponItem)));
        Assert.That(screen.InventoryTransfer.Inventory.IsHighlighted, Is.False);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen, LeaderEquipmentSlot.Artifact2).Reference);

        Assert.That(screen.InventoryTransfer.Inventory.IsHighlighted, Is.True);

        await screen.DragDrop.DropAsync(screen.InventoryTransfer.Inventory.DropReference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack));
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

        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 30, 0, soldierDefinition.Level, [], null, false);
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
            .WithDefinition(potion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).IsHighlighted, Is.False);
        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).IsHighlighted, Is.False);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).IsHighlighted, Is.False);
        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).IsHighlighted, Is.True);

        await screen.DragDrop.DropAsync(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Inventory = WorldInventory.Empty,
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier with { Hitpoints = 35 }, GridPosition.FrontCenter)
                ])
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task SpellItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.WandScrollUse
            };

        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldSpellDefinition spell = new(
            new WorldSpellDefinitionId("heal"),
            new GlobalTextId("name"),
            new GlobalTextId("description"),
            new GlobalTextId("effect"),
            WorldRace.Elf,
            Level: 1,
            CastingCost: WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: null,
            new WorldHealSpellEffect(5),
            AiType: WorldAiSpellType.All);

        ItemDefinition scroll = new(
            new ItemDefinitionId("scroll1"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Scroll,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new SpellItemEffect(spell.Id, WorldResourceSet.Empty),
            AnimationUnitId: null);

        WorldItem scrollItem = new(new WorldItemId("Scroll"), scroll.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 30, 0, soldierDefinition.Level, [], null, false);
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
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([scrollItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Mage))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(spell)
            .WithDefinition(scroll)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.SpellDropZone.IsVisible, Is.False);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(screen.SpellDropZone.IsVisible, Is.True);
        Assert.That(screen.SpellDropZone.Content, Is.EqualTo("Use name"));
        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).IsHighlighted, Is.False);

        screen.DragDrop.EndDrag();

        Assert.That(screen.SpellDropZone.IsVisible, Is.False);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(screen.SpellDropZone.DropReference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Inventory = WorldInventory.Empty,
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier with { Hitpoints = 35 }, GridPosition.FrontCenter)
                ])
        }));
        Assert.That(screen.SpellDropZone.IsVisible, Is.False);
    }

    [Test]
    public async Task ItemOnUnwoundedUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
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
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potionItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(potion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).IsHighlighted, Is.False);

        await screen.DragDrop.DropAsync(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
        Alert alert = Assert.NotNull(screen.Game.Alert.Current);
        Assert.That(alert, Is.EqualTo(new Alert(AlertType.Error, IconMoniker.Warning, "The unit is not wounded", Details: null)));
    }

    [Test]
    public void LeaderSummaryTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screen.Leader, Is.EqualTo(new StackLeaderViewModel(
                management,
                stack.Id,
                new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("leader")) { ModId = null },
                "name",
                [
                    new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100 / 100"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Movement, null, "Movement", new StatValueViewModel(TextSpans.FromText("20 / 20"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Stack, null, "Units", new StatValueViewModel(TextSpans.FromText("2 / 3"), 0), null, null, null)
                ],
                new UnitDetailsViewModel(
                    new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("leader")) { ModId = null },
                    "name",
                    TextSpans.FromText("description"),
                    1,
                    100,
                    100,
                    0,
                    1000,
                    false,
                    false,
                    false,
                    false,
                    new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
                    new StatValueViewModel(TextSpans.FromText("10"), 0),
                    false,
                    null,
                    null,
                    null,
                    [
                        new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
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
            Assert.That(screen.StackGridTitle, Is.EqualTo("name's party"));
            Assert.That(screen.StackLeadership, Is.EqualTo("2 / 3"));
        }
    }

    [Test]
    public void LeaderAbilitiesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitModifierDefinition banner = TestHelpers.SimpleModifier("banner") with { Effects = TestHelpers.SimpleModifierEffects() with { LeaderAbilities = LeaderAbility.BannerUse } };
        UnitModifierDefinition armor = TestHelpers.SimpleModifier("armor") with { Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) } };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse | LeaderAbility.OrbUse
            };
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(
            new WorldUnitId("leader"),
            leaderDefinition.Id,
            100,
            0,
            leaderDefinition.Level,
            [UnitModifier.Permanent(banner.Id), UnitModifier.Permanent(armor.Id)],
            null,
            false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .AddUnitModifier(banner)
            .AddUnitModifier(armor)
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(banner)
            .WithDefinition(armor)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.Leader, Is.EqualTo(new StackLeaderViewModel(
            management,
            stack.Id,
            new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("leader")) { ModId = null },
            "name",
            [
                new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100 / 100"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Movement, null, "Movement", new StatValueViewModel(TextSpans.FromText("20 / 20"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Stack, null, "Units", new StatValueViewModel(TextSpans.FromText("2 / 3"), 0), null, null, null)
            ],
            new UnitDetailsViewModel(
                new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("leader")) { ModId = null },
                "name",
                TextSpans.FromText("description"),
                1,
                100,
                100,
                0,
                1000,
                false,
                false,
                false,
                false,
                new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
                new StatValueViewModel(TextSpans.FromText("10"), 0),
                false,
                null,
                null,
                null,
                [
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                    new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 10), null, null, null),
                    new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                ],
                null,
                null,
                new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
                [],
                new UnitPermanentModifierListViewModel(
                    [
                        new UnitPermanentModifierViewModel(IconMoniker.ModifierAbilityWeaponArmorUse, null, "X000TGA001", "X000TGA101", "Innate", null, 1),
                        new UnitPermanentModifierViewModel(IconMoniker.ModifierAbilityOrbUse, null, "X000TGA005", "X000TGA105", "Innate", null, 1),
                        new UnitPermanentModifierViewModel(IconMoniker.ModifierAbilityBannerUse, new AssetIconKey.Modifier(banner.Id) { ModId = null }, "description", null, "Permanent", "X000TGA003", 1),
                        new UnitPermanentModifierViewModel(IconMoniker.ModifierArmor, null, "+10 armor", null, "Permanent", null, 1)
                    ]),
                Summons: null,
                GrantedWards: null,
                BattleItems: []))));
    }

    [Test]
    public void NamedLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], Name: new LiteralUnitName("Ardobert"), IsTypeLocked: false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 0, soldierDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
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
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);
        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);
        UnitDetailsViewModel soldierDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Details);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screen.StackGridTitle, Is.EqualTo("Ardobert's party"));
            Assert.That(leaderDetails.Name, Is.EqualTo("Ardobert"));
            Assert.That(soldierDetails.Name, Is.EqualTo("name"));
        }
    }

    [Test]
    public void InspectUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 35, 999, soldierDefinition.Level, [], null, false);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitGridSlotViewModel emptySlot = FindSlot(screen.UnitGrid, GridPosition.BackTop);
        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);
        UnitDetailsViewModel soldierDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Details);

        gameViewModel.ShowDetails(leaderDetails);
        DetailsViewModel details = Assert.IsOfType<DetailsViewModel>(gameViewModel.TopScreen);

        gameViewModel.HideDetails();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(emptySlot.Details, Is.Null);
            Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
                new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
                "name",
                TextSpans.FromText("description"),
                1,
                100,
                100,
                0,
                1000,
                false,
                false,
                false,
                false,
                new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
                new StatValueViewModel(TextSpans.FromText("10"), 0),
                false,
                null,
                null,
                null,
                [
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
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
                BattleItems: [])));
            Assert.That(soldierDetails, Is.EqualTo(new UnitDetailsViewModel(
                new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(soldierDefinition.Id)) { ModId = null },
                "name",
                TextSpans.FromText("description"),
                1,
                35,
                35,
                999,
                1000,
                false,
                true,
                false,
                false,
                new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
                new StatValueViewModel(TextSpans.FromText("10"), 0),
                false,
                null,
                null,
                null,
                [
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                    new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                ],
                null,
                null,
                null,
                [],
                new UnitPermanentModifierListViewModel([]),
                Summons: null,
                GrantedWards: null,
                BattleItems: [])));
            Assert.That(details.Content, Is.EqualTo(leaderDetails));
            Assert.That(gameViewModel.TopScreen, Is.Null);
        }
    }

    [Test]
    public async Task LeaderUpgradeSelectionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        UnitModifierDefinition bannerModifier = new(
            new UnitModifierDefinitionId("banner-mod"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("description"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.BannerUse,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: []);

        UnitModifierDefinition orbModifier = new(
            new UnitModifierDefinitionId("orb-mod"),
            NameTextId: null,
            DescriptionTextId: new GlobalTextId("description"),
            new UnitModifierEffects(
                MoveAbility: UnitMoveAbility.None,
                MaxMovement: default,
                Leadership: default,
                VisionRadius: default,
                Negotiate: default,
                Hitpoints: default,
                RegenerationPercent: 0,
                Armor: default,
                Initiative: default,
                ExperienceKilled: default,
                ExperienceNextLevel: default,
                ExperienceGainedPercent: 0,
                Damage: default,
                Accuracy: default,
                Heal: default,
                DrainPercent: 0,
                CriticalHit: null,
                CriticalHitDamagePercent: 0,
                CriticalHitAccuracy: 0,
                MaxCriticalHitDamagePercent: 0,
                ReduceLevelExperience: 0,
                ReduceLevelCount: 0,
                ReduceLevelResistancePercent: 0,
                AttackId: null,
                RemoveSecondaryAttack: false,
                AttackType: null,
                AttackConversion: null,
                AttackSource: null,
                AttackReach: null,
                AttackDamageRatioPercent: null,
                AttackDamageRatioBonus: 0,
                RepeatAttackDamageRatio: false,
                AttackIsInfinite: null,
                AttackInfiniteChancePercent: 0,
                AttackLevelBonus: 0,
                AttacksTwice: null,
                AttackProtectionPercent: 0,
                IgnoreAttackProtection: false,
                CanBeIntimidated: false,
                AttackStatusUnits: [],
                AttackWardModifierIds: [],
                ModifierChances: [],
                PickModifierIds: [],
                AttackChancePickPercent: 0,
                AttackWoundChancePickPercent: 0,
                SummonLevelBonus: 0,
                DoppelgangerLevelBonus: 0,
                TransformSelfLevelBonus: 0,
                SummonExperiencePercent: 0,
                DoppelgangerExperiencePercent: 0,
                TransformSelfExperiencePercent: 0,
                WeakenSpellResistancePercent: 0,
                BoostSpellStrengthPercent: 0,
                FastRetreat: false,
                PurchaseDiscountPercent: 0,
                LeaderAbilities: LeaderAbility.OrbUse,
                DowngradedWardSources: [],
                Wards: []),
            ConditionalEffects: [],
            GroupModifiers: [],
            WorldModifiers: []);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder().Place(leader, GridPosition.FrontBottom, false).Build(),
                movementPoints: 20) with
            {
                PendingLeaderUpgrades = 1
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(bannerModifier)
            .WithDefinition(orbModifier)
            .WithLeaderUpgrade(new LeaderUpgradeDefinition(
                player.LordId,
                bannerModifier.Id,
                MinLevel: 1,
                LeaderCategory: null,
                Priority: 80,
                new GlobalTextId("banner-name"),
                new GlobalTextId("banner-description")))
            .WithLeaderUpgrade(new LeaderUpgradeDefinition(
                player.LordId,
                orbModifier.Id,
                MinLevel: 5,
                LeaderCategory: null,
                Priority: 95,
                new GlobalTextId("orb-name"),
                new GlobalTextId("orb-description")))
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        gameViewModel.OpenScreen(new LeaderUpgradeViewModel(gameModel, gameViewModel, stack.Id));

        LeaderUpgradeViewModel upgrades = Assert.IsOfType<LeaderUpgradeViewModel>(gameViewModel.TopScreen);

        Assert.That(upgrades.Options.Select(option => (option.Name.Text, option.Description.Text, option.Status.UnavailableReason)), Is.EqualTo<(string, string, string?)[]>([
            ("banner-name", "banner-description", null)
        ]));

        Assert.That(upgrades.LearnCommand.CanExecute(null), Is.False);

        upgrades.Options[0].SelectCommand.Execute(null);

        Assert.That(upgrades.Options.Select(option => (option.Name.Text, option.IsSelected)), Is.EqualTo([
            ("banner-name", true)
        ]));
        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(upgrades));
        Assert.That(upgrades.LearnCommand.CanExecute(null), Is.True);

        await upgrades.LearnCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Modifiers = [UnitModifier.Permanent(bannerModifier.Id)] }, GridPosition.FrontBottom, false)
                .Build(),
            PendingLeaderUpgrades = 0
        }));
        Assert.That(gameViewModel.TopScreen, Is.Null);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.DismissDropZone.IsVisible, Is.False);

        screen.DragDrop.BeginDrag(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Reference);

        Assert.That(screen.DismissDropZone.IsVisible, Is.False);

        screen.DragDrop.EndDrag();
        screen.DragDrop.BeginDrag(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Reference);

        Assert.That(screen.DismissDropZone.IsVisible, Is.True);
        Assert.That(screen.DismissDropZone.Content, Is.EqualTo("Dismiss name"));

        await screen.DragDrop.DropAsync(screen.DismissDropZone.DropReference);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(prompt.Title, Is.EqualTo(new TextSpans([new TextSpan("Dismiss unit", TextStyle.None)])));
            Assert.That(prompt.Message, Is.EqualTo(new TextSpans([new TextSpan("Are you sure you want to dismiss ", TextStyle.None), new TextSpan("name", TextStyle.Bold), new TextSpan("?", TextStyle.None)])));
            Assert.That(prompt.ConfirmLabel, Is.EqualTo("Dismiss"));
        }

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Units = TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)])
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.TopScreen, Is.Null);
            Assert.That(screen.DismissDropZone.IsVisible, Is.False);
            Assert.That(screen.Game.Alert.Current, Is.Null);
        }
    }

    [Test]
    public async Task DisbandCancelTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());
        WorldState initialState = session.World.State;

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Reference);
        await screen.DragDrop.DropAsync(screen.DismissDropZone.DropReference);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        prompt.CloseCommand.Execute(null);

        Assert.That(session.World.State, Is.EqualTo(initialState));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.TopScreen, Is.Null);
            Assert.That(screen.DismissDropZone.IsVisible, Is.False);
        }
    }

    [Test]
    public void TalismanChargesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.TalismanUse
            };

        ItemDefinition talisman = new(
            new ItemDefinitionId("talisman1"),
            new GlobalTextId("Talisman of Fire"),
            new GlobalTextId("desc"),
            ItemCategory.Talisman,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion1"), 20);
        WorldItem talismanItem = new(new WorldItemId("Talisman"), talisman.Id, Charges: 3);
        WorldItem equippedTalismanItem = new(new WorldItemId("EquippedTalisman"), talisman.Id, Charges: 1);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([talismanItem, potionItem]),
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, equippedTalismanItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(talisman)
            .WithDefinition(potion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => item.Name), Is.EqualTo([
            "Talisman of Fire (3)",
            "name"
        ]));

        Assert.That(screen.Equipment.Slots.Select(slot => slot.Details?.Name.Text), Is.EqualTo([
            null,
            null,
            "Talisman of Fire (1)",
            null,
            null,
            null,
            null
        ]));
    }

    [Test]
    public async Task SlotRefreshTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        List<(NotifyCollectionChangedAction Action, int Index)> changes = [];
        screen.UnitGrid.Slots.CollectionChanged += (sender, e) => changes.Add((e.Action, e.NewStartingIndex));

        await FindSlot(screen.UnitGrid, GridPosition.FrontCenter).SelectCommand.ExecuteAsync(null);

        Assert.That(FormatUnitGrid(screen.UnitGrid), Is.EqualTo([
            "empty | empty",
            "empty | soldier (selected)",
            "empty | leader"
        ]));
        Assert.That(changes, Is.Empty);

        await FindSlot(screen.UnitGrid, GridPosition.FrontCenter).SelectCommand.ExecuteAsync(null);

        Assert.That(FormatUnitGrid(screen.UnitGrid), Is.EqualTo([
            "empty | empty",
            "empty | soldier (selected)",
            "empty | leader"
        ]));
        Assert.That(changes, Is.Empty);
    }

    [Test]
    public async Task SwapEquippedItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition equippedPotion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        ItemDefinition carriedPotion = HealingPotion(new ItemDefinitionId("potion2"), 20);
        WorldItem equippedPotionItem = new(new WorldItemId("EquippedPotion"), equippedPotion.Id, Charges: null);
        WorldItem carriedPotionItem = new(new WorldItemId("CarriedPotion"), carriedPotion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([carriedPotionItem]),
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, equippedPotionItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(equippedPotion)
            .WithDefinition(carriedPotion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(screen.Equipment.Slots.Select(slot => (slot.Slot, slot.ItemId, slot.IsHighlighted)), Is.EqualTo([
            (LeaderEquipmentSlot.Banner, ItemId: (ItemDefinitionId?)null, IsHighlighted: false),
            (LeaderEquipmentSlot.Tome, ItemId: null, IsHighlighted: false),
            (LeaderEquipmentSlot.Battle1, ItemId: equippedPotion.Id, IsHighlighted: true),
            (LeaderEquipmentSlot.Battle2, ItemId: null, IsHighlighted: true),
            (LeaderEquipmentSlot.Artifact1, ItemId: null, IsHighlighted: false),
            (LeaderEquipmentSlot.Artifact2, ItemId: null, IsHighlighted: false),
            (LeaderEquipmentSlot.Boots, ItemId: null, IsHighlighted: false)
        ]));

        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle1).Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([equippedPotionItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, carriedPotionItem)
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task DragItemToEquipmentTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potionItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle2).Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Inventory = WorldInventory.Empty,
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle2, potionItem)
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task DragEquipmentToInventoryTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, potionItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle1).Reference);
        await screen.DragDrop.DropAsync(screen.InventoryTransfer.Inventory.DropReference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([potionItem]),
            Equipment = LeaderEquipment.Empty
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task DragItemOntoOccupiedSlotTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition equippedPotion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        ItemDefinition carriedPotion = HealingPotion(new ItemDefinitionId("potion2"), 20);
        WorldItem equippedPotionItem = new(new WorldItemId("EquippedPotion"), equippedPotion.Id, Charges: null);
        WorldItem carriedPotionItem = new(new WorldItemId("CarriedPotion"), carriedPotion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([carriedPotionItem]),
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, equippedPotionItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(equippedPotion)
            .WithDefinition(carriedPotion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle1).Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([equippedPotionItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, carriedPotionItem)
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task DragBetweenEquipmentSlotsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition firstPotion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        ItemDefinition secondPotion = HealingPotion(new ItemDefinitionId("potion2"), 20);
        WorldItem firstPotionItem = new(new WorldItemId("FirstPotion"), firstPotion.Id, Charges: null);
        WorldItem secondPotionItem = new(new WorldItemId("SecondPotion"), secondPotion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty
                    .With(LeaderEquipmentSlot.Battle1, firstPotionItem)
                    .With(LeaderEquipmentSlot.Battle2, secondPotionItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(firstPotion)
            .WithDefinition(secondPotion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle1).Reference);

        Assert.That(screen.Equipment.Slots.Select(slot => (slot.Slot, slot.IsHighlighted)), Is.EqualTo([
            (LeaderEquipmentSlot.Banner, IsHighlighted: false),
            (LeaderEquipmentSlot.Tome, IsHighlighted: false),
            (LeaderEquipmentSlot.Battle1, IsHighlighted: false),
            (LeaderEquipmentSlot.Battle2, IsHighlighted: true),
            (LeaderEquipmentSlot.Artifact1, IsHighlighted: false),
            (LeaderEquipmentSlot.Artifact2, IsHighlighted: false),
            (LeaderEquipmentSlot.Boots, IsHighlighted: false)
        ]));

        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle2).Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([secondPotionItem]),
            Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle2, firstPotionItem)
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task DragItemToUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 30, 0, soldierDefinition.Level, [], null, false);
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
            .WithDefinition(potion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Inventory = WorldInventory.Empty,
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier with { Hitpoints = 35 }, GridPosition.FrontCenter)
                ])
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task DragEquippedItemToUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 100, initiative: 50, damage: 10);

        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 10, 0, soldierDefinition.Level, [], null, false);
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
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, potionItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(potion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DragDrop.BeginDrag(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle1).Reference);
        await screen.DragDrop.DropAsync(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Reference);

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack, Is.EqualTo(stack with
        {
            Equipment = LeaderEquipment.Empty,
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (soldier with { Hitpoints = 80 }, GridPosition.FrontCenter)
                ])
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public void InspectMaxLevelUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition summonDefinition = TestHelpers.SimpleUnitDefinition("summon", maxHitpoints: 35, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Summon
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit summon = new(new WorldUnitId("summon"), summonDefinition.Id, 35, 0, summonDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(summonDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (summon, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(summonDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel summonDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Details);

        Assert.That(summonDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(summonDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            35,
            35,
            1000,
            1000,
            true,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("10"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            null,
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectModifiedUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(20, 0, 0),
                Armor = new UnitStatModifier(15, 0, 0),
                Initiative = new UnitStatModifier(0, 10, 0),
                Damage = new UnitStatModifier(0, 50, 0),
                Accuracy = new UnitStatModifier(-10, 0, 0)
            }
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 120, 0, leaderDefinition.Level, [UnitModifier.Permanent(modifier.Id)], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(modifier)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(modifier)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            120,
            120,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("10"), 5),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 15), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), -10), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 5), null, null, null)
            ],
            null,
            null,
            new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
            [],
            new UnitPermanentModifierListViewModel(
                [
                    new UnitPermanentModifierViewModel(IconMoniker.ModifierHitpoint, null, "+20 hit points", null, "Permanent", null, 1),
                    new UnitPermanentModifierViewModel(IconMoniker.ModifierArmor, null, "+15 armor", null, "Permanent", null, 1),
                    new UnitPermanentModifierViewModel(IconMoniker.ModifierDamage, null, "+50% damage", null, "Permanent", null, 1),
                    new UnitPermanentModifierViewModel(IconMoniker.ModifierAccuracy, null, "-10 accuracy", null, "Permanent", null, 1),
                    new UnitPermanentModifierViewModel(IconMoniker.ModifierInitiative, null, "+10% initiative", null, "Permanent", null, 1)
                ]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectSecondaryAttackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Accuracy = new UnitStatModifier(-10, 0, 0)
            }
        };
        UnitAttackDefinition secondaryAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("paralyze"), initiative: 50, damage: 0, accuracy: 60, reach: UnitAttackReach.Adjacent) with { Type = UnitAttackType.Paralyze, Source = UnitAttackSource.Mind };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with { SecondaryAttack = secondaryAttack },
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [UnitModifier.Permanent(modifier.Id)], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(modifier)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(modifier)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("10"), 0),
            false,
            null,
            new UnitAttackViewModel("Paralyze", new UnitAttackSourceViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor), false, null, null),
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), -10), new StatValueViewModel(TextSpans.FromText("60%"), 0), null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
            [],
            new UnitPermanentModifierListViewModel([new UnitPermanentModifierViewModel(IconMoniker.ModifierAccuracy, null, "-10 accuracy", null, "Permanent", null, 1)]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectSecondaryHealTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitAttackDefinition attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("ward"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with { Type = UnitAttackType.GiveProtection, Source = UnitAttackSource.Life };
        UnitAttackDefinition secondaryAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("heal"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with { Type = UnitAttackType.Heal, Source = UnitAttackSource.Life, Heal = 50 };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 0) with { Attack = attack, SecondaryAttack = secondaryAttack },
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("50"), 0),
            false,
            null,
            new UnitAttackViewModel("Heal", new UnitAttackSourceViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor), false, null, null),
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackCenter, BattleSide.Attacker, GridPosition.FrontCenter, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.IncreaseColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectSecondaryReduceDamageTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitAttackDefinition secondaryAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("weaken"), initiative: 50, damage: 0, accuracy: 80, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.ReduceDamage,
            Source = UnitAttackSource.Mind,
            Level = 1
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 100) with { SecondaryAttack = secondaryAttack },
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("100"), 0),
            false,
            null,
            new UnitAttackViewModel("Reduce damage by 50%", new UnitAttackSourceViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor), false, null, null),
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), new StatValueViewModel(TextSpans.FromText("80%"), 0), null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectSecondaryReduceInitiativeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitAttackDefinition secondaryAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slow"), initiative: 50, damage: 0, accuracy: 80, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.ReduceInitiative,
            Source = UnitAttackSource.Mind,
            Level = 1
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 100) with { SecondaryAttack = secondaryAttack },
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("100"), 0),
            false,
            null,
            new UnitAttackViewModel("Reduce initiative by 50%", new UnitAttackSourceViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor), false, null, null),
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), new StatValueViewModel(TextSpans.FromText("80%"), 0), null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectAlternativeAttackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitAttackDefinition alternativeAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 80, reach: UnitAttackReach.Adjacent) with { NameTextId = new GlobalTextId("slash") };
        UnitAttackDefinition attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("doppelganger"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Doppelganger,
            Source = UnitAttackSource.Mind,
            AlternativeAttackId = alternativeAttack.Id
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 0) with { Attack = attack },
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddAttack(alternativeAttack)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(alternativeAttack)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("30"), 0),
            false,
            null,
            null,
            new UnitAttackViewModel("or slash", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Melee)", TextStyle.Italic)]), 0), null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.FrontBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Muted)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), new StatValueViewModel(TextSpans.FromText("80%"), 0), null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectUpgradedLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitModifierDefinition leadership = TestHelpers.SimpleModifier("leadership") with { Effects = TestHelpers.SimpleModifierEffects() with { Leadership = new UnitStatModifier(1, 0, 0) } };
        UnitModifierDefinition moreLeadership = TestHelpers.SimpleModifier("more-leadership") with { Effects = TestHelpers.SimpleModifierEffects() with { Leadership = new UnitStatModifier(1, 0, 0) } };
        UnitModifierDefinition pathfinding = TestHelpers.SimpleModifier("pathfinding") with { Effects = TestHelpers.SimpleModifierEffects() with { MaxMovement = new UnitStatModifier(0, 20, 0) } };
        UnitModifierDefinition armor = TestHelpers.SimpleModifier("armor") with { Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) } };
        UnitModifierDefinition plate = TestHelpers.SimpleModifier("plate") with { Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(15, 0, 0) } };
        UnitModifierDefinition swiftness = TestHelpers.SimpleModifier("swiftness") with { Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(0, 20, 0) } };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(
            new WorldUnitId("leader"),
            leaderDefinition.Id,
            100,
            0,
            leaderDefinition.Level,
            [
                UnitModifier.Permanent(leadership.Id),
                UnitModifier.Permanent(pathfinding.Id),
                UnitModifier.Permanent(armor.Id),
                UnitModifier.FromEquipment(plate.Id),
                new UnitModifier(swiftness.Id, RemainingTurns: 2),
                UnitModifier.Permanent(moreLeadership.Id)
            ],
            null,
            false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(leadership)
            .AddUnitModifier(moreLeadership)
            .AddUnitModifier(pathfinding)
            .AddUnitModifier(armor)
            .AddUnitModifier(plate)
            .AddUnitModifier(swiftness)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(leadership)
            .WithDefinition(moreLeadership)
            .WithDefinition(pathfinding)
            .WithDefinition(armor)
            .WithDefinition(plate)
            .WithDefinition(swiftness)
            .WithLeaderUpgrade(new LeaderUpgradeDefinition(
                player.LordId,
                leadership.Id,
                MinLevel: 3,
                LeaderCategory: null,
                Priority: 99,
                new GlobalTextId("leadership-name"),
                new GlobalTextId("leadership-description")))
            .WithLeaderUpgrade(new LeaderUpgradeDefinition(
                player.LordId,
                moreLeadership.Id,
                MinLevel: 6,
                LeaderCategory: null,
                Priority: 99,
                new GlobalTextId("leadership-name"),
                new GlobalTextId("leadership-description")))
            .WithLeaderUpgrade(new LeaderUpgradeDefinition(
                player.LordId,
                pathfinding.Id,
                MinLevel: 2,
                LeaderCategory: null,
                Priority: 80,
                new GlobalTextId("pathfinding-name"),
                new GlobalTextId("pathfinding-description")))
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("10"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 25), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 10), null, null, null)
            ],
            null,
            null,
            new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("5"), 0), null, null, null),
            [new UnitModifierStatusViewModel(UnitModifierCategory.Magic, UnitModifierType.Boost, [new UnitModifierViewModel("+20% initiative", TrSpans("turns left: {0:*}", 1), UnitModifierCategory.Magic, UnitModifierType.Boost)])],
            new UnitPermanentModifierListViewModel(
                [
                    new UnitPermanentModifierViewModel(IconMoniker.ModifierLeadership, new AssetIconKey.Modifier(leadership.Id) { ModId = null }, "leadership-name", "leadership-description", "Permanent", "+2 leadership", 2),
                    new UnitPermanentModifierViewModel(IconMoniker.ModifierMovement, new AssetIconKey.Modifier(pathfinding.Id) { ModId = null }, "pathfinding-name", "pathfinding-description", "Permanent", "+20% movement", 1),
                    new UnitPermanentModifierViewModel(IconMoniker.ModifierArmor, null, "+25 armor", null, "Permanent +10, From equipment +15", null, 1)
                ]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public async Task PotionHitpointsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 10, 0, soldierDefinition.Level, [], null, false);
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
            .WithDefinition(potion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitGridSlotViewModel soldierSlot = FindSlot(screen.UnitGrid, GridPosition.FrontCenter);

        Assert.That(soldierSlot.Hitpoints, Is.EqualTo(11));

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(soldierSlot.Reference);

        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontCenter), Is.SameAs(soldierSlot));
        Assert.That(soldierSlot.Hitpoints, Is.EqualTo(35));
    }

    [Test]
    public void InspectItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse | LeaderAbility.TalismanUse
            };

        UnitModifierDefinition weaponModifier = WeaponModifier();
        ItemDefinition weapon = Weapon(weaponModifier.Id) with { Value = WorldResourceSet.Empty with { Gold = 150 } };

        UnitAttackDefinition talismanAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("talismanAttack"), initiative: 50, damage: 25, accuracy: 80, UnitAttackReach.All) with
        {
            Source = UnitAttackSource.Fire
        };

        ItemDefinition talisman = new(
            new ItemDefinitionId("talisman1"),
            new GlobalTextId("Talisman of Fire"),
            new GlobalTextId("desc"),
            ItemCategory.Talisman,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new AttackItemEffect(talismanAttack.Id),
            AnimationUnitId: null);

        WorldItem weaponItem = new(new WorldItemId("Weapon"), weapon.Id, Charges: null);
        WorldItem talismanItem = new(new WorldItemId("Talisman"), talisman.Id, Charges: 2);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([weaponItem]),
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, talismanItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(weaponModifier)
            .WithDefinition(weapon)
            .WithDefinition(talismanAttack)
            .WithDefinition(talisman)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        ItemDetailsViewModel weaponDetails = screen.InventoryTransfer.Inventory.Items[0].Details;
        ItemDetailsViewModel talismanDetails = Assert.NotNull(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle1).Details);

        gameViewModel.ShowDetails(weaponDetails);
        DetailsViewModel details = Assert.IsOfType<DetailsViewModel>(gameViewModel.TopScreen);

        gameViewModel.HideDetails();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle2).Details, Is.Null);
            Assert.That(weaponDetails, Is.EqualTo(new ItemDetailsViewModel(
                new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(weapon.Id)) { ModId = null },
                TextSpans.FromText("name"),
                "Weapon",
                TextSpans.FromText("desc"),
                Effects: [],
                Attack: null,
                Summons: [],
                [new StatRowViewModel(IconMoniker.Damage, null, "Damage", new StatValueViewModel(TextSpans.FromText("+20"), 0), null, null, null)],
                SpellEffect: null,
                CastingCost: null,
                new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 150 }, ResourceSetProjection.All))));
            Assert.That(talismanDetails, Is.EqualTo(new ItemDetailsViewModel(
                new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(talisman.Id)) { ModId = null },
                new TextSpans([new TextSpan("Talisman of Fire", TextStyle.None), new TextSpan(" (2)", TextStyle.None)]),
                "Talisman",
                TextSpans.FromText("desc"),
                Effects: [],
                new ItemAttackViewModel("25", new UnitAttackViewModel("Damage", new UnitAttackSourceViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor), false, null, null)),
                Summons: [],
                [
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("6", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(All)", TextStyle.Italic)]), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("80%"), 0), null, null, null)
                ],
                SpellEffect: null,
                CastingCost: null,
                Value: null)));
            Assert.That(details.Content, Is.EqualTo(weaponDetails));
            Assert.That(gameViewModel.TopScreen, Is.Null);
        }
    }

    [Test]
    public void InspectStaffTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = WorldResourceSet.Empty with { LifeMana = 150, RuneMana = 20 }
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.WandScrollUse
            };

        WorldSpellDefinition spell = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("Lightning"), new WorldRestoreMovementSpellEffect(50));

        ItemDefinition staff = new(
            new ItemDefinitionId("staff1"),
            new GlobalTextId("Staff of Thunder"),
            new GlobalTextId("desc"),
            ItemCategory.Wand,
            WorldResourceSet.Empty with { Gold = 600 },
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new SpellItemEffect(spell.Id, WorldResourceSet.Empty with { LifeMana = 100, RuneMana = 50 }),
            AnimationUnitId: null);

        WorldItem staffItem = new(new WorldItemId("Staff"), staff.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, staffItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(spell)
            .WithDefinition(staff)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        ItemDetailsViewModel details = Assert.NotNull(FindEquipmentSlot(screen, LeaderEquipmentSlot.Battle1).Details);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(details, Is.EqualTo(new ItemDetailsViewModel(
                new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(staff.Id)) { ModId = null },
                TextSpans.FromText("Staff of Thunder"),
                "Staff",
                TextSpans.FromText("desc"),
                Effects: [],
                Attack: null,
                Summons: [],
                [],
                "effect",
                new OfferPriceViewModel(WorldResourceSet.Empty with { LifeMana = 100, RuneMana = 50 }, WorldResourceSet.Empty with { LifeMana = 150, RuneMana = 20 }),
                new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 600 }, ResourceSetProjection.All))));
            Assert.That(FormatPrice(Assert.NotNull(details.CastingCost)), Is.EqualTo("100 life mana, 50 rune mana (unaffordable)"));
        }
    }

    [Test]
    public void InspectOrbSummonTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.OrbUse
            };

        UnitDefinition squireDefinition = TestHelpers.SimpleUnitDefinition("squire", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            NameTextId = new GlobalTextId("Squire")
        };

        UnitAttackDefinition orbAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("orbAttack"), initiative: 50, damage: 0, accuracy: 100, UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Summon,
            Source = UnitAttackSource.Life,
            SummonUnitIds = [squireDefinition.Id]
        };

        ItemDefinition orb = new(
            new ItemDefinitionId("orb1"),
            new GlobalTextId("Squire Orb"),
            new GlobalTextId("desc"),
            ItemCategory.Orb,
            WorldResourceSet.Empty with { Gold = 200 },
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new AttackItemEffect(orbAttack.Id),
            AnimationUnitId: null);

        WorldItem orbItem = new(new WorldItemId("Orb"), orb.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([orbItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(squireDefinition)
            .WithDefinition(orbAttack)
            .WithDefinition(orb)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        ItemDetailsViewModel details = screen.InventoryTransfer.Inventory.Items[0].Details;

        Assert.That(details, Is.EqualTo(new ItemDetailsViewModel(
            new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(orb.Id)) { ModId = null },
            TextSpans.FromText("Squire Orb"),
            "Orb",
            TextSpans.FromText("desc"),
            Effects: [],
            Attack: null,
            [
                new SummonViewModel(
                    new AssetSpriteKey.UnitPortrait(squireDefinition.Id) { ModId = null },
                    "Squire",
                    1,
                    new ItemAttackViewModel("25", new UnitAttackViewModel("Damage", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null)),
                    [
                        new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100"), 0), null, null, null),
                        new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                        new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                        new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                        new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                    ])
            ],
            [],
            SpellEffect: null,
            CastingCost: null,
            new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 200 }, ResourceSetProjection.All))));
    }

    [Test]
    public void InspectScrollSummonTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.WandScrollUse
            };

        UnitDefinition houndDefinition = TestHelpers.SimpleUnitDefinition("hound", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            NameTextId = new GlobalTextId("Hound")
        };

        WorldSpellDefinition spell = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("SummonHound"), new WorldSummonStackSpellEffect(houndDefinition.Id));

        ItemDefinition scroll = new(
            new ItemDefinitionId("scroll1"),
            new GlobalTextId("Hound Scroll"),
            new GlobalTextId("desc"),
            ItemCategory.Scroll,
            WorldResourceSet.Empty with { Gold = 200 },
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new SpellItemEffect(spell.Id, WorldResourceSet.Empty),
            AnimationUnitId: null);

        WorldItem scrollItem = new(new WorldItemId("Scroll"), scroll.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([scrollItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(houndDefinition)
            .WithDefinition(spell)
            .WithDefinition(scroll)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        ItemDetailsViewModel details = screen.InventoryTransfer.Inventory.Items[0].Details;

        Assert.That(details, Is.EqualTo(new ItemDetailsViewModel(
            new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Scroll(WorldRace.Human)) { ModId = null },
            TextSpans.FromText("Hound Scroll"),
            "Scroll",
            TextSpans.FromText("desc"),
            Effects: [],
            Attack: null,
            [
                new SummonViewModel(
                    new AssetSpriteKey.UnitPortrait(houndDefinition.Id) { ModId = null },
                    "Hound",
                    1,
                    new ItemAttackViewModel("25", new UnitAttackViewModel("Damage", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null)),
                    [
                        new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100"), 0), null, null, null),
                        new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                        new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                        new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                        new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                    ])
            ],
            [],
            "effect",
            CastingCost: null,
            new ResourceSetViewModel(WorldResourceSet.Empty with { Gold = 200 }, ResourceSetProjection.All))));
    }

    [Test]
    public void InspectScenarioModifiedUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(20, 0, 0),
                Armor = new UnitStatModifier(15, 0, 0),
                Initiative = new UnitStatModifier(0, 10, 0),
                Damage = new UnitStatModifier(0, 50, 0),
                Accuracy = new UnitStatModifier(-10, 0, 0)
            }
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 120, 0, leaderDefinition.Level, [UnitModifier.FromScenario(modifier.Id)], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(modifier)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(modifier)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            120,
            120,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("15"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("15"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("90%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("55"), 0), null, null, null)
            ],
            null,
            null,
            new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectSummonerTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition houndDefinition = TestHelpers.SimpleUnitDefinition("hound", maxHitpoints: 100, initiative: 50, damage: 25) with
        {
            NameTextId = new GlobalTextId("Hound")
        };
        UnitDefinition summonerTemplate = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 35, initiative: 50, damage: 0);
        UnitDefinition summonerDefinition = summonerTemplate with
        {
            Attack = summonerTemplate.Attack with
            {
                Type = UnitAttackType.Summon,
                Source = UnitAttackSource.Death,
                SummonUnitIds = [houndDefinition.Id]
            }
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit summoner = new(new WorldUnitId("summoner"), summonerDefinition.Id, 35, 0, summonerDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(summonerDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (summoner, GridPosition.BackCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(summonerDefinition)
            .WithDefinition(houndDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel summonerDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.BackCenter).Details);

        Assert.That(summonerDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(summonerDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            35,
            35,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceDeath, new AssetIconKey.AttackSource(UnitAttackSource.Death) { ModId = null }, "Death", Theme.AttackSource.DeathColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("—"), 0),
            false,
            null,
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
            null,
            [],
            new UnitPermanentModifierListViewModel([]),
            new UnitSummonsViewModel(
                "Summons",
                [
                    new SummonViewModel(
                        new AssetSpriteKey.UnitPortrait(houndDefinition.Id) { ModId = null },
                        "Hound",
                        1,
                        new ItemAttackViewModel("25", new UnitAttackViewModel("Damage", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null)),
                        [
                            new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                        ])
                ]),
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectTransformerTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition beastDefinition = TestHelpers.SimpleUnitDefinition("beast", maxHitpoints: 150, initiative: 60, damage: 40) with
        {
            NameTextId = new GlobalTextId("Beast")
        };
        UnitDefinition transformerTemplate = TestHelpers.SimpleUnitDefinition("transformer", maxHitpoints: 80, initiative: 40, damage: 0);
        UnitDefinition transformerDefinition = transformerTemplate with
        {
            Attack = transformerTemplate.Attack with
            {
                Type = UnitAttackType.TransformSelf,
                Source = UnitAttackSource.Water,
                TransformUnitIds = [beastDefinition.Id]
            }
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit transformer = new(new WorldUnitId("transformer"), transformerDefinition.Id, 80, 0, transformerDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(transformerDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (transformer, GridPosition.BackCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(transformerDefinition)
            .WithDefinition(beastDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel transformerDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.BackCenter).Details);

        Assert.That(transformerDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(transformerDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            80,
            80,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("—"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("40"), 0), null, null, null)
            ],
            null,
            null,
            null,
            [],
            new UnitPermanentModifierListViewModel([]),
            new UnitSummonsViewModel(
                "Transforms into",
                [
                    new SummonViewModel(
                        new AssetSpriteKey.UnitPortrait(beastDefinition.Id) { ModId = null },
                        "Beast",
                        1,
                        new ItemAttackViewModel("40", new UnitAttackViewModel("Damage", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null)),
                        [
                            new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("150"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("60"), 0), null, null, null)
                        ])
                ]),
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectEnemyTransformerTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition frogDefinition = TestHelpers.SimpleUnitDefinition("frog", maxHitpoints: 20, initiative: 30, damage: 5) with
        {
            NameTextId = new GlobalTextId("Frog")
        };
        UnitDefinition toadDefinition = TestHelpers.SimpleUnitDefinition("toad", maxHitpoints: 60, initiative: 20, damage: 15) with
        {
            NameTextId = new GlobalTextId("Toad")
        };
        UnitDefinition transformerTemplate = TestHelpers.SimpleUnitDefinition("transformer", maxHitpoints: 80, initiative: 40, damage: 0);
        UnitDefinition transformerDefinition = transformerTemplate with
        {
            Attack = transformerTemplate.Attack with
            {
                Type = UnitAttackType.TransformEnemy,
                Source = UnitAttackSource.Water,
                TransformUnitIds = [frogDefinition.Id, toadDefinition.Id]
            }
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit transformer = new(new WorldUnitId("transformer"), transformerDefinition.Id, 80, 0, transformerDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(transformerDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (transformer, GridPosition.BackCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(transformerDefinition)
            .WithDefinition(frogDefinition)
            .WithDefinition(toadDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel transformerDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.BackCenter).Details);

        Assert.That(transformerDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(transformerDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            80,
            80,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("—"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("40"), 0), null, null, null)
            ],
            null,
            null,
            null,
            [],
            new UnitPermanentModifierListViewModel([]),
            new UnitSummonsViewModel(
                "Transforms enemies into",
                [
                    new SummonViewModel(
                        new AssetSpriteKey.UnitPortrait(frogDefinition.Id) { ModId = null },
                        "Frog",
                        1,
                        new ItemAttackViewModel("5", new UnitAttackViewModel("Damage", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null)),
                        [
                            new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("20"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("30"), 0), null, null, null)
                        ]),
                    new SummonViewModel(
                        new AssetSpriteKey.UnitPortrait(toadDefinition.Id) { ModId = null },
                        "Toad",
                        1,
                        new ItemAttackViewModel("15", new UnitAttackViewModel("Damage", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null)),
                        [
                            new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("60"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                            new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("20"), 0), null, null, null)
                        ])
                ]),
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectBlockedUpgradeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition squireDefinition = TestHelpers.SimpleUnitDefinition("squire", maxHitpoints: 35, initiative: 50, damage: 10);
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 50, initiative: 50, damage: 15);
        UnitDefinition paladinDefinition = TestHelpers.SimpleUnitDefinition("paladin", maxHitpoints: 60, initiative: 50, damage: 12);
        WorldPlayerBuildingDefinition barracks = TestHelpers.SimpleBuildingDefinition(new WorldPlayerBuildingDefinitionId("barracks"), WorldPlayerBuildingCategory.Unit) with
        {
            NameTextId = new GlobalTextId("Barracks")
        };
        WorldPlayerBuildingDefinition temple = TestHelpers.SimpleBuildingDefinition(new WorldPlayerBuildingDefinitionId("temple"), WorldPlayerBuildingCategory.Unit) with
        {
            NameTextId = new GlobalTextId("Temple")
        };
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Buildings = new WorldPlayerBuildings([barracks.Id, temple.Id], [])
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit squire = new(new WorldUnitId("squire"), squireDefinition.Id, 35, 999, squireDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(squireDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (squire, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(squireDefinition)
            .WithDefinition(knightDefinition)
            .WithDefinition(paladinDefinition)
            .WithDefinition(barracks)
            .WithDefinition(temple)
            .WithUnitUpgrade(new UnitUpgradeDefinition(squireDefinition.Id, knightDefinition.Id, barracks.Id))
            .WithUnitUpgrade(new UnitUpgradeDefinition(squireDefinition.Id, paladinDefinition.Id, temple.Id))
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitGridSlotViewModel squireSlot = FindSlot(screen.UnitGrid, GridPosition.FrontCenter);
        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);
        UnitDetailsViewModel squireDetails = Assert.NotNull(squireSlot.Details);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(leaderDetails.IsUpgradeBlocked, Is.False);
            Assert.That(squireDetails, Is.EqualTo(new UnitDetailsViewModel(
                new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(squireDefinition.Id)) { ModId = null },
                "name",
                TextSpans.FromText("description"),
                1,
                35,
                35,
                999,
                1000,
                false,
                false,
                true,
                false,
                new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
                new StatValueViewModel(TextSpans.FromText("10"), 0),
                false,
                null,
                null,
                null,
                [
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                    new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                ],
                null,
                null,
                null,
                [],
                new UnitPermanentModifierListViewModel([]),
                Summons: null,
                GrantedWards: null,
                BattleItems: [])));
            Assert.That(squireSlot.IsPendingUpgrade, Is.True);
        }
    }

    [Test]
    public async Task SwapWoundedUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit woundedSoldier = new(new WorldUnitId("woundedSoldier"), soldierDefinition.Id, 10, 0, soldierDefinition.Level, [], null, false);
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
                    (woundedSoldier, GridPosition.FrontCenter),
                    (soldier, GridPosition.FrontTop)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitGridSlotViewModel source = FindSlot(screen.UnitGrid, GridPosition.FrontCenter);
        UnitGridSlotViewModel target = FindSlot(screen.UnitGrid, GridPosition.FrontTop);

        screen.DragDrop.BeginDrag(source.Reference);
        await screen.DragDrop.DropAsync(target.Reference);

        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontCenter), Is.Not.SameAs(source));
        Assert.That(FindSlot(screen.UnitGrid, GridPosition.FrontTop), Is.Not.SameAs(target));
        Assert.That(screen.UnitGrid.Slots.Select(slot => (slot.Position, slot.Hitpoints)), Is.EqualTo([
            (GridPosition.FrontBottom, 100),
            (GridPosition.FrontCenter, 35),
            (GridPosition.FrontTop, 17),
            (GridPosition.BackBottom, 0),
            (GridPosition.BackCenter, 0),
            (GridPosition.BackTop, 0)
        ]));
    }

    [Test]
    public void InspectWardedUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition baseDefinition = TestHelpers.SimpleUnitDefinition("warded", maxHitpoints: 35, initiative: 50, damage: 10);
        UnitDefinition wardedDefinition = baseDefinition with
        {
            Category = UnitCategory.Summon,
            Attack = baseDefinition.Attack with { Source = UnitAttackSource.Fire, Reach = UnitAttackReach.Adjacent },
            Wards =
            [
                new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Always),
                new UnitAttackClassWard(UnitAttackType.Poison, UnitWardCategory.Always),
                new UnitAttackSourceWard(UnitAttackSource.Mind, UnitWardCategory.Once)
            ]
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit warded = new(new WorldUnitId("warded"), wardedDefinition.Id, 35, 0, wardedDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(wardedDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (warded, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(wardedDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel wardedDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Details);

        Assert.That(wardedDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(wardedDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            35,
            35,
            1000,
            1000,
            true,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("10"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Melee)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.FrontBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Muted)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            new UnitWardGridViewModel(
            [
                new UnitWardItemViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceDeath, new AssetIconKey.AttackSource(UnitAttackSource.Death) { ModId = null }, "Death", Theme.AttackSource.DeathColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor, true),
                new UnitWardItemViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceEarth, new AssetIconKey.AttackSource(UnitAttackSource.Earth) { ModId = null }, "Earth", Theme.AttackSource.EarthColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceAir, new AssetIconKey.AttackSource(UnitAttackSource.Air) { ModId = null }, "Air", Theme.AttackSource.AirColor, false),
                new UnitWardItemViewModel(IconMoniker.Poison, null, "Poison", Theme.Battle.StatusEffect.PoisonColor, true),
                new UnitWardItemViewModel(IconMoniker.ShatterArmor, null, "Shatter", Theme.Battle.StatusEffect.ShatterArmorColor, false)
            ], []),
            new UnitWardGridViewModel(
            [
                new UnitWardItemViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor, true),
                new UnitWardItemViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceDeath, new AssetIconKey.AttackSource(UnitAttackSource.Death) { ModId = null }, "Death", Theme.AttackSource.DeathColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceEarth, new AssetIconKey.AttackSource(UnitAttackSource.Earth) { ModId = null }, "Earth", Theme.AttackSource.EarthColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceAir, new AssetIconKey.AttackSource(UnitAttackSource.Air) { ModId = null }, "Air", Theme.AttackSource.AirColor, false),
                new UnitWardItemViewModel(IconMoniker.Poison, null, "Poison", Theme.Battle.StatusEffect.PoisonColor, false),
                new UnitWardItemViewModel(IconMoniker.ShatterArmor, null, "Shatter", Theme.Battle.StatusEffect.ShatterArmorColor, false)
            ], []),
            null,
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public async Task GroupsIdenticalItemsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.WeaponArmorUse
            };

        UnitModifierDefinition weaponModifier = WeaponModifier();
        ItemDefinition weapon = Weapon(weaponModifier.Id);
        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion"), 50);
        WorldItem firstWeaponItem = new(new WorldItemId("Weapon1"), weapon.Id, Charges: null);
        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);
        WorldItem secondWeaponItem = new(new WorldItemId("Weapon2"), weapon.Id, Charges: null);
        WorldItem chargedWeaponItem = new(new WorldItemId("Weapon3"), weapon.Id, Charges: 2);
        WorldItem thirdWeaponItem = new(new WorldItemId("Weapon4"), weapon.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([firstWeaponItem, potionItem, secondWeaponItem, chargedWeaponItem, thirdWeaponItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(weaponModifier)
            .WithDefinition(weapon)
            .WithDefinition(potion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => (item.Index, item.ItemId, item.Count)), Is.EqualTo([
            (Index: 0, new WorldItemId("Weapon4"), Count: 3),
            (Index: 1, new WorldItemId("Potion"), Count: 1),
            (Index: 2, new WorldItemId("Weapon3"), Count: 1)
        ]));

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(FindEquipmentSlot(screen, LeaderEquipmentSlot.Artifact1).Reference);

        Assert.That(session.World.State.Stacks[stack.Id].Equipment, Is.EqualTo(LeaderEquipment.Empty.With(LeaderEquipmentSlot.Artifact1, thirdWeaponItem)));
        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => (item.Index, item.ItemId, item.Count)), Is.EqualTo([
            (Index: 0, new WorldItemId("Weapon2"), Count: 2),
            (Index: 1, new WorldItemId("Potion"), Count: 1),
            (Index: 2, new WorldItemId("Weapon3"), Count: 1)
        ]));
    }

    [Test]
    public void FlyingLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                MoveAbility = UnitMoveAbility.Flying
            };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.Leader, Is.EqualTo(new StackLeaderViewModel(
            management,
            stack.Id,
            new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("leader")) { ModId = null },
            "name",
            [
                new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100 / 100"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Movement, null, "Movement", new StatValueViewModel(TextSpans.FromText("20 / 20"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Stack, null, "Units", new StatValueViewModel(TextSpans.FromText("1 / 3"), 0), null, null, null)
            ],
            new UnitDetailsViewModel(
                new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("leader")) { ModId = null },
                "name",
                TextSpans.FromText("description"),
                1,
                100,
                100,
                0,
                1000,
                false,
                false,
                false,
                false,
                new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
                new StatValueViewModel(TextSpans.FromText("10"), 0),
                false,
                null,
                null,
                null,
                [
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                    new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
                ],
                null,
                null,
                new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
                [],
                new UnitPermanentModifierListViewModel([new UnitPermanentModifierViewModel(IconMoniker.ModifierMoveAbilityFlying, null, "Flight", "The leader will suffer no move penalty in forests or on water, but moves no faster on roads", "Innate", null, 1)]),
                Summons: null,
                GrantedWards: null,
                BattleItems: []))));
    }

    [Test]
    public void InventoryItemTypeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition shield = Item("Shield", ItemCategory.Armor);
        ItemDefinition tome = Item("Tome", ItemCategory.Jewel);
        ItemDefinition sword = Item("Sword", ItemCategory.Weapon);
        ItemDefinition banner = Item("Banner", ItemCategory.Banner);
        ItemDefinition strengthPotion = Item("Strength potion", ItemCategory.PotionTemporaryBoost);
        ItemDefinition healingPotion = Item("Healing potion", ItemCategory.PotionHeal);
        ItemDefinition revivalPotion = Item("Revival potion", ItemCategory.PotionRevive);
        ItemDefinition elixir = Item("Elixir", ItemCategory.PotionPermanentBoost);
        ItemDefinition scroll = Item("Scroll", ItemCategory.Scroll);
        ItemDefinition staff = Item("Staff", ItemCategory.Wand);
        ItemDefinition ruby = Item("Ruby", ItemCategory.Valuable);
        ItemDefinition orb = Item("Orb", ItemCategory.Orb);
        ItemDefinition talisman = Item("Talisman", ItemCategory.Talisman);
        ItemDefinition boots = Item("Boots", ItemCategory.TravelItem);
        ItemDefinition key = Item("Key", ItemCategory.Special);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([
                    new WorldItem(new WorldItemId("Shield"), shield.Id, Charges: null),
                    new WorldItem(new WorldItemId("Tome"), tome.Id, Charges: null),
                    new WorldItem(new WorldItemId("Sword"), sword.Id, Charges: null),
                    new WorldItem(new WorldItemId("Banner"), banner.Id, Charges: null),
                    new WorldItem(new WorldItemId("StrengthPotion"), strengthPotion.Id, Charges: null),
                    new WorldItem(new WorldItemId("HealingPotion"), healingPotion.Id, Charges: null),
                    new WorldItem(new WorldItemId("RevivalPotion"), revivalPotion.Id, Charges: null),
                    new WorldItem(new WorldItemId("Elixir"), elixir.Id, Charges: null),
                    new WorldItem(new WorldItemId("Scroll"), scroll.Id, Charges: null),
                    new WorldItem(new WorldItemId("Staff"), staff.Id, Charges: null),
                    new WorldItem(new WorldItemId("Ruby"), ruby.Id, Charges: null),
                    new WorldItem(new WorldItemId("Orb"), orb.Id, Charges: null),
                    new WorldItem(new WorldItemId("Talisman"), talisman.Id, Charges: 5),
                    new WorldItem(new WorldItemId("Boots"), boots.Id, Charges: null),
                    new WorldItem(new WorldItemId("Key"), key.Id, Charges: null)
                ])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(shield)
            .WithDefinition(tome)
            .WithDefinition(sword)
            .WithDefinition(banner)
            .WithDefinition(strengthPotion)
            .WithDefinition(healingPotion)
            .WithDefinition(revivalPotion)
            .WithDefinition(elixir)
            .WithDefinition(scroll)
            .WithDefinition(staff)
            .WithDefinition(ruby)
            .WithDefinition(orb)
            .WithDefinition(talisman)
            .WithDefinition(boots)
            .WithDefinition(key)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => (item.Index, item.Name, item.Type, item.Count)), Is.EqualTo([
            (Index: 0, Name: "Shield", Type: InventoryItemType.Equipment, Count: 1),
            (Index: 1, Name: "Tome", Type: InventoryItemType.Equipment, Count: 1),
            (Index: 2, Name: "Sword", Type: InventoryItemType.Equipment, Count: 1),
            (Index: 3, Name: "Banner", Type: InventoryItemType.Equipment, Count: 1),
            (Index: 4, Name: "Strength potion", Type: InventoryItemType.Consumable, Count: 1),
            (Index: 5, Name: "Healing potion", Type: InventoryItemType.Consumable, Count: 1),
            (Index: 6, Name: "Revival potion", Type: InventoryItemType.Consumable, Count: 1),
            (Index: 7, Name: "Elixir", Type: InventoryItemType.Consumable, Count: 1),
            (Index: 8, Name: "Scroll", Type: InventoryItemType.Consumable, Count: 1),
            (Index: 9, Name: "Staff", Type: InventoryItemType.Equipment, Count: 1),
            (Index: 10, Name: "Ruby", Type: InventoryItemType.Valuable, Count: 1),
            (Index: 11, Name: "Orb", Type: InventoryItemType.Consumable, Count: 1),
            (Index: 12, Name: "Talisman (5)", Type: InventoryItemType.Equipment, Count: 1),
            (Index: 13, Name: "Boots", Type: InventoryItemType.Equipment, Count: 1),
            (Index: 14, Name: "Key", Type: InventoryItemType.Special, Count: 1)
        ]));
    }

    [Test]
    public async Task DoubleClickSpellItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.WandScrollUse
            };

        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldSpellDefinition spell = new(
            new WorldSpellDefinitionId("heal"),
            new GlobalTextId("name"),
            new GlobalTextId("description"),
            new GlobalTextId("effect"),
            WorldRace.Elf,
            Level: 1,
            CastingCost: WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: null,
            new WorldHealSpellEffect(5),
            AiType: WorldAiSpellType.All);

        ItemDefinition scroll = new(
            new ItemDefinitionId("scroll1"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Scroll,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new SpellItemEffect(spell.Id, WorldResourceSet.Empty),
            AnimationUnitId: null);

        ItemDefinition valuable = new(
            new ItemDefinitionId("valuable1"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Valuable,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: null,
            AnimationUnitId: null);

        WorldItem valuableItem = new(new WorldItemId("Valuable"), valuable.Id, Charges: null);
        WorldItem scrollItem = new(new WorldItemId("Scroll"), scroll.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 30, 0, soldierDefinition.Level, [], null, false);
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
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([valuableItem, scrollItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Mage))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(spell)
            .WithDefinition(scroll)
            .WithDefinition(valuable)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        await screen.InventoryTransfer.Inventory.Items[0].InvokeAsync();

        WorldStack unchangedStack = session.World.State.Stacks[stack.Id];

        Assert.That(unchangedStack.Inventory.Items, Is.EqualTo([valuableItem, scrollItem]));
        Assert.That(unchangedStack.Units, Is.EqualTo(TestHelpers.StackUnitGrid(
            stackDefinitions,
            [
                (leader, GridPosition.FrontBottom),
                (soldier with { Hitpoints = 31 }, GridPosition.FrontCenter)
            ])));

        await screen.InventoryTransfer.Inventory.Items[1].InvokeAsync();

        WorldStack updatedStack = session.World.State.Stacks[stack.Id];

        Assert.That(updatedStack.Inventory.Items, Is.EqualTo([valuableItem]));
        Assert.That(updatedStack.Units, Is.EqualTo(TestHelpers.StackUnitGrid(
            stackDefinitions,
            [
                (leader, GridPosition.FrontBottom),
                (soldier with { Hitpoints = 35 }, GridPosition.FrontCenter)
            ])));
    }

    [Test]
    public async Task RenameLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        management.RenameLeaderCommand.Execute(screen.Leader);

        TextPromptViewModel prompt = Assert.IsOfType<TextPromptViewModel>(gameViewModel.TopScreen);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(prompt.Title, Is.EqualTo(new TextSpans([new TextSpan("Hero name", TextStyle.None)])));
            Assert.That(prompt.Message, Is.EqualTo("Enter a new name for your hero."));
            Assert.That(prompt.Text, Is.EqualTo("name"));
            Assert.That(prompt.MaxLength, Is.EqualTo(20));
        }

        prompt.Text = " Ardobert ";

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader with { Name = new LiteralUnitName("Ardobert") }, GridPosition.FrontBottom),
                    (soldier, GridPosition.FrontCenter)
                ])
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.TopScreen, Is.Null);
            Assert.That(screen.Game.Alert.Current, Is.Null);
            Assert.That(screen.StackGridTitle, Is.EqualTo("Ardobert's party"));
        }

        management.RenameLeaderCommand.Execute(screen.Leader);

        TextPromptViewModel emptyPrompt = Assert.IsOfType<TextPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(emptyPrompt.Text, Is.EqualTo("Ardobert"));

        emptyPrompt.Text = "  ";

        await emptyPrompt.ConfirmCommand.ExecuteAsync(null);

        Alert alert = Assert.NotNull(screen.Game.Alert.Current);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(alert, Is.EqualTo(new Alert(AlertType.Error, IconMoniker.Warning, "The hero name cannot be empty", null)));
            Assert.That(screen.StackGridTitle, Is.EqualTo("Ardobert's party"));
        }
    }

    [Test]
    public async Task RenameLongNamedLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], Name: new LiteralUnitName("Guardian of the Lost Knowledge"), IsTypeLocked: false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        management.RenameLeaderCommand.Execute(screen.Leader);

        TextPromptViewModel prompt = Assert.IsOfType<TextPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(prompt.Text, Is.EqualTo("Guardian of the Lost Knowledge"));

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Alert alert = Assert.NotNull(screen.Game.Alert.Current);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(alert, Is.EqualTo(new Alert(AlertType.Error, IconMoniker.Warning, "The hero name is too long", null)));
            Assert.That(screen.StackGridTitle, Is.EqualTo("Guardian of the Lost Knowledge's party"));
        }

        management.RenameLeaderCommand.Execute(screen.Leader);

        TextPromptViewModel shortPrompt = Assert.IsOfType<TextPromptViewModel>(gameViewModel.TopScreen);

        shortPrompt.Text = "Calderic";

        await shortPrompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Units = TestHelpers.StackUnitGrid(stackDefinitions, [(leader with { Name = new LiteralUnitName("Calderic") }, GridPosition.FrontBottom)])
        }));
        Assert.That(screen.StackGridTitle, Is.EqualTo("Calderic's party"));
    }

    [Test]
    public void InspectIncreaseDamageUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition boosterDefinition = TestHelpers.SimpleUnitDefinition("booster", maxHitpoints: 50, initiative: 50, damage: 0) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("booster"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.IncreaseDamage,
                Source = UnitAttackSource.Mind,
                Level = 2
            }
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit booster = new(new WorldUnitId("booster"), boosterDefinition.Id, 50, 0, boosterDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(boosterDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (booster, GridPosition.BackBottom)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(boosterDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel boosterDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.BackBottom).Details);

        Assert.That(boosterDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(boosterDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            50,
            50,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("+50%"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackCenter, BattleSide.Attacker, GridPosition.FrontCenter, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.IncreaseColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            null,
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectProtectorTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitModifierDefinition fireWard = TestHelpers.SimpleModifier("fireward") with { Effects = TestHelpers.SimpleModifierEffects() with { Wards = [new UnitAttackSourceWard(UnitAttackSource.Fire, UnitWardCategory.Once)] } };
        UnitModifierDefinition airWard = TestHelpers.SimpleModifier("airward") with { Effects = TestHelpers.SimpleModifierEffects() with { Wards = [new UnitAttackSourceWard(UnitAttackSource.Air, UnitWardCategory.Once)] } };
        UnitAttackDefinition attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("ward"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Adjacent) with
        {
            Type = UnitAttackType.GiveProtection,
            Source = UnitAttackSource.Life,
            WardModifierIds = [fireWard.Id, airWard.Id]
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 0) with { Attack = attack },
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(fireWard)
            .WithDefinition(airWard)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("—"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Melee)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackCenter, BattleSide.Attacker, GridPosition.FrontCenter, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.IncreaseColor, 0.0, 0, [], null)])),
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
            GrantedWards: new UnitWardGridViewModel(
            [
                new UnitWardItemViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceLife, new AssetIconKey.AttackSource(UnitAttackSource.Life) { ModId = null }, "Life", Theme.AttackSource.LifeColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceDeath, new AssetIconKey.AttackSource(UnitAttackSource.Death) { ModId = null }, "Death", Theme.AttackSource.DeathColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceFire, new AssetIconKey.AttackSource(UnitAttackSource.Fire) { ModId = null }, "Fire", Theme.AttackSource.FireColor, true),
                new UnitWardItemViewModel(IconMoniker.AttackSourceWater, new AssetIconKey.AttackSource(UnitAttackSource.Water) { ModId = null }, "Water", Theme.AttackSource.WaterColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceEarth, new AssetIconKey.AttackSource(UnitAttackSource.Earth) { ModId = null }, "Earth", Theme.AttackSource.EarthColor, false),
                new UnitWardItemViewModel(IconMoniker.AttackSourceAir, new AssetIconKey.AttackSource(UnitAttackSource.Air) { ModId = null }, "Air", Theme.AttackSource.AirColor, true),
                new UnitWardItemViewModel(IconMoniker.Poison, null, "Poison", Theme.Battle.StatusEffect.PoisonColor, false),
                new UnitWardItemViewModel(IconMoniker.ShatterArmor, null, "Shatter", Theme.Battle.StatusEffect.ShatterArmorColor, false)
            ], []),
            BattleItems: [])));
    }

    [Test]
    public void InspectCriticalHitUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition savageDefinition = TestHelpers.SimpleUnitDefinition("savage", maxHitpoints: 210, initiative: 35, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("savage"), initiative: 35, damage: 100, accuracy: 80, reach: UnitAttackReach.Adjacent) with
            {
                HasCriticalHit = true
            }
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit savage = new(new WorldUnitId("savage"), savageDefinition.Id, 210, 0, savageDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(savageDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (savage, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(savageDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);
        UnitDetailsViewModel savageDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Details);

        Assert.That(savageDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(savageDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            210,
            210,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, new StatValueViewModel(TextSpans.FromText("+5 Critical damage"), 0)),
            new StatValueViewModel(TextSpans.FromText("100"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Melee)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.FrontBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Muted)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("80%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("35"), 0), null, null, null)
            ],
            null,
            null,
            null,
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public async Task DismissTargetTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DismissCommand.Execute(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screen.TargetedAction, Is.EqualTo(StackTabViewModel.UnitActionType.Dismiss));
            Assert.That(screen.TargetingPromptText, Is.EqualTo("Select a unit to dismiss it."));
            Assert.That(FormatUnitGrid(screen.UnitGrid), Is.EqualTo([
                "empty | empty",
                "empty | soldier (highlighted)",
                "empty | leader"
            ]));
        }

        await FindSlot(screen.UnitGrid, GridPosition.FrontBottom).SelectCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.TopScreen, Is.Null);
            Assert.That(screen.TargetedAction, Is.EqualTo(StackTabViewModel.UnitActionType.Dismiss));
            Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Error, IconMoniker.Warning, "The party leader cannot be disbanded", Details: null)));
        }

        screen.Game.Alert.Dismiss();

        await FindSlot(screen.UnitGrid, GridPosition.FrontCenter).SelectCommand.ExecuteAsync(null);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(prompt.Title, Is.EqualTo(new TextSpans([new TextSpan("Dismiss unit", TextStyle.None)])));
            Assert.That(prompt.Message, Is.EqualTo(new TextSpans([new TextSpan("Are you sure you want to dismiss ", TextStyle.None), new TextSpan("name", TextStyle.Bold), new TextSpan("?", TextStyle.None)])));
            Assert.That(prompt.ConfirmLabel, Is.EqualTo("Dismiss"));
        }

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Units = TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)])
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.TopScreen, Is.Null);
            Assert.That(screen.TargetedAction, Is.EqualTo(StackTabViewModel.UnitActionType.Dismiss));
            Assert.That(FormatUnitGrid(screen.UnitGrid), Is.EqualTo([
                "empty | empty",
                "empty | empty",
                "empty | leader"
            ]));
        }

        screen.CancelTargetingCommand.Execute(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screen.TargetedAction, Is.Null);
            Assert.That(screen.TargetingPromptText, Is.Null);
            Assert.That(screen.Game.Alert.Current, Is.Null);
        }

        screen.DismissCommand.Execute(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screen.TargetedAction, Is.Null);
            Assert.That(screen.TargetingPromptText, Is.Null);
            Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Info, IconMoniker.Delete, "No units can be dismissed", Details: null)));
        }
    }

    [Test]
    public void DismissDeadLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 0, 0, leaderDefinition.Level, [], null, false);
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

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.DismissCommand.Execute(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screen.TargetedAction, Is.Null);
            Assert.That(screen.TargetingPromptText, Is.Null);
            Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Info, IconMoniker.Delete, "No units can be dismissed", Details: "The party leader is dead")));
        }
    }

    [Test]
    public async Task LockTypeTargetTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition squireDefinition = TestHelpers.SimpleUnitDefinition("squire", maxHitpoints: 100, initiative: 40, damage: 10);
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 200, initiative: 50, damage: 20);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit squire = new(new WorldUnitId("squire"), squireDefinition.Id, 100, 0, squireDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(squireDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (squire, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(squireDefinition)
            .WithDefinition(knightDefinition)
            .WithUnitUpgrade(new UnitUpgradeDefinition(squireDefinition.Id, knightDefinition.Id, RequiredBuildingId: null))
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        screen.LockTypeCommand.Execute(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screen.TargetedAction, Is.EqualTo(StackTabViewModel.UnitActionType.LockType));
            Assert.That(screen.TargetingPromptText, Is.EqualTo("Select a unit to lock its type."));
            Assert.That(FormatUnitGrid(screen.UnitGrid), Is.EqualTo([
                "empty | empty",
                "empty | squire (highlighted)",
                "empty | leader"
            ]));
        }

        await FindSlot(screen.UnitGrid, GridPosition.FrontBottom).SelectCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.TopScreen, Is.Null);
            Assert.That(screen.TargetedAction, Is.EqualTo(StackTabViewModel.UnitActionType.LockType));
            Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Error, IconMoniker.Warning, "The type of this unit cannot be locked", Details: null)));
        }

        screen.Game.Alert.Dismiss();

        await FindSlot(screen.UnitGrid, GridPosition.FrontCenter).SelectCommand.ExecuteAsync(null);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(prompt.Title, Is.EqualTo(new TextSpans([new TextSpan("Lock unit type", TextStyle.None)])));
            Assert.That(prompt.Message, Is.EqualTo(new TextSpans([
                new TextSpan("Lock the type of ", TextStyle.None),
                new TextSpan("name", TextStyle.Bold),
                new TextSpan("? It will never upgrade to another type and will gain levels instead. This cannot be undone.", TextStyle.None)
            ])));
            Assert.That(prompt.ConfirmLabel, Is.EqualTo("Lock"));
        }

        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Units = TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (squire with { IsTypeLocked = true }, GridPosition.FrontCenter)
                ])
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.TopScreen, Is.Null);
            Assert.That(screen.TargetedAction, Is.EqualTo(StackTabViewModel.UnitActionType.LockType));
            Assert.That(FormatUnitGrid(screen.UnitGrid), Is.EqualTo([
                "empty | empty",
                "empty | squire",
                "empty | leader"
            ]));
        }

        screen.CancelTargetingCommand.Execute(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screen.TargetedAction, Is.Null);
            Assert.That(screen.TargetingPromptText, Is.Null);
            Assert.That(screen.Game.Alert.Current, Is.Null);
        }

        screen.LockTypeCommand.Execute(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(screen.TargetedAction, Is.Null);
            Assert.That(screen.TargetingPromptText, Is.Null);
            Assert.That(screen.Game.Alert.Current, Is.EqualTo(new Alert(AlertType.Info, IconMoniker.Locked, "No units can have their type locked", Details: null)));
        }
    }

    [Test]
    public void InspectMageLeaderTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("leader"), initiative: 50, damage: 10, accuracy: 90, UnitAttackReach.All),
                LeaderCategory = UnitLeaderCategory.Mage
            };
        WorldRaceDefinition race = TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Empire"), WorldMapTerrain.Human) with { Leaders = [leaderDefinition.Id] };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithRace(race)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.Leader, Is.EqualTo(new StackLeaderViewModel(
            management,
            stack.Id,
            new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("leader")) { ModId = null },
            "name",
            [
                new StatRowViewModel(IconMoniker.Hitpoint, null, "Hit points", new StatValueViewModel(TextSpans.FromText("100 / 100"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Movement, null, "Movement", new StatValueViewModel(TextSpans.FromText("20 / 20"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Stack, null, "Units", new StatValueViewModel(TextSpans.FromText("1 / 3"), 0), null, null, null)
            ],
            new UnitDetailsViewModel(
                new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("leader")) { ModId = null },
                "name",
                TextSpans.FromText("description"),
                1,
                100,
                100,
                0,
                1000,
                false,
                false,
                false,
                false,
                new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
                new StatValueViewModel(TextSpans.FromText("10"), 0),
                false,
                null,
                null,
                null,
                [
                    new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("6", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(All)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, null, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.Solid, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                    new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                    new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("90%"), 0), null, "Reduced by 10% with each target", null),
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
    }

    [Test]
    public void InspectArtifactTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitAttackDefinition crystalAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("crystalAttack"), initiative: 30, damage: 0, accuracy: 80, UnitAttackReach.Any) with
        {
            Type = UnitAttackType.Paralyze,
            Source = UnitAttackSource.Mind
        };
        ItemDefinition crystal = new(
            new ItemDefinitionId("crystal"),
            new GlobalTextId("Soul Crystal"),
            new GlobalTextId("desc"),
            ItemCategory.Weapon,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: crystalAttack.Id,
            Effect: null,
            AnimationUnitId: null);

        WorldItem crystalItem = new(new WorldItemId("Crystal"), crystal.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([crystalItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(crystalAttack)
            .WithDefinition(crystal)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.InventoryTransfer.Inventory.Items[0].Details, Is.EqualTo(new ItemDetailsViewModel(
            new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(crystal.Id)) { ModId = null },
            TextSpans.FromText("Soul Crystal"),
            "Weapon",
            TextSpans.FromText("desc"),
            Effects: [],
            new ItemAttackViewModel(null, new UnitAttackViewModel("Paralyze", new UnitAttackSourceViewModel(IconMoniker.AttackSourceMind, new AssetIconKey.AttackSource(UnitAttackSource.Mind) { ModId = null }, "Mind", Theme.AttackSource.MindColor), false, null, null)),
            Summons: [],
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("80%"), 0), null, "Reduced based on the number of targets", null)
            ],
            SpellEffect: null,
            CastingCost: null,
            Value: null)));
    }

    [Test]
    public void HighLevelRankTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 6);
        UnitDefinition squireDefinition = TestHelpers.SimpleUnitDefinition("squire", maxHitpoints: 100, initiative: 50, damage: 10);
        UnitDefinition knightDefinition = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 150, initiative: 50, damage: 20) with
        {
            Level = 3
        };

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, 1, [], null, false);
        WorldUnit veteranSquire = new(new WorldUnitId("veteranSquire"), squireDefinition.Id, 100, 0, 5, [], null, false);
        WorldUnit veteranKnight = new(new WorldUnitId("veteranKnight"), knightDefinition.Id, 150, 0, 12, [], null, false);
        WorldUnit eliteKnight = new(new WorldUnitId("eliteKnight"), knightDefinition.Id, 150, 0, 13, [], null, false);
        WorldUnit championSquire = new(new WorldUnitId("championSquire"), squireDefinition.Id, 100, 0, 15, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(squireDefinition)
            .AddUnit(knightDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (veteranSquire, GridPosition.FrontCenter),
                    (veteranKnight, GridPosition.FrontTop),
                    (eliteKnight, GridPosition.BackBottom),
                    (championSquire, GridPosition.BackCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(squireDefinition)
            .WithDefinition(knightDefinition)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(squireDefinition.Id, UpgradeChangeLevel: 10, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(knightDefinition.Id, UpgradeChangeLevel: 10, UnitDynamicUpgrade.Empty, UnitDynamicUpgrade.Empty))
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.UnitGrid.Slots.Select(slot => (slot.Position, slot.HighLevelRank)), Is.EqualTo([
            (GridPosition.FrontBottom, HighLevelRank: 0),
            (GridPosition.FrontCenter, HighLevelRank: 1),
            (GridPosition.FrontTop, HighLevelRank: 1),
            (GridPosition.BackBottom, HighLevelRank: 2),
            (GridPosition.BackCenter, HighLevelRank: 3),
            (GridPosition.BackTop, HighLevelRank: 0)
        ]));
    }

    [Test]
    public async Task EquipSlotItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition equippedPotion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        ItemDefinition firstCarriedPotion = HealingPotion(new ItemDefinitionId("potion2"), 20);
        ItemDefinition secondCarriedPotion = HealingPotion(new ItemDefinitionId("potion3"), 30);
        WorldItem equippedPotionItem = new(new WorldItemId("EquippedPotion"), equippedPotion.Id, Charges: null);
        WorldItem firstCarriedPotionItem = new(new WorldItemId("FirstCarriedPotion"), firstCarriedPotion.Id, Charges: null);
        WorldItem secondCarriedPotionItem = new(new WorldItemId("SecondCarriedPotion"), secondCarriedPotion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([firstCarriedPotionItem, secondCarriedPotionItem]),
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, equippedPotionItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(equippedPotion)
            .WithDefinition(firstCarriedPotion)
            .WithDefinition(secondCarriedPotion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        await screen.EquipItemAsync(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([secondCarriedPotionItem]),
            Equipment = LeaderEquipment.Empty
                .With(LeaderEquipmentSlot.Battle1, equippedPotionItem)
                .With(LeaderEquipmentSlot.Battle2, firstCarriedPotionItem)
        }));

        await screen.EquipItemAsync(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([equippedPotionItem]),
            Equipment = LeaderEquipment.Empty
                .With(LeaderEquipmentSlot.Battle1, secondCarriedPotionItem)
                .With(LeaderEquipmentSlot.Battle2, firstCarriedPotionItem)
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task UnequipSlotItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition equippedPotion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        ItemDefinition carriedPotion = HealingPotion(new ItemDefinitionId("potion2"), 20);
        WorldItem equippedPotionItem = new(new WorldItemId("EquippedPotion"), equippedPotion.Id, Charges: null);
        WorldItem carriedPotionItem = new(new WorldItemId("CarriedPotion"), carriedPotion.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([carriedPotionItem]),
                Equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, equippedPotionItem)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(equippedPotion)
            .WithDefinition(carriedPotion)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        await screen.UnequipItemAsync(new LeaderEquipmentSlotReference(screen.Equipment, LeaderEquipmentSlot.Battle1));

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([carriedPotionItem, equippedPotionItem]),
            Equipment = LeaderEquipment.Empty
        }));

        await screen.UnequipItemAsync(new LeaderEquipmentSlotReference(screen.Equipment, LeaderEquipmentSlot.Battle2));

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([carriedPotionItem, equippedPotionItem]),
            Equipment = LeaderEquipment.Empty
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public async Task InventoryFilterTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition sword = Item("Sword", ItemCategory.Weapon);
        ItemDefinition healingPotion = Item("Healing potion", ItemCategory.PotionHeal);
        ItemDefinition scroll = Item("Scroll", ItemCategory.Scroll);
        ItemDefinition ruby = Item("Ruby", ItemCategory.Valuable);

        WorldItem swordItem = new(new WorldItemId("Sword"), sword.Id, Charges: null);
        WorldItem firstHealingPotionItem = new(new WorldItemId("FirstHealingPotion"), healingPotion.Id, Charges: null);
        WorldItem secondHealingPotionItem = new(new WorldItemId("SecondHealingPotion"), healingPotion.Id, Charges: null);
        WorldItem scrollItem = new(new WorldItemId("Scroll"), scroll.Id, Charges: null);
        WorldItem rubyItem = new(new WorldItemId("Ruby"), ruby.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([swordItem, firstHealingPotionItem, secondHealingPotionItem, scrollItem, rubyItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(sword)
            .WithDefinition(healingPotion)
            .WithDefinition(scroll)
            .WithDefinition(ruby)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(FormatInventoryFilters(screen.InventoryTransfer.Inventory), Is.EqualTo([
            "[`] All: 5 (selected)",
            "[1] Artifact: 1",
            "[5] Potion: 2",
            "[7] SpellItem: 1",
            "[8] Valuable: 1"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => $"{item.Index}: {item.Name} x{item.Count}"), Is.EqualTo([
            "0: Sword x1",
            "1: Healing potion x2",
            "2: Scroll x1",
            "3: Ruby x1"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => item.Badge), Is.EqualTo([
            IconMoniker.Artifact,
            IconMoniker.Potion,
            IconMoniker.Magic,
            IconMoniker.Coins
        ]));

        screen.InventoryTransfer.Inventory.SelectedFilter = FindInventoryFilter(screen.InventoryTransfer.Inventory, InventoryFilterType.Potion);

        Assert.That(FormatInventoryFilters(screen.InventoryTransfer.Inventory), Is.EqualTo([
            "[`] All: 5",
            "[1] Artifact: 1",
            "[5] Potion: 2 (selected)",
            "[7] SpellItem: 1",
            "[8] Valuable: 1"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => $"{item.Index}: {item.Name} x{item.Count}"), Is.EqualTo([
            "1: Healing potion x2"
        ]));

        await screen.EquipItemAsync(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(FormatInventoryFilters(screen.InventoryTransfer.Inventory), Is.EqualTo([
            "[`] All: 4",
            "[1] Artifact: 1",
            "[5] Potion: 1 (selected)",
            "[7] SpellItem: 1",
            "[8] Valuable: 1"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => $"{item.Index}: {item.Name} x{item.Count}"), Is.EqualTo([
            "1: Healing potion x1"
        ]));

        await screen.EquipItemAsync(screen.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([swordItem, scrollItem, rubyItem]),
            Equipment = LeaderEquipment.Empty
                .With(LeaderEquipmentSlot.Battle1, secondHealingPotionItem)
                .With(LeaderEquipmentSlot.Battle2, firstHealingPotionItem)
        }));
        Assert.That(FormatInventoryFilters(screen.InventoryTransfer.Inventory), Is.EqualTo([
            "[`] All: 3 (selected)",
            "[1] Artifact: 1",
            "[7] SpellItem: 1",
            "[8] Valuable: 1"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => $"{item.Index}: {item.Name} x{item.Count}"), Is.EqualTo([
            "0: Sword x1",
            "1: Scroll x1",
            "2: Ruby x1"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.SelectFilterCommand.CanExecute(InventoryFilterType.Potion), Is.False);

        screen.InventoryTransfer.Inventory.SelectFilterCommand.Execute(InventoryFilterType.Artifact);

        Assert.That(FormatInventoryFilters(screen.InventoryTransfer.Inventory), Is.EqualTo([
            "[`] All: 3",
            "[1] Artifact: 1 (selected)",
            "[7] SpellItem: 1",
            "[8] Valuable: 1"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => $"{item.Index}: {item.Name} x{item.Count}"), Is.EqualTo([
            "0: Sword x1"
        ]));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public void EmptyInventoryFilterTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(leader, GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(FormatInventoryFilters(screen.InventoryTransfer.Inventory), Is.EqualTo([
            "All: 0 (selected)"
        ]));
    }

    [Test]
    public async Task SwapItemsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition sword = Item("Sword", ItemCategory.Weapon);
        ItemDefinition healingPotion = Item("Healing potion", ItemCategory.PotionHeal);
        ItemDefinition scroll = Item("Scroll", ItemCategory.Scroll);
        ItemDefinition ruby = Item("Ruby", ItemCategory.Valuable);

        WorldItem swordItem = new(new WorldItemId("Sword"), sword.Id, Charges: null);
        WorldItem firstHealingPotionItem = new(new WorldItemId("FirstHealingPotion"), healingPotion.Id, Charges: null);
        WorldItem secondHealingPotionItem = new(new WorldItemId("SecondHealingPotion"), healingPotion.Id, Charges: null);
        WorldItem scrollItem = new(new WorldItemId("Scroll"), scroll.Id, Charges: null);
        WorldItem rubyItem = new(new WorldItemId("Ruby"), ruby.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([swordItem, firstHealingPotionItem, scrollItem, secondHealingPotionItem, rubyItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(sword)
            .WithDefinition(healingPotion)
            .WithDefinition(scroll)
            .WithDefinition(ruby)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => $"{item.Index}: {item.Name} x{item.Count}"), Is.EqualTo([
            "0: Sword x1",
            "1: Healing potion x2",
            "2: Scroll x1",
            "3: Ruby x1"
        ]));

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(screen.InventoryTransfer.Inventory.Items[3].Reference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([rubyItem, firstHealingPotionItem, secondHealingPotionItem, scrollItem, swordItem])
        }));
        Assert.That(screen.InventoryTransfer.Inventory.Items.Select(item => $"{item.Index}: {item.Name} x{item.Count}"), Is.EqualTo([
            "0: Ruby x1",
            "1: Healing potion x2",
            "2: Scroll x1",
            "3: Sword x1"
        ]));

        screen.InventoryTransfer.Inventory.SelectedFilter = FindInventoryFilter(screen.InventoryTransfer.Inventory, InventoryFilterType.Potion);
        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(screen.InventoryTransfer.Inventory.Items[0].Reference);

        screen.DragDrop.BeginDrag(screen.InventoryTransfer.Inventory.Items[0].Reference);
        await screen.DragDrop.DropAsync(screen.InventoryTransfer.Inventory.DropReference);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([rubyItem, firstHealingPotionItem, secondHealingPotionItem, scrollItem, swordItem])
        }));
        Assert.That(screen.Game.Alert.Current, Is.Null);
    }

    [Test]
    public void InspectMaxDamageUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 400, initiative: 30, damage: 300);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit giant = new(new WorldUnitId("giant"), giantDefinition.Id, 400, 0, giantDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(giantDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (leader, GridPosition.FrontBottom),
                    (giant, GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(giantDefinition)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);
        UnitDetailsViewModel giantDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontCenter).Details);

        Assert.That(giantDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(giantDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            400,
            400,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("300"), 0),
            true,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Ranged)", TextStyle.Italic)]), 0), null, null, new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.BackBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Solid)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("30"), 0), null, null, null)
            ],
            null,
            null,
            null,
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public void InspectCustomAttackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitAttackSourceDefinition source = new(new UnitAttackSource(8), new GlobalTextId("magic"), null, null);
        UnitAttackReach reach = new(
            true,
            UnitAttackRange.Adjacent,
            new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, -1), new UnitAttackAreaOffset(0, 1)], false),
            3,
            new GlobalTextId("row"),
            new GlobalTextId("three in a row"));
        UnitAttackDefinition attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("leader"), initiative: 50, damage: 10, accuracy: 100, reach: reach) with { Source = source.Source };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with { Attack = attack },
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(source)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.Damage, new AssetIconKey.AttackSource(source.Source) { ModId = null }, "magic", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("10"), 0),
            false,
            null,
            null,
            null,
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("three in a row", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Melee)", TextStyle.Italic)]), 0), null, "row", new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.FrontBottom, BattleSide.Defender, GridPosition.FrontCenter, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.Solid, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Muted)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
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
            BattleItems: [])));
    }

    [Test]
    public void InspectAlternativeCustomReachTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitAttackReach reach = new(
            true,
            UnitAttackRange.Adjacent,
            new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, -1), new UnitAttackAreaOffset(0, 1)], false),
            3,
            new GlobalTextId("row"),
            null);
        UnitAttackDefinition alternativeAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("slash"), initiative: 50, damage: 30, accuracy: 80, reach: UnitAttackReach.Adjacent) with { NameTextId = new GlobalTextId("slash") };
        UnitAttackDefinition attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("leader"), initiative: 50, damage: 10, accuracy: 100, reach: reach) with
        {
            AlternativeAttackId = alternativeAttack.Id
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with { Attack = attack },
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddAttack(alternativeAttack)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(alternativeAttack)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails, Is.EqualTo(new UnitDetailsViewModel(
            new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leaderDefinition.Id)) { ModId = null },
            "name",
            TextSpans.FromText("description"),
            1,
            100,
            100,
            0,
            1000,
            false,
            false,
            false,
            false,
            new UnitAttackViewModel("attack", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            new StatValueViewModel(TextSpans.FromText("10"), 0),
            false,
            null,
            null,
            new UnitAttackViewModel("or slash", new UnitAttackSourceViewModel(IconMoniker.AttackSourceWeapon, new AssetIconKey.AttackSource(UnitAttackSource.Weapon) { ModId = null }, "Weapon", Theme.AttackSource.WeaponColor), false, null, null),
            [
                new StatRowViewModel(IconMoniker.Target, null, "Targets", new StatValueViewModel(new TextSpans([new TextSpan("3", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Melee)", TextStyle.Italic)]), 0), new StatValueViewModel(new TextSpans([new TextSpan("1", TextStyle.Bold), new TextSpan(" ", TextStyle.None), new TextSpan("(Melee)", TextStyle.Italic)]), 0), "row / —", new AttackReachViewModel([new AttackReachDiagram(BattleSide.Attacker, GridPosition.FrontBottom, BattleSide.Defender, GridPosition.FrontCenter, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.Solid, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Muted)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null), new AttackReachDiagram(BattleSide.Attacker, GridPosition.FrontBottom, BattleSide.Defender, GridPosition.FrontBottom, [new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid), new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Muted), new AttackReachTile(GridPosition.BackTop, AttackReachTileFill.None, AttackReachTileOutline.Muted)], Theme.Parchment.BarHitpointsFillColor, 0.0, 0, [], null)])),
                new StatRowViewModel(IconMoniker.Armor, null, "Armor", new StatValueViewModel(TextSpans.FromText("0"), 0), null, null, null),
                new StatRowViewModel(IconMoniker.Accuracy, null, "Accuracy", new StatValueViewModel(TextSpans.FromText("100%"), 0), new StatValueViewModel(TextSpans.FromText("80%"), 0), null, null),
                new StatRowViewModel(IconMoniker.Initiative, null, "Initiative", new StatValueViewModel(TextSpans.FromText("50"), 0), null, null, null)
            ],
            null,
            null,
            new StatRowViewModel(IconMoniker.Leadership, null, "Leadership", new StatValueViewModel(TextSpans.FromText("3"), 0), null, null, null),
            [],
            new UnitPermanentModifierListViewModel([]),
            Summons: null,
            GrantedWards: null,
            BattleItems: [])));
    }

    [Test]
    public async Task BagTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition potion = Item("Potion", ItemCategory.PotionHeal);
        ItemDefinition gem = Item("Gem", ItemCategory.Valuable);
        ItemDefinition ring = Item("Ring", ItemCategory.Jewel);

        WorldItem firstPotionItem = new(new WorldItemId("Potion1"), potion.Id, Charges: null);
        WorldItem gemItem = new(new WorldItemId("Gem"), gem.Id, Charges: null);
        WorldItem secondPotionItem = new(new WorldItemId("Potion2"), potion.Id, Charges: null);
        WorldItem ringItem = new(new WorldItemId("Ring"), ring.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([firstPotionItem, gemItem, secondPotionItem, ringItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potion)
            .WithDefinition(gem)
            .WithDefinition(ring)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        gameViewModel.DevTools.IsFogEnabled = false;

        world.SelectStackItemCommand.Execute(stack.Id);
        world.OpenStackCommand.Execute(null);

        ManagementScreenViewModel management = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(tab.IsBagVisible, Is.False);
        Assert.That(tab.GroundDropZone.IsVisible, Is.False);
        Assert.That(tab.DropBagCommand.CanExecute(null), Is.False);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(tab.GroundDropZone.IsVisible, Is.True);
        Assert.That(tab.GroundDropZone.Content, Is.EqualTo("Drop Potion"));

        await tab.DragDrop.DropAsync(tab.GroundDropZone.DropReference);

        Assert.That(tab.GroundDropZone.IsVisible, Is.False);
        Assert.That(tab.IsBagVisible, Is.True);
        Assert.That(FormatInventory(tab.InventoryTransfer.Inventory), Is.EqualTo(["Potion x1", "Gem x1", "Ring x1"]));
        Assert.That(FormatInventory(tab.InventoryTransfer.OtherInventory), Is.EqualTo(["Potion x1"]));
        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
        Assert.That(tab.DropBagCommand.CanExecute(null), Is.True);

        tab.DropBagCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.ActionPromptText, Is.EqualTo("Select a tile to drop the item on."));

        await world.HandleMapClickAsync(new WorldPosition(5, 4), null, 1);

        Assert.That(world.ActionPromptText, Is.Null);
        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([firstPotionItem, gemItem, ringItem])
        }));
        Assert.That(session.World.State.Bags.Values, Is.EqualTo([
            new WorldBag(
                new WorldBagId("Bag0001"),
                new WorldPosition(5, 4),
                new WorldObjectVariant(0),
                new WorldInventory([secondPotionItem]),
                AiPriority: 3)
        ]));
    }

    [Test]
    public async Task BagPileTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition potion = Item("Potion", ItemCategory.PotionHeal);
        ItemDefinition gem = Item("Gem", ItemCategory.Valuable);
        ItemDefinition ring = Item("Ring", ItemCategory.Jewel);

        WorldItem firstPotionItem = new(new WorldItemId("Potion1"), potion.Id, Charges: null);
        WorldItem gemItem = new(new WorldItemId("Gem"), gem.Id, Charges: null);
        WorldItem secondPotionItem = new(new WorldItemId("Potion2"), potion.Id, Charges: null);
        WorldItem ringItem = new(new WorldItemId("Ring"), ring.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([firstPotionItem, gemItem, secondPotionItem, ringItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potion)
            .WithDefinition(gem)
            .WithDefinition(ring)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        gameViewModel.DevTools.IsFogEnabled = false;

        world.SelectStackItemCommand.Execute(stack.Id);
        world.OpenStackCommand.Execute(null);

        ManagementScreenViewModel management = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].GroupReference);

        Assert.That(tab.GroundDropZone.Content, Is.EqualTo("Drop Potion (2)"));

        await tab.DragDrop.DropAsync(tab.GroundDropZone.DropReference);

        Assert.That(FormatInventory(tab.InventoryTransfer.Inventory), Is.EqualTo(["Gem x1", "Ring x1"]));
        Assert.That(FormatInventory(tab.InventoryTransfer.OtherInventory), Is.EqualTo(["Potion x2"]));

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[1].Reference);

        Assert.That(tab.GroundDropZone.IsVisible, Is.False);
        Assert.That(tab.InventoryTransfer.Inventory.IsHighlighted, Is.False);
        Assert.That(tab.InventoryTransfer.OtherInventory.IsHighlighted, Is.True);

        await tab.DragDrop.DropAsync(tab.InventoryTransfer.OtherInventory.Items[0].Reference);

        Assert.That(FormatInventory(tab.InventoryTransfer.Inventory), Is.EqualTo(["Gem x1"]));
        Assert.That(FormatInventory(tab.InventoryTransfer.OtherInventory), Is.EqualTo(["Potion x2", "Ring x1"]));
        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));

        tab.DropBagCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.ActionPromptText, Is.EqualTo("Select a tile to drop the items on."));

        await world.HandleMapClickAsync(new WorldPosition(5, 4), null, 1);

        Assert.That(world.ActionPromptText, Is.Null);
        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([gemItem])
        }));
        Assert.That(session.World.State.Bags.Values, Is.EqualTo([
            new WorldBag(
                new WorldBagId("Bag0001"),
                new WorldPosition(5, 4),
                new WorldObjectVariant(0),
                new WorldInventory([firstPotionItem, secondPotionItem, ringItem]),
                AiPriority: 3)
        ]));
    }

    [Test]
    public async Task TakeFromBagTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition potion = Item("Potion", ItemCategory.PotionHeal);
        ItemDefinition gem = Item("Gem", ItemCategory.Valuable);
        ItemDefinition ring = Item("Ring", ItemCategory.Jewel);

        WorldItem firstPotionItem = new(new WorldItemId("Potion1"), potion.Id, Charges: null);
        WorldItem gemItem = new(new WorldItemId("Gem"), gem.Id, Charges: null);
        WorldItem secondPotionItem = new(new WorldItemId("Potion2"), potion.Id, Charges: null);
        WorldItem ringItem = new(new WorldItemId("Ring"), ring.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([firstPotionItem, gemItem, secondPotionItem, ringItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potion)
            .WithDefinition(gem)
            .WithDefinition(ring)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        gameViewModel.DevTools.IsFogEnabled = false;

        world.SelectStackItemCommand.Execute(stack.Id);
        world.OpenStackCommand.Execute(null);

        ManagementScreenViewModel management = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].GroupReference);
        await tab.DragDrop.DropAsync(tab.GroundDropZone.DropReference);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.OtherInventory.Items[0].Reference);

        Assert.That(tab.InventoryTransfer.Inventory.IsHighlighted, Is.True);
        Assert.That(tab.InventoryTransfer.OtherInventory.IsHighlighted, Is.False);

        await tab.DragDrop.DropAsync(tab.InventoryTransfer.Inventory.DropReference);

        Assert.That(tab.InventoryTransfer.Inventory.IsHighlighted, Is.False);
        Assert.That(FormatInventory(tab.InventoryTransfer.Inventory), Is.EqualTo(["Gem x1", "Potion x1", "Ring x1"]));
        Assert.That(FormatInventory(tab.InventoryTransfer.OtherInventory), Is.EqualTo(["Potion x1"]));
        Assert.That(tab.DropBagCommand.CanExecute(null), Is.True);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.OtherInventory.Items[0].Reference);
        await tab.DragDrop.DropAsync(tab.InventoryTransfer.Inventory.Items[1].Reference);

        Assert.That(FormatInventory(tab.InventoryTransfer.Inventory), Is.EqualTo(["Potion x2", "Gem x1", "Ring x1"]));
        Assert.That(FormatInventory(tab.InventoryTransfer.OtherInventory), Is.Empty);
        Assert.That(tab.IsBagVisible, Is.False);
        Assert.That(tab.DropBagCommand.CanExecute(null), Is.False);
        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(management));
    }

    [Test]
    public async Task ReorderBagTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition potion = Item("Potion", ItemCategory.PotionHeal);
        ItemDefinition gem = Item("Gem", ItemCategory.Valuable);
        ItemDefinition ring = Item("Ring", ItemCategory.Jewel);

        WorldItem firstPotionItem = new(new WorldItemId("Potion1"), potion.Id, Charges: null);
        WorldItem gemItem = new(new WorldItemId("Gem"), gem.Id, Charges: null);
        WorldItem secondPotionItem = new(new WorldItemId("Potion2"), potion.Id, Charges: null);
        WorldItem ringItem = new(new WorldItemId("Ring"), ring.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([firstPotionItem, gemItem, secondPotionItem, ringItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potion)
            .WithDefinition(gem)
            .WithDefinition(ring)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        gameViewModel.DevTools.IsFogEnabled = false;

        world.SelectStackItemCommand.Execute(stack.Id);
        world.OpenStackCommand.Execute(null);

        ManagementScreenViewModel management = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[1].Reference);
        await tab.DragDrop.DropAsync(tab.GroundDropZone.DropReference);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);
        await tab.DragDrop.DropAsync(tab.InventoryTransfer.Inventory.Items[1].Reference);

        Assert.That(FormatInventory(tab.InventoryTransfer.Inventory), Is.EqualTo(["Ring x1", "Potion x2"]));
        Assert.That(FormatInventory(tab.InventoryTransfer.OtherInventory), Is.EqualTo(["Gem x1"]));
        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([ringItem, firstPotionItem, secondPotionItem, gemItem])
        }));

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);
        await tab.DragDrop.DropAsync(tab.InventoryTransfer.OtherInventory.DropReference);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.OtherInventory.Items[0].Reference);
        await tab.DragDrop.DropAsync(tab.InventoryTransfer.OtherInventory.Items[1].Reference);

        Assert.That(FormatInventory(tab.InventoryTransfer.Inventory), Is.EqualTo(["Potion x2"]));
        Assert.That(FormatInventory(tab.InventoryTransfer.OtherInventory), Is.EqualTo(["Ring x1", "Gem x1"]));

        tab.DropBagCommand.Execute(null);

        await world.HandleMapClickAsync(new WorldPosition(5, 4), null, 1);

        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([firstPotionItem, secondPotionItem])
        }));
        Assert.That(session.World.State.Bags.Values, Is.EqualTo([
            new WorldBag(
                new WorldBagId("Bag0001"),
                new WorldPosition(5, 4),
                new WorldObjectVariant(0),
                new WorldInventory([ringItem, gemItem]),
                AiPriority: 3)
        ]));
    }

    [Test]
    public async Task UseBagItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition potion = HealingPotion(new ItemDefinitionId("potion1"), 50);
        ItemDefinition gem = Item("Gem", ItemCategory.Valuable);

        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);
        WorldItem gemItem = new(new WorldItemId("Gem"), gem.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 40, 0, leaderDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([potionItem, gemItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potion)
            .WithDefinition(gem)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        gameViewModel.DevTools.IsFogEnabled = false;

        world.SelectStackItemCommand.Execute(stack.Id);
        world.OpenStackCommand.Execute(null);

        ManagementScreenViewModel management = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);
        await tab.DragDrop.DropAsync(tab.GroundDropZone.DropReference);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);
        await tab.DragDrop.DropAsync(tab.InventoryTransfer.OtherInventory.DropReference);

        Assert.That(FormatInventory(tab.InventoryTransfer.Inventory), Is.Empty);
        Assert.That(FormatInventory(tab.InventoryTransfer.OtherInventory), Is.EqualTo(["name x1", "Gem x1"]));

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.OtherInventory.Items[0].Reference);
        await tab.DragDrop.DropAsync(FindSlot(tab.UnitGrid, GridPosition.FrontBottom).Reference);

        Assert.That(FormatInventory(tab.InventoryTransfer.Inventory), Is.Empty);
        Assert.That(FormatInventory(tab.InventoryTransfer.OtherInventory), Is.EqualTo(["Gem x1"]));
        Assert.That(session.World.State.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Inventory = new WorldInventory([gemItem]),
            Units = new UnitGrid<WorldUnit>.Builder()
                .Place(leader with { Hitpoints = 100 }, GridPosition.FrontBottom, false)
                .Build()
        }));
    }

    [Test]
    public void BagInCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        ItemDefinition potion = Item("Potion", ItemCategory.PotionHeal);
        ItemDefinition gem = Item("Gem", ItemCategory.Valuable);
        ItemDefinition ring = Item("Ring", ItemCategory.Jewel);

        WorldItem firstPotionItem = new(new WorldItemId("Potion1"), potion.Id, Charges: null);
        WorldItem gemItem = new(new WorldItemId("Gem"), gem.Id, Charges: null);
        WorldItem secondPotionItem = new(new WorldItemId("Potion2"), potion.Id, Charges: null);
        WorldItem ringItem = new(new WorldItemId("Ring"), ring.Id, Charges: null);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Virgile"),
                player.Id,
                new WorldPosition(4, 4),
                new UnitGrid<WorldUnit>.Builder()
                    .Place(leader, GridPosition.FrontBottom, false)
                    .Build(),
                movementPoints: 20) with
            {
                Inventory = new WorldInventory([firstPotionItem, gemItem, secondPotionItem, ringItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(potion)
            .WithDefinition(gem)
            .WithDefinition(ring)
            .WithCapital(capital)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        gameViewModel.OpenScreen(management);

        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(tab.IsBagVisible, Is.False);
        Assert.That(tab.DropBagCommand.CanExecute(null), Is.False);

        tab.DragDrop.BeginDrag(tab.InventoryTransfer.Inventory.Items[0].Reference);

        Assert.That(tab.GroundDropZone.IsVisible, Is.False);
        Assert.That(tab.InventoryTransfer.OtherInventory.IsHighlighted, Is.False);
    }

    [Test]
    public void InspectModifierOverflowTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                Hitpoints = new UnitStatModifier(20, 0, 0),
                Armor = new UnitStatModifier(15, 0, 0),
                Initiative = new UnitStatModifier(0, 10, 0),
                Damage = new UnitStatModifier(0, 50, 0),
                Accuracy = new UnitStatModifier(-10, 0, 0),
                Heal = new UnitStatModifier(5, 0, 0),
                ExperienceKilled = new UnitStatModifier(0, 25, 0),
                ExperienceNextLevel = new UnitStatModifier(0, -10, 0),
                Leadership = new UnitStatModifier(1, 0, 0),
                MaxMovement = new UnitStatModifier(2, 0, 0),
                VisionRadius = new UnitStatModifier(1, 0, 0),
                Negotiate = new UnitStatModifier(10, 0, 0)
            }
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 120, 0, leaderDefinition.Level, [UnitModifier.Permanent(modifier.Id)], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(modifier)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(modifier)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails.PermanentModifiers, Is.EqualTo(new UnitPermanentModifierListViewModel(
            [
                new UnitPermanentModifierViewModel(IconMoniker.ModifierHitpoint, null, "+20 hit points", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierArmor, null, "+15 armor", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierDamage, null, "+50% damage", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierAccuracy, null, "-10 accuracy", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierHeal, null, "+5 healing", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierInitiative, null, "+10% initiative", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierExperience, null, "+25% experience for killing this unit", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierExperience, null, "-10% experience to the next level", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierLeadership, null, "+1 leadership", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierMovement, null, "+2 movement", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierVision, null, "+1 vision", null, "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierThiefSpy, null, "+10 thief protection", null, "Permanent", null, 1)
            ])));
    }

    [Test]
    public void InspectUnconditionalModifierEffectsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitModifierDefinition sword = TestHelpers.SimpleModifier("sword") with
        {
            DescriptionTextId = new GlobalTextId("x000tg6000"),
            Effects = TestHelpers.SimpleModifierEffects() with { RegenerationPercent = 15 },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 20, 0) }, IsSecondaryAttack: false, IsWoundScaled: false),
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(0, 20, 0) }, IsSecondaryAttack: true, IsWoundScaled: false),
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { RegenerationPercent = 15 }, IsSecondaryAttack: true, IsWoundScaled: false),
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { AttackSource = UnitAttackSource.Fire }, IsSecondaryAttack: false, IsWoundScaled: false),
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { DrainPercent = 25 }, IsSecondaryAttack: true, IsWoundScaled: false),
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.GreaterOrEqual, 100)],
                    TestHelpers.SimpleModifierEffects() with { Accuracy = new UnitStatModifier(10, 0, 0) },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition orb = TestHelpers.SimpleModifier("orb") with
        {
            DescriptionTextId = new GlobalTextId("x000tg6000"),
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { AttackSource = UnitAttackSource.Life }, IsSecondaryAttack: false, IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition naturalArmor = TestHelpers.SimpleModifier("natural-armor") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects([], TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(20, 0, 0) }, IsSecondaryAttack: false, IsWoundScaled: false)
            ]
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [UnitModifier.FromEquipment(sword.Id), UnitModifier.FromEquipment(orb.Id), UnitModifier.Permanent(naturalArmor.Id)], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(sword)
            .AddUnitModifier(orb)
            .AddUnitModifier(naturalArmor)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(sword)
            .WithDefinition(orb)
            .WithDefinition(naturalArmor)
            .WithLeaderUpgrade(new LeaderUpgradeDefinition(
                player.LordId,
                naturalArmor.Id,
                MinLevel: 3,
                LeaderCategory: null,
                Priority: 99,
                new GlobalTextId("natural-armor-name"),
                new GlobalTextId("natural-armor-description")))
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails.PermanentModifiers, Is.EqualTo(new UnitPermanentModifierListViewModel(
            [
                new UnitPermanentModifierViewModel(IconMoniker.ModifierArmor, new AssetIconKey.Modifier(naturalArmor.Id) { ModId = null }, "natural-armor-name", "natural-armor-description", "Permanent", "+20 armor", 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierHeal, new AssetIconKey.Modifier(sword.Id) { ModId = null }, "+15% regeneration", null, "From equipment", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierHitpoint, new AssetIconKey.Modifier(sword.Id) { ModId = null }, "Drain life 25%", null, "From equipment", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierDamage, new AssetIconKey.Modifier(orb.Id) { ModId = null }, "Attack source: Life", null, "From equipment", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierDamage, null, "+20% damage", null, "From equipment", null, 1)
            ])));
    }

    [Test]
    public void InspectNamedModifiersTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitModifierDefinition rage = TestHelpers.SimpleModifier("rage") with
        {
            NameTextId = new GlobalTextId("Wild Rage"),
            DescriptionTextId = new GlobalTextId("Below 50% HP, drain life 25%"),
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.LessOrEqual, 50)],
                    TestHelpers.SimpleModifierEffects() with { DrainPercent = 25 },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition hunger = TestHelpers.SimpleModifier("hunger") with
        {
            NameTextId = new GlobalTextId("Hunger"),
            DescriptionTextId = new GlobalTextId("Below 50% HP, drain life 25%"),
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.LessOrEqual, 50)],
                    TestHelpers.SimpleModifierEffects() with { DrainPercent = 25 },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitModifierDefinition unnamed = TestHelpers.SimpleModifier("unnamed") with
        {
            NameTextId = null,
            DescriptionTextId = new GlobalTextId("Below 50% HP, drain life 25%"),
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.HitpointsPercent(UnitModifierCondition.ComparisonType.LessOrEqual, 50)],
                    TestHelpers.SimpleModifierEffects() with { DrainPercent = 25 },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [UnitModifier.Permanent(rage.Id), UnitModifier.Permanent(rage.Id), UnitModifier.Permanent(hunger.Id), UnitModifier.Permanent(unnamed.Id)], null, false);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(rage)
            .AddUnitModifier(hunger)
            .AddUnitModifier(unnamed)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Virgile"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(stackDefinitions, [(leader, GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(rage)
            .WithDefinition(hunger)
            .WithDefinition(unnamed)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, stack.Id));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        UnitDetailsViewModel leaderDetails = Assert.NotNull(FindSlot(screen.UnitGrid, GridPosition.FrontBottom).Details);

        Assert.That(leaderDetails.PermanentModifiers, Is.EqualTo(new UnitPermanentModifierListViewModel(
            [
                new UnitPermanentModifierViewModel(IconMoniker.ModifierHitpoint, new AssetIconKey.Modifier(rage.Id) { ModId = null }, "Wild Rage", "Below 50% HP, drain life 25%", "Permanent", null, 2),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierHitpoint, new AssetIconKey.Modifier(hunger.Id) { ModId = null }, "Hunger", "Below 50% HP, drain life 25%", "Permanent", null, 1),
                new UnitPermanentModifierViewModel(IconMoniker.ModifierHitpoint, new AssetIconKey.Modifier(unnamed.Id) { ModId = null }, "Below 50% HP, drain life 25%", null, "Permanent", null, 1)
            ])));
    }

    [Test]
    public void ModEquipmentNamesTest()
    {
        using Sandbox sb = Sandbox.Create();

        ZipFile.ExtractToDirectory(GameDataCommon.Path, sb.GetPath("Data"));
        sb.CreateDirectory("Data/Mods/renegades/Globals");
        sb.CreateDirectory("Data/Mods/renegades/Interf");
        sb.CreateDirectory("Data/Mods/renegades/Languages/ru/Globals");
        File.Copy(sb.GetPath("Data/Globals/Tglobal.json"), sb.GetPath("Data/Mods/renegades/Globals/Tglobal.json"));
        sb.WriteTextFile("Data/Mods/renegades/Interf/TApp.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "TXT_ID": "X100TA1000", "TEXT": "Relic", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1001", "TEXT": "Relics", "VERIFIED": false, "CONTEXT": null }
              ]
            }
            """);
        sb.WriteTextFile("Data/Mods/renegades/Languages/ru/Globals/Tglobal.json", """
            {
              "formatVersion": 1,
              "rows": [
                { "TXT_ID": "X100TA1000", "TEXT": "Реликвия", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1001", "TEXT": "Реликвии", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1002", "TEXT": "Оружие I", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1003", "TEXT": "Оружие II", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1004", "TEXT": "Стяг", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1005", "TEXT": "Доспех I", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1006", "TEXT": "Доспех II", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1007", "TEXT": "Обувь", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1008", "TEXT": "Все вещи", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1009", "TEXT": "Доспехи", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1010", "TEXT": "Стяги", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1011", "TEXT": "Вся обувь", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1012", "TEXT": "Зелья", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1013", "TEXT": "Всё оружие", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1014", "TEXT": "Свитки", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1015", "TEXT": "Сокровища", "VERIFIED": false, "CONTEXT": null },
                { "TXT_ID": "X100TA1016", "TEXT": "Прочее", "VERIFIED": false, "CONTEXT": null }
              ]
            }
            """);
        ZipFile.CreateFromDirectory(sb.GetPath("Data"), sb.GetPath("Data.galleandata"), CompressionLevel.NoCompression, includeBaseDirectory: false);

        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        GameLoader modGameLoader = new(new RandomProvider(0), sb.GetPath("Data.galleandata"), modDataPaths: [], new ModInfo(new ModId("renegades"), "Renegades", "1.2", "Ethan Petty", ImmutableSortedDictionary<Language, string>.Empty, [Language.English, Language.Russian]));

        (GameSession session, IGameTextProvider originalTexts) = gameLoader.LoadScenario(GameLoader.TutorialScenarioId, customScenario: null, worldState: null, Language.English);
        IGameTextProvider englishTexts = modGameLoader.LoadTexts(GameLoader.TutorialScenarioId, customScenario: null, Language.English);
        IGameTextProvider russianTexts = modGameLoader.LoadTexts(GameLoader.TutorialScenarioId, customScenario: null, Language.Russian);

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, originalTexts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        ManagementScreenViewModel management = new(gameModel, gameViewModel, ManagementScreenType.Stack, null, ScreenMusic.Keep, null, owner => new StackTabViewModel(gameModel, gameViewModel, owner, new WorldStackId("S253KC0000")));
        StackTabViewModel screen = Assert.IsOfType<StackTabViewModel>(management.Tab);

        Assert.That(screen.Equipment.Slots.Select(slot => slot.Label), Is.EqualTo([
            "Banner",
            "Tome",
            "Battle item I",
            "Battle item II",
            "Artifact I",
            "Artifact II",
            "Boots"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.AllFilters.Select(filter => filter.Name), Is.EqualTo([
            "All items",
            "Artifacts",
            "Tomes",
            "Banners",
            "Boots",
            "Potions",
            "Orbs & talismans",
            "Scrolls & staffs",
            "Valuables",
            "Special items"
        ]));

        gameModel.Texts = englishTexts;

        Assert.That(screen.Equipment.Slots.Select(slot => slot.Label), Is.EqualTo([
            "Banner",
            "Relic",
            "Battle item I",
            "Battle item II",
            "Artifact I",
            "Artifact II",
            "Boots"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.AllFilters.Select(filter => filter.Name), Is.EqualTo([
            "All items",
            "Artifacts",
            "Relics",
            "Banners",
            "Boots",
            "Potions",
            "Orbs & talismans",
            "Scrolls & staffs",
            "Valuables",
            "Special items"
        ]));

        gameModel.Texts = russianTexts;

        Assert.That(screen.Equipment.Slots.Select(slot => slot.Label), Is.EqualTo([
            "Стяг",
            "Реликвия",
            "Оружие I",
            "Оружие II",
            "Доспех I",
            "Доспех II",
            "Обувь"
        ]));
        Assert.That(screen.InventoryTransfer.Inventory.AllFilters.Select(filter => filter.Name), Is.EqualTo([
            "Все вещи",
            "Доспехи",
            "Реликвии",
            "Стяги",
            "Вся обувь",
            "Зелья",
            "Всё оружие",
            "Свитки",
            "Сокровища",
            "Прочее"
        ]));
    }
}
