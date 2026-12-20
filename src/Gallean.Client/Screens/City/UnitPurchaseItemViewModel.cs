using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed class UnitPurchaseItemViewModel : IDetailsSource, IOfferItem
{
    public UnitPurchaseItemViewModel(
        UnitPurchaseViewModel owner,
        UnitDefinitionId unitDefinitionId,
        ModId? modId,
        string name,
        string description,
        OfferStatusViewModel status,
        UnitDetailsViewModel details)
    {
        UnitDefinitionId = unitDefinitionId;
        PortraitKey = new AssetSpriteKey.UnitPortrait(unitDefinitionId) { ModId = modId };
        Name = name;
        Description = description;
        Status = status;
        Details = details;
        PurchaseCommand = new AsyncRelayCommand(() => owner.PurchaseAsync(this), () => Status.IsAvailable);
    }

    public UnitDefinitionId UnitDefinitionId { get; }
    public AssetSpriteKey.UnitPortrait PortraitKey { get; }
    public string Name { get; }
    public string Description { get; }
    public OfferStatusViewModel Status { get; }
    public UnitDetailsViewModel Details { get; }

    public IAsyncRelayCommand PurchaseCommand { get; }

    string IOfferItem.Name => Name;
    string IOfferItem.Description => Description;
    OfferStatusViewModel IOfferItem.Status => Status;
    AssetSpriteKey IOfferItem.PortraitKey => PortraitKey;
    IAsyncRelayCommand IOfferItem.PurchaseCommand => PurchaseCommand;

    object? IDetailsSource.DetailsContent => Details;
}
