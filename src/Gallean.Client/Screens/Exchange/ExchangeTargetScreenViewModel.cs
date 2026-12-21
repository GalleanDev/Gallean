using CommunityToolkit.Mvvm.ComponentModel;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class ExchangeTargetScreenViewModel : AbstractGameScreenViewModel
{
    private readonly WorldStackId stackId;
    private readonly Func<WorldStackId, Task> exchangeAction;

    public ExchangeTargetScreenViewModel(
        GameModel gameModel,
        GameViewModel gameViewModel,
        WorldStackId stackId,
        Func<WorldStackId, Task> exchangeAction)
        : base(gameModel, gameViewModel)
    {
        this.stackId = stackId;
        this.exchangeAction = exchangeAction;

        RefreshView();
    }

    [ObservableProperty]
    public partial IReadOnlyList<ExchangeTargetItemViewModel> Targets { get; private set; } = [];

    public async Task SelectAsync(ExchangeTargetItemViewModel item)
    {
        if (IsBusy)
        {
            return;
        }

        CloseSelf();

        await exchangeAction(item.StackId);
    }

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        RefreshView();
    }

    private void RefreshView()
    {
        List<ExchangeTargetItemViewModel> targets = [];

        if (WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack))
        {
            foreach (WorldStack other in ExchangeStackResolver.Resolve(WorldState, stack))
            {
                targets.Add(BuildTarget(other));
            }
        }

        Targets = targets;
    }

    private ExchangeTargetItemViewModel BuildTarget(WorldStack stack)
    {
        (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(GameModel.Definitions);
        List<AssetSpriteKey.UnitPortrait> unitPortraitKeys = [];

        foreach ((WorldUnit unit, GridPosition _) in stack.Units.GetUnits())
        {
            if (unit.Id != leader.Id)
            {
                unitPortraitKeys.Add(new AssetSpriteKey.UnitPortrait(unit.DefinitionId) { ModId = GameModel.ModId });
            }
        }

        return new ExchangeTargetItemViewModel(
            this,
            stack.Id,
            new AssetSpriteKey.UnitPortrait(leader.DefinitionId) { ModId = GameModel.ModId },
            UnitNameResolver.Resolve(leader, GameModel.Definitions, GameModel.Texts),
            LeaderFormatter.FormatLevel(leader.Level),
            unitPortraitKeys);
    }
}
