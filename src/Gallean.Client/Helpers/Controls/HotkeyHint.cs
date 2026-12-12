using Avalonia;
using Avalonia.Controls;

namespace Gallean.Client;

internal sealed partial class HotkeyHint : ContentControl
{
    [GeneratedStyledProperty(DefaultValue = "")]
    public partial string Text { get; set; }
}
