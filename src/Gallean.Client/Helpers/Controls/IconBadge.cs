using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Gallean.Client;

internal sealed partial class IconBadge : TemplatedControl
{
    [GeneratedStyledProperty]
    public partial IconMoniker Icon { get; set; }

    [GeneratedStyledProperty(DefaultValue = 14.0)]
    public partial double IconSize { get; set; }

    [GeneratedStyledProperty]
    public partial Color Color { get; set; }
}
