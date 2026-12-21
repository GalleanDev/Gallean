using Avalonia;
using Avalonia.Controls;

namespace Gallean.Client;

internal sealed partial class WorldResourcesView : UserControl
{
    public WorldResourcesView()
    {
        InitializeComponent();
    }

    [GeneratedStyledProperty]
    public partial ResourceSetViewModel? PlayerResources { get; set; }
}
