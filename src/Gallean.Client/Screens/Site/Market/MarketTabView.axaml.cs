using Avalonia.Controls;

namespace Gallean.Client;

internal sealed partial class MarketTabView : UserControl
{
    public MarketTabView()
    {
        InitializeComponent();

        DragDropBehavior.Attach(this);
    }
}
