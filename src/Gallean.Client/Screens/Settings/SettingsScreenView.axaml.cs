using Avalonia;
using Avalonia.Controls;

namespace Gallean.Client;

internal sealed partial class SettingsScreenView : UserControl
{
    public SettingsScreenView()
    {
        InitializeComponent();
        PreviewArea.SizeChanged += (_, e) =>
        {
            Canvas.SetLeft(PreviewDot, (e.NewSize.Width - PreviewDot.Width) / 2);
            Canvas.SetTop(PreviewDot, (e.NewSize.Height - PreviewDot.Height) / 2);
        };
    }

    internal void MovePreview(Vector delta)
    {
        Canvas.SetLeft(PreviewDot, Math.Clamp(Canvas.GetLeft(PreviewDot) + delta.X, 0, Math.Max(0, PreviewArea.Bounds.Width - PreviewDot.Width)));
        Canvas.SetTop(PreviewDot, Math.Clamp(Canvas.GetTop(PreviewDot) + delta.Y, 0, Math.Max(0, PreviewArea.Bounds.Height - PreviewDot.Height)));
    }
}
