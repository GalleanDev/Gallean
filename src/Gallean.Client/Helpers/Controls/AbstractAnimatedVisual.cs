using Avalonia;
using Avalonia.Controls;
using Avalonia.Rendering.Composition;
using Avalonia.Rendering.Composition.Transport;

namespace Gallean.Client;

internal abstract class AbstractAnimatedVisual : Control
{
    private Action<TimeSpan>? frameCallback;
    private bool frameRequested;
    private bool running;

    // Only procedural effects follow presentation. Sprite and simulation clocks
    // are independent, and background windows retain their original cadence.
    protected bool UseDisplayRate => OperatingSystem.IsMacOS() && IsEffectivelyVisible &&
        TopLevel.GetTopLevel(this) is Window { IsActive: true, WindowState: not WindowState.Minimized };

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        running = true;
        StartFramesAsync().FileAndForget();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        running = false;
    }

    internal virtual bool NeedsAnimationFrame => true;

    protected abstract void OnFrame(TimeSpan frameTime);

    protected void StopFrames()
    {
        running = false;
    }

    private async Task StartFramesAsync()
    {
        CompositionVisual? visual = ElementComposition.GetElementVisual(this);

        if (visual is not null)
        {
            CompositionBatch batch = visual.Compositor.RequestCompositionBatchCommitAsync();

            await batch.Rendered;
        }

        if (running)
        {
            RequestFrame();
        }
    }

    protected void RequestFrame()
    {
        if (running && !frameRequested && NeedsAnimationFrame && TopLevel.GetTopLevel(this) is { } topLevel)
        {
            frameRequested = true;
            topLevel.RequestAnimationFrame(frameCallback ??= OnAnimationFrame);
        }
    }

    private void OnAnimationFrame(TimeSpan frameTime)
    {
        frameRequested = false;

        if (running)
        {
            try
            {
                OnFrame(frameTime);
            }
            finally
            {
                if (running)
                {
                    RequestFrame();
                }
            }
        }
    }
}
