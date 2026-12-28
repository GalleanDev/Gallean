using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Gallean.Client;

internal sealed partial class ModAssetsPromptView : UserControl
{
    public ModAssetsPromptView()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
