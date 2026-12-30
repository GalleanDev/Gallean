using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

/// <summary>
/// A purchasable offer entry shown by <see cref="PurchaseWheel"/>.
/// </summary>
internal interface IOfferItem
{
    string Name { get; }

    string Description { get; }

    OfferStatusViewModel Status { get; }

    AssetSpriteKey PortraitKey { get; }

    IAsyncRelayCommand PurchaseCommand { get; }
}
