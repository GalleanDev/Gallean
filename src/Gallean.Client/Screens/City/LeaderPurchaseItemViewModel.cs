using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed class LeaderPurchaseItemViewModel : IDetailsSource, IOfferItem
{
    public LeaderPurchaseItemViewModel(
        LeaderPurchaseViewModel owner,
        UnitDefinitionId leaderId,
        ModId? modId,
        string name,
        string description,
        OfferStatusViewModel status,
        UnitDetailsViewModel details)
    {
        LeaderId = leaderId;
        PortraitKey = new AssetSpriteKey.UnitPortrait(leaderId) { ModId = modId };
        Name = name;
        Description = description;
        Status = status;
        Details = details;
        PurchaseCommand = new AsyncRelayCommand(() =>
        {
            owner.ConfirmPurchase(this);

            return Task.CompletedTask;
        }, () => Status.IsAvailable);
    }

    public UnitDefinitionId LeaderId { get; }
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
