using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Gallean.Client;

internal sealed partial class ResourceSetView : UserControl
{
    private const double IconScale = 1.3;

    public ResourceSetView()
    {
        AvaloniaXamlLoader.Load(this);
        UpdateIconLayout();
    }

    [GeneratedDirectProperty]
    public partial double IconSize { get; private set; }

    [GeneratedDirectProperty]
    public partial Thickness IconMargin { get; private set; }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == FontSizeProperty)
        {
            UpdateIconLayout();
        }
    }

    private void UpdateIconLayout()
    {
        IconSize = Math.Round(FontSize * IconScale);
        IconMargin = new Thickness(0, -IconSize / 2.0);
    }
}
