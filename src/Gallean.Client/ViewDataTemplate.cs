using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace Gallean.Client;

internal sealed class ViewDataTemplate : IDataTemplate
{
    public Control Build(object? data)
    {
        Control control = data switch
        {
            AlertViewModel => new AlertView(),
            AssetPackFeaturesPromptViewModel => new AssetPackFeaturesPromptView(),
            AttackPromptViewModel => new AttackPromptView(),
            BattleLogPopupViewModel => new BattleLogPopupView(),
            BattleScreenViewModel => new BattleScreenView(),
            BriefingScreenViewModel => new BriefingScreenView(),
            BuildingTabViewModel => new BuildingTabView(),
            CampaignSelectScreenViewModel => new CampaignSelectScreenView(),
            CapitalSceneViewModel => new CapitalSceneView(),
            CityTabViewModel => new CityTabView(),
            ConfirmPromptViewModel => new ConfirmPromptView(),
            BuildingDetailsViewModel => new BuildingDetailsView(),
            DetailsViewModel => new DetailsView(),
            DevToolsViewModel => new DevToolsView(),
            DiplomacyProposalViewModel => new DiplomacyProposalView(),
            DiplomacyTabViewModel => new DiplomacyTabView(),
            ErrorScreenViewModel => new ErrorScreenView(),
            ExchangeTabViewModel => new ExchangeTabView(),
            ExchangeTargetScreenViewModel => new ExchangeTargetScreenView(),
            ExitPromptViewModel => new ExitPromptView(),
            GameEndedScreenViewModel => new GameEndedScreenView(),
            GameMenuViewModel => new GameMenuView(),
            HotseatTurnScreenViewModel => new HotseatTurnScreenView(),
            ItemDetailsViewModel => new ItemDetailsView(),
            LeaderBlankslateViewModel => new LeaderBlankslateView(),
            LeaderExportScreenViewModel => new LeaderExportScreenView(),
            LeaderExportSelectScreenViewModel => new LeaderExportSelectScreenView(),
            LeaderImportScreenViewModel => new LeaderImportScreenView(),
            LeaderPurchaseViewModel => new LeaderPurchaseView(),
            LeaderUpgradeViewModel => new LeaderUpgradeView(),
            LoadGameScreenViewModel => new LoadGameScreenView(),
            LoadingScreenViewModel => new LoadingScreenView(),
            LootScreenViewModel => new LootScreenView(),
            MageTabViewModel => new MageTabView(),
            MainMenuScreenViewModel => new MainMenuScreenView(),
            ModAssetsPromptViewModel => new ModAssetsPromptView(),
            ModSelectPromptViewModel => new ModSelectPromptView(),
            ManagementScreenViewModel => new ManagementScreenView(),
            MercenaryTabViewModel => new MercenaryTabView(),
            MerchantTabViewModel => new MerchantTabView(),
            ObjectiveChangeScreenViewModel => new ObjectiveChangeScreenView(),
            OfferPriceViewModel => new OfferPriceView(),
            OfferStatusViewModel => new OfferStatusView(),
            QuestTabViewModel => new QuestTabView(),
            RaceSelectScreenViewModel => new RaceSelectScreenView(),
            MarketTabViewModel => new MarketTabView(),
            ResourceSetViewModel => new ResourceSetView(),
            SaveGameScreenViewModel => new SaveGameScreenView(),
            ScenarioConfigurationScreenViewModel => new ScenarioConfigurationScreenView(),
            ScenarioEventPopupViewModel => new ScenarioEventPopupView(),
            ScenarioSelectScreenViewModel => new ScenarioSelectScreenView(),
            SettingsScreenViewModel => new SettingsScreenView(),
            SpellDetailsViewModel => new SpellDetailsView(),
            SpellItemsViewModel => new SpellItemsView(),
            SpellbookTabViewModel => new SpellbookTabView(),
            StackLeaderViewModel => new StackLeaderView(),
            StackTabViewModel => new StackTabView(),
            SummonViewModel => new SummonView(),
            TextPromptViewModel => new TextPromptView(),
            ThiefActionResultScreenViewModel => new ThiefActionResultScreenView(),
            ThiefActionScreenViewModel => new ThiefActionScreenView(),
            ThiefStealScreenViewModel => new ThiefStealScreenView(),
            TrainerTabViewModel => new TrainerTabView(),
            UnitDetailsViewModel => new UnitDetailsView(),
            UnitPurchaseViewModel => new UnitPurchaseView(),
            UpdatePromptViewModel => new UpdatePromptView(),
            VictoryVideoScreenViewModel => new VictoryVideoScreenView(),
            WorldScreenViewModel world => new WorldScreenView(world.GameModel.Definitions, world.GameModel.Scenario, world.Game.DevTools.Diagnostics),
            _ => throw new NotSupportedException()
        };

        control.DataContext = data;

        return control;
    }

    public bool Match(object? data)
    {
        return data is not null && data.GetType().Name.EndsWith("ViewModel", StringComparison.Ordinal);
    }
}
