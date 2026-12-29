using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class MarketTabViewModel
    : ManagementTabViewModel
{
    private readonly WorldSiteId siteId;
    private readonly WorldStackId stackId;
    private WorldResourceType? selectedResource;
    private MarketExchangeReference? selectedExchange;

    public MarketTabViewModel(GameModel gameModel, GameViewModel gameViewModel, ManagementScreenViewModel screen, WorldSiteId siteId, WorldStackId stackId)
        : base(gameModel, gameViewModel)
    {
        Screen = screen;
        this.siteId = siteId;
        this.stackId = stackId;

        RefreshView();

        RegisterSnapshotGatedCommands(ExchangeCommand);
    }

    public ManagementScreenViewModel Screen { get; }
    public override string TabHeader => Tr("Resource market");
    public override ResourceSetProjection ResourceProjection => ResourceSetProjection.All;
    public override AssetSpriteKey.SiteImage SiteImageKey => new(AssetAnimationKey.SiteType.Merchant) { ModId = GameModel.ModId };

    public string OfferHint => Tr("Select an exchange to trade resources.");
    public bool IsOfferHintVisible => Offer is null && Exchanges.Count > 0;

    [ObservableProperty]
    public partial string SiteTitle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string SiteGreeting { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<MarketResourceItemViewModel> Resources { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOfferHintVisible))]
    public partial IReadOnlyList<MarketExchangeItemViewModel> Exchanges { get; private set; } = [];

    [ObservableProperty]
    public partial string ExchangesHint { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOfferHintVisible))]
    public partial MarketOfferViewModel? Offer { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DecreaseCountCommand))]
    public partial string CountText { get; set; } = "1";

    private int Count => int.TryParse(CountText, out int count) ? count : 0;

    public void SelectResource(MarketResourceItemViewModel resource)
    {
        if (IsBusy)
        {
            return;
        }

        if (selectedResource != resource.Resource.Type)
        {
            selectedResource = resource.Resource.Type;
            selectedExchange = null;
            CountText = "1";

            RefreshView();
        }
    }

    public void SelectExchange(MarketExchangeItemViewModel exchange)
    {
        if (IsBusy)
        {
            return;
        }

        if (selectedExchange == exchange.Reference)
        {
            selectedExchange = null;
        }
        else
        {
            selectedExchange = exchange.Reference;
        }

        CountText = "1";

        RefreshView();
    }

    [RelayCommand(CanExecute = nameof(CanDecreaseCount))]
    private void DecreaseCount()
    {
        CountText = (Count - 1).ToString();
    }

    private bool CanDecreaseCount()
    {
        return Count > 1;
    }

    [RelayCommand]
    private void IncreaseCount()
    {
        CountText = (Count + 1).ToString();
    }

    [RelayCommand(CanExecute = nameof(CanExchange))]
    private async Task ExchangeAsync()
    {
        if (selectedExchange is { } reference)
        {
            WorldExchangeResourcesCommand command = new(stackId, siteId, reference.PlayerResource, reference.MarketResource, Count);

            if (await TryDispatchWorldActionAsync(command))
            {
                Game.PlaySound(new AssetSoundKey.SitePurchase { ModId = GameModel.ModId });
            }

            RefreshView();
        }
    }

    private bool CanExchange()
    {
        if (IsBusy)
        {
            return false;
        }

        return Offer is { Status.IsAvailable: true };
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        RefreshView();
    }

    partial void OnCountTextChanged(string value)
    {
        Offer = BuildOffer();

        ExchangeCommand.NotifyCanExecuteChanged();
    }

    private void RefreshView()
    {
        if (WorldState.Sites.GetValueOrDefault(siteId) is not WorldMarketSite site)
        {
            Screen.Close();
            return;
        }

        if (!WorldState.Stacks.TryGetValue(stackId, out WorldStack? stack) ||
            stack.OwnerId != ViewPlayerId ||
            !site.IsEntranceAt(stack.Position))
        {
            Screen.Close();
            return;
        }

        WorldGetMarketInfoCommand.Result info;

        if (site.SabotageTurns > 0)
        {
            info = new WorldGetMarketInfoCommand.Result([]);
            ExchangesHint = WorldCommandErrorFormatter.Format(WorldCommandError.MarketSabotaged);
        }
        else
        {
            info = ResolveMarketInfo(1);
            ExchangesHint = Tr("The market offers no exchanges.");
        }

        if (selectedExchange is { } reference && FindExchange(info, reference) is null)
        {
            selectedExchange = null;
        }

        IReadOnlyList<WorldResourceType> playerResources = GetPlayerResources(info);

        if (playerResources.Count == 0)
        {
            selectedResource = null;
        }
        else if (selectedResource is null || !playerResources.Contains(selectedResource.Value))
        {
            selectedResource = playerResources[0];
        }

        SiteTitle = GameModel.Texts.GetScenarioText(site.TitleTextId);
        SiteGreeting = GameModel.Texts.GetScenarioText(site.GreetingTextId);

        Resources = BuildResources(playerResources);
        Exchanges = BuildExchanges(site, info);
        Offer = BuildOffer();

        ExchangeCommand.NotifyCanExecuteChanged();
    }

    private WorldGetMarketInfoCommand.Result ResolveMarketInfo(int count)
    {
        ICommandResult<WorldCommandError, WorldEvent, WorldGetMarketInfoCommand.Result> commandResult =
            GameModel.World.DryRunCommand(new WorldGetMarketInfoCommand(stackId, siteId, count));

        if (commandResult.Failed)
        {
            return new WorldGetMarketInfoCommand.Result([]);
        }
        else
        {
            return commandResult.Data;
        }
    }

    private static IReadOnlyList<WorldResourceType> GetPlayerResources(WorldGetMarketInfoCommand.Result info)
    {
        List<WorldResourceType> result = [];

        foreach (WorldGetMarketInfoCommand.Exchange exchange in info.Exchanges)
        {
            if (!result.Contains(exchange.PlayerResource))
            {
                result.Add(exchange.PlayerResource);
            }
        }

        return result;
    }

    private static WorldGetMarketInfoCommand.Exchange? FindExchange(
        WorldGetMarketInfoCommand.Result info,
        MarketExchangeReference reference)
    {
        foreach (WorldGetMarketInfoCommand.Exchange exchange in info.Exchanges)
        {
            if (exchange.PlayerResource == reference.PlayerResource && exchange.MarketResource == reference.MarketResource)
            {
                return exchange;
            }
        }

        return null;
    }

    private static string? FormatUnavailability(WorldGetMarketInfoCommand.Exchange exchange)
    {
        if (exchange.Error is { } error)
        {
            return WorldCommandErrorFormatter.Format(error);
        }
        else
        {
            return null;
        }
    }

    private static TextSpans FormatStock(WorldMarketSite site, WorldResourceType type)
    {
        if (site.InfiniteResources.Contains(type))
        {
            return TrSpans("In stock: unlimited");
        }
        else
        {
            return TrSpans("In stock: {0:*}", GetAmount(site.Resources, type));
        }
    }

    private static int GetAmount(WorldResourceSet resources, WorldResourceType type)
    {
        return type switch
        {
            WorldResourceType.Gold => resources.Gold,
            WorldResourceType.LifeMana => resources.LifeMana,
            WorldResourceType.DeathMana => resources.DeathMana,
            WorldResourceType.RuneMana => resources.RuneMana,
            WorldResourceType.InfernalMana => resources.InfernalMana,
            WorldResourceType.GroveMana => resources.GroveMana
        };
    }

    private IReadOnlyList<MarketResourceItemViewModel> BuildResources(IReadOnlyList<WorldResourceType> playerResources)
    {
        WorldResourceSet resources = WorldState.Players[ViewPlayerId].Resources;
        List<MarketResourceItemViewModel> result = [];

        foreach (WorldResourceType type in playerResources)
        {
            int amount = GetAmount(resources, type);

            MarketResourceItemViewModel item = new(this, new ResourceSetItemViewModel(type, amount, amount))
            {
                IsSelected = selectedResource == type
            };

            result.Add(item);
        }

        return result;
    }

    private IReadOnlyList<MarketExchangeItemViewModel> BuildExchanges(WorldMarketSite site, WorldGetMarketInfoCommand.Result info)
    {
        WorldResourceSet resources = WorldState.Players[ViewPlayerId].Resources;
        List<MarketExchangeItemViewModel> result = [];

        foreach (WorldGetMarketInfoCommand.Exchange exchange in info.Exchanges)
        {
            if (exchange.PlayerResource == selectedResource)
            {
                MarketExchangeReference reference = new(exchange.PlayerResource, exchange.MarketResource);
                string? unavailableReason;

                if (exchange.Error is { } error && error != WorldCommandError.InsufficientResources)
                {
                    unavailableReason = WorldCommandErrorFormatter.Format(error);
                }
                else
                {
                    unavailableReason = null;
                }

                MarketExchangeItemViewModel item = new(
                    this,
                    reference,
                    new OfferPriceViewModel(exchange.Resources),
                    FormatStock(site, exchange.MarketResource),
                    exchange.Error == WorldCommandError.MarketInsufficientResources,
                    new OfferStatusViewModel(new OfferPriceViewModel(exchange.Cost, resources), unavailableReason))
                {
                    IsSelected = selectedExchange == reference
                };

                result.Add(item);
            }
        }

        return result;
    }

    private MarketOfferViewModel? BuildOffer()
    {
        if (selectedExchange is not { } reference)
        {
            return null;
        }

        WorldGetMarketInfoCommand.Result info = ResolveMarketInfo(Count);
        WorldGetMarketInfoCommand.Exchange? exchange = FindExchange(info, reference);

        if (exchange is null)
        {
            return null;
        }

        WorldResourceSet playerResources = WorldState.Players[ViewPlayerId].Resources;
        OfferPriceViewModel cost = new(exchange.Cost, playerResources);
        OfferStatusViewModel status = new(cost, FormatUnavailability(exchange));

        return new MarketOfferViewModel(new OfferPriceViewModel(exchange.Resources), status);
    }
}
