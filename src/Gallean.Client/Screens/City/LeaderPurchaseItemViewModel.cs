using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed class LeaderPurchaseItemViewModel : IDetailsSource
{
    private readonly Lazy<UnitDetailsViewModel> details;

    public LeaderPurchaseItemViewModel(
        LeaderPurchaseViewModel owner,
        UnitDefinitionId leaderId,
        ModId? modId,
        string name,
        string description,
        OfferStatusViewModel status,
        Lazy<UnitDetailsViewModel> details)
    {
        LeaderId = leaderId;
        PortraitKey = new AssetSpriteKey.UnitPortrait(leaderId) { ModId = modId };
        Name = name;
        Description = description;
        Status = status;
        this.details = details;
        PurchaseCommand = new AsyncRelayCommand(() => owner.PurchaseAsync(this), () => Status.IsAvailable);
    }

    public UnitDefinitionId LeaderId { get; }
    public AssetSpriteKey.UnitPortrait PortraitKey { get; }
    public string Name { get; }
    public string Description { get; }
    public OfferStatusViewModel Status { get; }
    public UnitDetailsViewModel Details => details.Value;

    public IAsyncRelayCommand PurchaseCommand { get; }

    object? IDetailsSource.DetailsContent => Details;
}
