using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class LeaderUpgradeViewModel : AbstractGameScreenViewModel
{
    private readonly WorldStackId stackId;
    private UnitModifierDefinitionId? selectedModifierId;

    public LeaderUpgradeViewModel(GameModel gameModel, GameViewModel gameViewModel, WorldStackId stackId)
        : base(gameModel, gameViewModel)
    {
        this.stackId = stackId;

        RefreshView();
    }

    [ObservableProperty]
    public partial IReadOnlyList<LeaderUpgradeItemViewModel> Options { get; private set; } = [];

    [ObservableProperty]
    public partial LeaderUpgradeHeaderViewModel? Header { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LearnCommand))]
    public partial bool HasSelectedUpgrade { get; private set; }

    protected override bool TryClose()
    {
        PostponeCommand.Execute(null);

        return true;
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        RefreshView();
    }

    public void SelectUpgrade(LeaderUpgradeItemViewModel item)
    {
        if (IsBusy)
        {
            return;
        }

        selectedModifierId = item.ModifierId;

        ApplySelection();
    }

    [RelayCommand(CanExecute = nameof(HasSelectedUpgrade))]
    private async Task LearnAsync()
    {
        if (selectedModifierId is null)
        {
            return;
        }

        if (!await TryDispatchWorldActionAsync(new WorldSelectLeaderUpgradeCommand(stackId, selectedModifierId.Value)))
        {
            return;
        }

        selectedModifierId = null;

        if (!WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack) || stack.PendingLeaderUpgrades <= 0)
        {
            CloseSelf();
        }
        else
        {
            RefreshView();
        }
    }

    [RelayCommand]
    private async Task PostponeAsync()
    {
        if (WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack) && stack.PendingLeaderUpgrades > 0)
        {
            if (!await TryDispatchWorldActionAsync(new WorldPostponeLeaderUpgradeCommand(stackId)))
            {
                return;
            }
        }

        CloseSelf();
    }

    private void RefreshView()
    {
        if (!WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack))
        {
            selectedModifierId = null;
            Header = null;
            Options = [];
            HasSelectedUpgrade = false;

            return;
        }

        (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(GameModel.Definitions);

        WorldPlayer owner = WorldState.Players[stack.OwnerId];
        string name = UnitNameResolver.Resolve(leader, GameModel.Definitions, GameModel.Texts);

        Header = new LeaderUpgradeHeaderViewModel(
            new AssetSpriteKey.UnitFace(leader.DefinitionId) { ModId = GameModel.ModId },
            Tr("{0} reached level {1}", name, leader.Level),
            TrSpans("Upgrades to select: {0:*}", stack.PendingLeaderUpgrades),
            UnitDetailsViewModel.CreateFromWorld(leader, owner, GameModel.Definitions, GameModel.Texts, GameModel.Stats));

        Options = BuildOptions();

        ApplySelection();
    }

    private void ApplySelection()
    {
        if (!Options.Any(option => option.Status.IsAvailable && option.ModifierId == selectedModifierId))
        {
            selectedModifierId = null;
        }

        foreach (LeaderUpgradeItemViewModel option in Options)
        {
            option.IsSelected = option.ModifierId == selectedModifierId;
        }

        HasSelectedUpgrade = selectedModifierId is not null;
    }

    private IReadOnlyList<LeaderUpgradeItemViewModel> BuildOptions()
    {
        WorldGetLeaderUpgradeInfoCommand.Result info = ResolveLeaderUpgradeInfo();
        LeaderUpgradeDefinition? recommendedUpgrade = GetRecommendedUpgrade(info);
        IEnumerable<WorldGetLeaderUpgradeInfoCommand.Upgrade> upgrades = info.Upgrades.OrderByDescending(upgrade => upgrade.Definition == recommendedUpgrade);

        List<LeaderUpgradeItemViewModel> result = [];

        foreach ((LeaderUpgradeDefinition definition, bool _, WorldCommandError? error) in upgrades)
        {
            string? unavailableReason;

            if (error is not null)
            {
                unavailableReason = WorldCommandErrorFormatter.Format(error.Value);
            }
            else
            {
                unavailableReason = null;
            }

            GlobalText name = GameModel.Texts.GetGlobalText(definition.NameTextId);
            GlobalText description = GameModel.Texts.GetGlobalText(definition.DescriptionTextId);

            result.Add(new LeaderUpgradeItemViewModel(
                this,
                definition.ModifierId,
                UnitModifierIconResolver.Resolve(GameModel.Definitions.GetUnitModifier(definition.ModifierId), GameModel.Definitions),
                new AssetIconKey.Modifier(definition.ModifierId) { ModId = GameModel.Definitions.ModId },
                GlobalTextFormatter.Format(name),
                GlobalTextFormatter.Format(description),
                definition == recommendedUpgrade,
                unavailableReason));
        }

        return result;
    }

    private LeaderUpgradeDefinition? GetRecommendedUpgrade(WorldGetLeaderUpgradeInfoCommand.Result info)
    {
        foreach (WorldGetLeaderUpgradeInfoCommand.Upgrade upgrade in info.Upgrades)
        {
            if (upgrade.IsPreferred)
            {
                UnitModifierDefinition modifier = GameModel.Definitions.GetUnitModifier(upgrade.Definition.ModifierId);

                if (modifier.Effects.Leadership.Flat > 0)
                {
                    return upgrade.Definition;
                }
            }
        }

        return null;
    }

    private WorldGetLeaderUpgradeInfoCommand.Result ResolveLeaderUpgradeInfo()
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetLeaderUpgradeInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetLeaderUpgradeInfoCommand(stackId));

        if (commandResult.Failed)
        {
            return new WorldGetLeaderUpgradeInfoCommand.Result([]);
        }
        else
        {
            return commandResult.Data;
        }
    }
}
