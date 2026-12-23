using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed partial class MarketResourceItemViewModel : ObservableObject
{
    public MarketResourceItemViewModel(MarketTabViewModel owner, ResourceSetItemViewModel resource)
    {
        Resource = resource;
        SelectCommand = new RelayCommand(() => owner.SelectResource(this));
    }

    public ResourceSetItemViewModel Resource { get; }

    public IRelayCommand SelectCommand { get; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
