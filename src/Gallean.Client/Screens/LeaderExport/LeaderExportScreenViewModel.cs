using System.Collections.Immutable;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class LeaderExportScreenViewModel : AbstractGameScreenViewModel
{
    private readonly ScenarioId nextScenarioId;
    private readonly ScenarioExporter scenarioExporter;
    private readonly List<WorldItem> selectedItems = [];

    public LeaderExportScreenViewModel(GameModel gameModel, GameViewModel gameViewModel)
        : base(gameModel, gameViewModel)
    {
        Debug.Assert(gameModel.Scenario.Definition.NextScenarioId is not null);

        nextScenarioId = gameModel.Scenario.Definition.NextScenarioId.Value;
        scenarioExporter = new ScenarioExporter(gameModel.Definitions, gameModel.Texts, gameModel.Globals);
        Leaders = BuildLeaders();
        SelectedLeader = Leaders.Count > 0 ? Leaders[0] : null;

        RefreshItems();
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    public partial LeaderExportLeaderViewModel? SelectedLeader { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<LeaderExportItemViewModel> Items { get; private set; } = [];

    [ObservableProperty]
    public partial string ItemsTitle { get; private set; } = "";

    public IReadOnlyList<LeaderExportLeaderViewModel> Leaders { get; }

    public string Instruction => Tr("Select a leader and up to {0} items to bring to the next quest.", scenarioExporter.ItemLimit);

    public static bool CanExportLeader(GameModel gameModel)
    {
        GameSnapshot snapshot = gameModel.Snapshot;
        ScenarioExporter exporter = new(gameModel.Definitions, gameModel.Texts, gameModel.Globals);
        ImmutableArray<WorldStack> stacks = exporter.GetExportableStacks(snapshot.WorldState, snapshot.ViewPlayerId);

        return stacks.Length > 0;
    }

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
    }

    partial void OnSelectedLeaderChanged(LeaderExportLeaderViewModel? value)
    {
        RefreshItems();
    }

    public void AddItem(LeaderExportItemViewModel row)
    {
        foreach (WorldItem item in row.Items)
        {
            if (!selectedItems.Contains(item))
            {
                selectedItems.Add(item);
                break;
            }
        }

        RefreshItems();
    }

    public void RemoveItem(LeaderExportItemViewModel row)
    {
        for (int index = selectedItems.Count - 1; index >= 0; index--)
        {
            if (row.Items.Contains(selectedItems[index]))
            {
                selectedItems.RemoveAt(index);
                break;
            }
        }

        RefreshItems();
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync()
    {
        if (SelectedLeader is null)
        {
            return;
        }

        WorldStack stack = WorldState.Stacks[SelectedLeader.StackId];
        ScenarioLeader scenarioLeader = scenarioExporter.ExportLeader(stack, selectedItems);

        if (selectedItems.Count < scenarioExporter.ItemLimit && HasUnselectedItems())
        {
            Game.OpenScreen(new ConfirmPromptViewModel(
                TrSpans("Export leader"),
                FormatUnderLimitPrompt(selectedItems.Count),
                Tr("Continue"),
                ConfirmPromptType.Primary,
                () => Game.StartNextScenarioAsync(GameModel, nextScenarioId, scenarioLeader)));
        }
        else
        {
            await Game.StartNextScenarioAsync(GameModel, nextScenarioId, scenarioLeader);
        }
    }

    private bool HasUnselectedItems()
    {
        foreach (LeaderExportItemViewModel row in Items)
        {
            if (row.Selected < row.Items.Count)
            {
                return true;
            }
        }

        return false;
    }

    private bool CanExport()
    {
        return SelectedLeader is not null;
    }

    private static TextSpans FormatUnderLimitPrompt(int selectedCount)
    {
        return selectedCount switch
        {
            0 => TrSpans("Continue without any items?"),
            1 => TrSpans("Continue with only one item?"),
            _ => TrSpans("Continue with only {0} items?", selectedCount)
        };
    }

    private IReadOnlyList<LeaderExportLeaderViewModel> BuildLeaders()
    {
        List<LeaderExportLeaderViewModel> result = [];

        IEnumerable<WorldStack> stacks = scenarioExporter
            .GetExportableStacks(WorldState, ViewPlayerId)
            .OrderByDescending(stack => stack.BattlesWon);

        foreach (WorldStack stack in stacks)
        {
            (WorldUnit leader, _, _) = stack.GetLeader(GameModel.Definitions);
            List<AssetSpriteKey.ItemIcon> itemIcons = [];

            foreach (WorldItem item in stack.Equipment.Items.Values)
            {
                itemIcons.Add(ItemIconResolver.Resolve(GameModel.Definitions, item.DefinitionId));
            }

            UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(
                leader, WorldState.Players[stack.OwnerId], GameModel.Definitions, GameModel.Texts, GameModel.Stats);

            result.Add(new LeaderExportLeaderViewModel(
                stack.Id,
                new AssetSpriteKey.UnitPortrait(leader.DefinitionId) { ModId = GameModel.ModId },
                UnitNameResolver.Resolve(leader, GameModel.Definitions, GameModel.Texts),
                LeaderFormatter.FormatLevel(leader.Level),
                LeaderFormatter.FormatBattlesWon(stack.BattlesWon),
                itemIcons,
                details));
        }

        return result;
    }

    private void RefreshItems()
    {
        Items = BuildItems();
        ItemsTitle = Tr("Items ({0} / {1})", selectedItems.Count, scenarioExporter.ItemLimit);
    }

    private IReadOnlyList<LeaderExportItemViewModel> BuildItems()
    {
        List<WorldItem> remainingItems = [.. ScenarioExporter.GetExportableItems(WorldState, ViewPlayerId)];
        List<LeaderExportItemViewModel> result = [];

        IEnumerable<WorldStack> stacks = WorldState.Stacks.Values
            .Where(stack => stack.OwnerId == ViewPlayerId)
            .OrderByDescending(stack => stack.Id == SelectedLeader?.StackId)
            .ThenByDescending(stack => stack.BattlesWon);

        foreach (WorldStack stack in stacks)
        {
            ImmutableArray<WorldItem> equippedItems = [.. remainingItems.Where(item => stack.Equipment.Items.ContainsValue(item))];

            remainingItems.RemoveAll(equippedItems.Contains);
            result.AddRange(BuildItemRows(equippedItems, BuildWearer(stack)));
        }

        result.AddRange(BuildItemRows([.. remainingItems], wearer: null));

        return result;
    }

    private LeaderExportWearerViewModel BuildWearer(WorldStack stack)
    {
        (WorldUnit leader, _, _) = stack.GetLeader(GameModel.Definitions);

        return new LeaderExportWearerViewModel(
            new AssetSpriteKey.UnitPortrait(leader.DefinitionId) { ModId = GameModel.ModId },
            UnitNameResolver.Resolve(leader, GameModel.Definitions, GameModel.Texts));
    }

    private IReadOnlyList<LeaderExportItemViewModel> BuildItemRows(ImmutableArray<WorldItem> items, LeaderExportWearerViewModel? wearer)
    {
        WorldResourceSet resources = WorldState.Players[ViewPlayerId].Resources;
        ImmutableArray<ItemGroup> groups = ItemGroup.Build(items);
        bool limitReached = selectedItems.Count >= scenarioExporter.ItemLimit;
        List<LeaderExportItemViewModel> result = [];

        foreach (ItemGroup group in groups.OrderByDescending(group => GetPrice(group.DefinitionId)))
        {
            int selected = 0;

            foreach (WorldItem item in group.Items)
            {
                if (selectedItems.Contains(item))
                {
                    selected++;
                }
            }

            ItemDefinition definition = GameModel.Definitions.GetItem(group.DefinitionId);
            ItemDetailsViewModel details = ItemDetailsViewModel.Create(
                group.DefinitionId,
                group.Charges,
                resources,
                GameModel.Definitions,
                GameModel.Texts);

            result.Add(new LeaderExportItemViewModel(
                this,
                group.Items,
                ItemIconResolver.Resolve(GameModel.Definitions, group.DefinitionId),
                ItemFormatter.FormatName(GameModel.Definitions, GameModel.Texts, group.DefinitionId, group.Charges),
                new OfferPriceViewModel(definition.Value),
                selected,
                wearer,
                canAdd: selected < group.Items.Length && !limitReached,
                details));
        }

        return result;
    }

    private int GetPrice(ItemDefinitionId definitionId)
    {
        ItemDefinition definition = GameModel.Definitions.GetItem(definitionId);

        return definition.Value.Gold;
    }
}
