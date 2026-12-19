using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed class UnitPurchaseItemViewModel : IDetailsSource
{
    private readonly Lazy<UnitDetailsViewModel> details;

    public UnitPurchaseItemViewModel(
        UnitPurchaseViewModel owner,
        UnitDefinitionId unitDefinitionId,
        ModId? modId,
        string name,
        string description,
        OfferStatusViewModel status,
        Lazy<UnitDetailsViewModel> details)
    {
        UnitDefinitionId = unitDefinitionId;
        PortraitKey = new AssetSpriteKey.UnitPortrait(unitDefinitionId) { ModId = modId };
        Name = name;
        Description = description;
        Status = status;
        this.details = details;
        PurchaseCommand = new AsyncRelayCommand(() => owner.PurchaseAsync(this), () => Status.IsAvailable);
    }

    public UnitDefinitionId UnitDefinitionId { get; }
    public AssetSpriteKey.UnitPortrait PortraitKey { get; }
    public string Name { get; }
    public string Description { get; }
    public OfferStatusViewModel Status { get; }
    public UnitDetailsViewModel Details => details.Value;

    public IAsyncRelayCommand PurchaseCommand { get; }

    object? IDetailsSource.DetailsContent => Details;
}
