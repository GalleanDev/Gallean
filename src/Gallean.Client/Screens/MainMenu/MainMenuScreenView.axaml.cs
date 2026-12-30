using Avalonia.Controls;

namespace Gallean.Client;

internal sealed partial class MainMenuScreenView : UserControl
{
    public MainMenuScreenView()
    {
        InitializeComponent();

        // Show the last-save tooltip when the Continue button gains keyboard focus
        // (gamepad D-pad / analog stick navigation). ToolTipService handles pointer
        // hover on its own; this covers the focus-only case.
        Continue.GotFocus  += (_, _) => ToolTip.SetIsOpen(Continue, true);
        Continue.LostFocus += (_, _) => ToolTip.SetIsOpen(Continue, false);
    }
}
