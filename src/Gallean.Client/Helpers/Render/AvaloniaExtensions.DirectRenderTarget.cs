using Avalonia.Platform;
using Avalonia.Rendering.Composition;

namespace Gallean.Client;

internal static partial class AvaloniaExtensions
{
    private sealed class DirectRenderTarget(IRenderTarget inner) : IRenderTarget
    {
        public RenderTargetProperties Properties => new()
        {
            IsSuitableForDirectRendering = true,
            RetainsPreviousFrameContents = !OperatingSystem.IsMacOS()
        };

        public PlatformRenderTargetState PlatformRenderTargetState => inner.PlatformRenderTargetState;

        public IDrawingContextImpl CreateDrawingContext(IRenderTarget.RenderTargetSceneInfo sceneInfo, out RenderTargetDrawingContextProperties properties)
        {
            IDrawingContextImpl context = inner.CreateDrawingContext(sceneInfo, out properties);

            // A Metal drawable may be a different buffer each frame. Direct rendering
            // bypasses the intermediate layer, but still needs a full redraw and Clear.
            if (OperatingSystem.IsMacOS())
            {
                properties = properties with { PreviousFrameIsRetained = false };
                return context;
            }

            if (sceneInfo.TransparencyLevel == CompositionTransparencyLevel.None && context is IDrawingContextImplWithEffects effects)
            {
                return new DirectRenderDrawingContext(effects);
            }
            else
            {
                return context;
            }
        }

        public void Dispose() => inner.Dispose();
    }
}
