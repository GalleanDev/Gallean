using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed partial class MarketExchangeItemViewModel : ObservableObject
{
    public MarketExchangeItemViewModel(
        MarketTabViewModel owner,
        MarketExchangeReference reference,
        OfferPriceViewModel resources,
        TextSpans stockText,
        bool isOutOfStock,
        OfferStatusViewModel status)
    {
        Reference = reference;
        Resources = resources;
        StockText = stockText;
        IsOutOfStock = isOutOfStock;
        Status = status;
        SelectCommand = new RelayCommand(() => owner.SelectExchange(this));
    }

    public MarketExchangeReference Reference { get; }
    public OfferPriceViewModel Resources { get; }
    public string ResourceName => Resources.Items[0].Resource.Name;
    public TextSpans StockText { get; }
    public bool IsOutOfStock { get; }
    public OfferStatusViewModel Status { get; }

    public IRelayCommand SelectCommand { get; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
