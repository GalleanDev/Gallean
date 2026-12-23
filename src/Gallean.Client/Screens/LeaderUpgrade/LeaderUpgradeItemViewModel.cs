using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed partial class LeaderUpgradeItemViewModel : ObservableObject
{
    public LeaderUpgradeItemViewModel(
        LeaderUpgradeViewModel owner,
        UnitModifierDefinitionId modifierId,
        IconMoniker icon,
        AssetIconKey iconKey,
        TextSpans name,
        TextSpans description,
        bool isRecommended,
        string? unavailableReason)
    {
        ModifierId = modifierId;
        Icon = icon;
        IconKey = iconKey;
        Name = name;
        Description = description;
        IsRecommended = isRecommended;
        Status = new OfferStatusViewModel(unavailableReason);
        SelectCommand = new RelayCommand(() => owner.SelectUpgrade(this), () => Status.IsAvailable);
    }

    public UnitModifierDefinitionId ModifierId { get; }
    public IconMoniker Icon { get; }
    public AssetIconKey IconKey { get; }
    public TextSpans Name { get; }
    public TextSpans Description { get; }
    public bool IsRecommended { get; }
    public OfferStatusViewModel Status { get; }

    public IRelayCommand SelectCommand { get; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
