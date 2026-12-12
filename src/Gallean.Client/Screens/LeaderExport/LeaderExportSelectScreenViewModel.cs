using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class LeaderExportSelectScreenViewModel : AbstractGameScreenViewModel
{
    private readonly Action<AbstractScreenViewModel> onExported;
    private readonly ScenarioExporter scenarioExporter;

    public LeaderExportSelectScreenViewModel(
        GameModel gameModel,
        GameViewModel gameViewModel,
        Action<AbstractScreenViewModel> onExported)
        : base(gameModel, gameViewModel)
    {
        this.onExported = onExported;

        scenarioExporter = new ScenarioExporter(gameModel.Definitions, gameModel.Texts, gameModel.Globals);
        Leaders = BuildLeaders(Snapshot);
        SelectedLeader = ResolveSelection(null);
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    public partial LeaderExportLeaderViewModel? SelectedLeader { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<LeaderExportLeaderViewModel> Leaders { get; private set; } = [];

    public bool IsEmpty => Leaders.Count == 0;

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        WorldStackId? selectedStackId = SelectedLeader?.StackId;

        Leaders = BuildLeaders(current);
        SelectedLeader = ResolveSelection(selectedStackId);
    }

    [RelayCommand(CanExecute = nameof(HasSelectedLeader))]
    private async Task ExportAsync()
    {
        if (SelectedLeader is null)
        {
            return;
        }

        WorldStack stack = WorldState.Stacks[SelectedLeader.StackId];
        ScenarioLeader scenarioLeader = scenarioExporter.ExportLeader(stack, WorldState.Players[stack.OwnerId]);

        if (await Game.TryExportLeaderAsync(GameModel.ModId, scenarioLeader))
        {
            Game.ShowInfo(IconMoniker.Leader, Tr("Leader exported"), SelectedLeader.Name);
            onExported(this);
        }
    }

    private bool HasSelectedLeader()
    {
        return SelectedLeader is not null;
    }

    private LeaderExportLeaderViewModel? ResolveSelection(WorldStackId? stackId)
    {
        foreach (LeaderExportLeaderViewModel leader in Leaders)
        {
            if (leader.StackId == stackId)
            {
                return leader;
            }
        }

        return Leaders.Count > 0 ? Leaders[0] : null;
    }

    private IReadOnlyList<LeaderExportLeaderViewModel> BuildLeaders(GameSnapshot snapshot)
    {
        WorldState state = snapshot.WorldState;
        ImmutableArray<WorldStack> exportableStacks = scenarioExporter.GetExportableStacks(state, snapshot.ViewPlayerId);
        List<WorldStack> stacks = [.. exportableStacks];

        stacks.Sort(CompareStacks);

        List<LeaderExportLeaderViewModel> result = [];

        foreach (WorldStack stack in stacks)
        {
            (WorldUnit leader, _, _) = stack.GetLeader(GameModel.Definitions);
            List<AssetSpriteKey.ItemIcon> itemIcons = [];

            foreach (WorldItem item in stack.Equipment.Items.Values)
            {
                itemIcons.Add(ItemIconResolver.Resolve(GameModel.Definitions, item.DefinitionId));
            }

            UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(
                leader, state.Players[stack.OwnerId], GameModel.Definitions, GameModel.Texts, GameModel.Stats);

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

    private int CompareStacks(WorldStack left, WorldStack right)
    {
        (WorldUnit leftLeader, _, _) = left.GetLeader(GameModel.Definitions);
        (WorldUnit rightLeader, _, _) = right.GetLeader(GameModel.Definitions);
        int rv;

        rv = rightLeader.Level.CompareTo(leftLeader.Level);
        if (rv != 0)
        {
            return rv;
        }

        rv = right.BattlesWon.CompareTo(left.BattlesWon);
        if (rv != 0)
        {
            return rv;
        }

        rv = string.CompareOrdinal(left.Id.Value, right.Id.Value);
        if (rv != 0)
        {
            return rv;
        }

        return 0;
    }
}
