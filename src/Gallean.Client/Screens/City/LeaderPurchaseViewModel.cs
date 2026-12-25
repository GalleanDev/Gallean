using CommunityToolkit.Mvvm.ComponentModel;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class LeaderPurchaseViewModel : AbstractGameScreenViewModel
{
    private readonly WorldFortificationId fortificationId;
    private readonly Action? onPurchased;

    public LeaderPurchaseViewModel(
        GameModel gameModel,
        GameViewModel gameViewModel,
        WorldFortificationId fortificationId,
        Action? onPurchased = null)
        : base(gameModel, gameViewModel)
    {
        this.fortificationId = fortificationId;
        this.onPurchased = onPurchased;

        RefreshView();
    }

    [ObservableProperty]
    public partial IReadOnlyList<LeaderPurchaseItemViewModel> Options { get; private set; } = [];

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
        Options = BuildOptions();
    }

    public void ConfirmPurchase(LeaderPurchaseItemViewModel item)
    {
        UnitDefinition definition = GameModel.Definitions.GetUnit(item.LeaderId);

        Game.OpenScreen(new ConfirmPromptViewModel(
            TrSpans("Hire leader"),
            TrSpans("Do you wish to hire {0:b}?", item.Name),
            Tr("Hire"),
            new ResourceSetViewModel(definition.PurchaseCost, ResourceSetProjection.All),
            ConfirmPromptType.Primary,
            () => PurchaseAsync(item)));
    }

    private async Task PurchaseAsync(LeaderPurchaseItemViewModel item)
    {
        if (await TryDispatchWorldActionAsync(new WorldPurchaseLeaderCommand(fortificationId, item.LeaderId)))
        {
            WorldFortification fortification = WorldState.Fortifications[fortificationId];
            WorldPlan plan = WorldPlan.For(WorldState);
            WorldStack? stack = plan.GetStackAt(fortification.Entrance);

            if (stack is not null && Game.RootScreen is WorldScreenViewModel world)
            {
                world.SelectStack(stack.Id);
            }

            CloseSelf();
            onPurchased?.Invoke();
        }
    }

    private IReadOnlyList<LeaderPurchaseItemViewModel> BuildOptions()
    {
        WorldPlayer player = WorldState.Players[ViewPlayerId];
        WorldRaceDefinition race = GameModel.Definitions.GetRace(player.Race);

        List<LeaderPurchaseItemViewModel> result = [];

        foreach (UnitDefinitionId leaderId in race.Leaders)
        {
            UnitDefinition definition = GameModel.Definitions.GetUnit(leaderId);
            string name = GameModel.Texts.GetGlobalText(definition.NameTextId).Text;
            string description = GameModel.Texts.GetGlobalText(definition.DescriptionTextId).Text;
            string? unavailableReason;

            WorldPurchaseLeaderCommand command = new(fortificationId, leaderId);
            WorldCommandResult commandResult = GameModel.World.DryRunCommand(command);

            if (commandResult.Failed && commandResult.Error.Value != WorldCommandError.InsufficientResources)
            {
                unavailableReason = FormatUnavailability(commandResult.Error.Value, definition);
            }
            else
            {
                unavailableReason = null;
            }

            WorldUnit unit = new(UnitDetailsViewModel.PreviewUnitId, leaderId, definition.MaxHitpoints, Experience: 0, definition.Level, [], null, false);
            UnitDetailsViewModel details = UnitDetailsViewModel.CreateFromWorld(unit, null, GameModel.Definitions, GameModel.Texts, GameModel.Stats);

            result.Add(new LeaderPurchaseItemViewModel(
                this,
                leaderId,
                GameModel.ModId,
                name,
                description,
                new OfferStatusViewModel(new OfferPriceViewModel(definition.PurchaseCost, player.Resources), unavailableReason),
                details));
        }

        return result;
    }

    private string FormatUnavailability(WorldCommandError error, UnitDefinition definition)
    {
        switch (error)
        {
            case WorldCommandError.TargetOccupied:
                return Tr("City entrance is occupied");

            case WorldCommandError.UnitMissingPrerequisite when definition.RequiredBuildingId is not null:
                WorldPlayerBuildingDefinition building = GameModel.Definitions.GetPlayerBuilding(definition.RequiredBuildingId.Value);
                return Tr("Requires {0}", GameModel.Texts.GetGlobalText(building.NameTextId).Text);

            default:
                return WorldCommandErrorFormatter.Format(error);
        }
    }
}
