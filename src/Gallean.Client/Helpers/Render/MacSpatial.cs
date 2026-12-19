using System.Runtime.InteropServices;
using Avalonia.Metal;
using Avalonia.Skia;
using Microsoft.Win32.SafeHandles;
using SkiaSharp;

namespace Gallean.Client;

// Reuse the two GPU textures on the render thread. Only the scene passes
// through the scaler. Avalonia composites the HUD and cursor afterwards.
internal sealed partial class MacSpatial : IDisposable
{
    private const string Library = "libGalleanFX.dylib";
    private static readonly bool enabled = OperatingSystem.IsMacOSVersionAtLeast(14) &&
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64 &&
        File.Exists(Path.Combine(AppContext.BaseDirectory, Library));

    [ThreadStatic]
    private static MacSpatial? current;

    [ThreadStatic]
    private static bool unavailable;

    private readonly GRContext gpu;
    private readonly ScalerHandle scaler;
    private readonly SKSurface? target;
    private readonly SKImage? result;
    private SKRectI bounds;

    private MacSpatial(GRContext gpu, nint queue, SKRectI output)
    {
        this.gpu = gpu;
        bounds = output;
        int width = (int)Math.Ceiling(output.Width * 0.75);
        int height = (int)Math.Ceiling(output.Height * 0.75);

        scaler = new ScalerHandle(Create(queue, width, height, output.Width, output.Height, out nint input, out nint scaled));
        if (scaler.IsInvalid)
        {
            return;
        }

        using GRBackendTexture source = new(width, height, false, new GRMtlTextureInfo(input));
        using GRBackendTexture destination = new(output.Width, output.Height, false, new GRMtlTextureInfo(scaled));
        target = SKSurface.Create(gpu, source, GRSurfaceOrigin.TopLeft, 0, SKColorType.Bgra8888);
        result = SKImage.FromTexture(gpu, destination, GRSurfaceOrigin.TopLeft, SKColorType.Bgra8888, SKAlphaType.Opaque);
    }

    public SKCanvas Canvas => target!.Canvas;

    internal static bool CanScale(float scale, SKRectI clip, SKRect scene)
    {
        // Partial damage, transitions and smaller surfaces use the normal Skia path.
        return scale == 0.75f && clip.Width >= 800 && clip.Height >= 450 &&
            Math.Abs(clip.Left - scene.Left) <= 2 && Math.Abs(clip.Top - scene.Top) <= 2 &&
            Math.Abs(clip.Right - scene.Right) <= 2 && Math.Abs(clip.Bottom - scene.Bottom) <= 2;
    }

    public static MacSpatial? Begin(ISkiaSharpApiLease lease, float scale, SKRect scene)
    {
        if (!enabled)
        {
            return null;
        }

        if (unavailable || scale != 0.75f)
        {
            current?.Dispose();
            current = null;
            return null;
        }

        SKCanvas canvas = lease.SkCanvas;
        SKRectI clip = canvas.DeviceClipBounds;
        if (!CanScale(scale, clip, scene) || lease.GrContext is not { } context)
        {
            return null;
        }

        if (current is null || !ReferenceEquals(current.gpu, context) ||
            current.bounds.Width != clip.Width || current.bounds.Height != clip.Height)
        {
            current?.Dispose();
            current = null;
            nint queue;
            using (var api = lease.TryLeasePlatformGraphicsApi())
            {
                if (api?.Context is not IMetalDevice metal || metal.CommandQueue == 0)
                {
                    return null;
                }

                queue = metal.CommandQueue;
            }

            try
            {
                current = new MacSpatial(context, queue, clip);
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or NotSupportedException)
            {
                unavailable = true;
                return null;
            }

            if (current.target is null || current.result is null)
            {
                current.Dispose();
                current = null;
                unavailable = true;
                return null;
            }
        }

        current.bounds = clip;
        float sx = (float)current.target!.Canvas.DeviceClipBounds.Width / clip.Width;
        float sy = (float)current.target.Canvas.DeviceClipBounds.Height / clip.Height;
        SKMatrix matrix = SKMatrix.CreateScaleTranslation(sx, sy, -clip.Left * sx, -clip.Top * sy);
        current.Canvas.Clear(SKColors.Black);
        current.Canvas.SetMatrix(SKMatrix.Concat(matrix, canvas.TotalMatrix));
        return current;
    }

    public void Present(SKCanvas destination)
    {
        gpu.Flush(target!);
        gpu.Submit(false);
        destination.Save();
        destination.ResetMatrix();

        if (Run(scaler) != 0)
        {
            destination.DrawImage(result!, bounds.Left, bounds.Top, RenderSamplingOptions.Nearest);
        }
        else
        {
            unavailable = true;
            using SKImage fallback = target!.Snapshot();
            destination.DrawImage(fallback, bounds, RenderSamplingOptions.Linear);
        }

        destination.Restore();
    }

    public void Dispose()
    {
        target?.Dispose();
        result?.Dispose();
        scaler.Dispose();
    }

    private sealed class ScalerHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public ScalerHandle(nint value) : base(true) => SetHandle(value);

        protected override bool ReleaseHandle()
        {
            Free(handle);
            return true;
        }
    }

    [LibraryImport(Library, EntryPoint = "gallean_fx_create")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static partial nint Create(nint queue, int width, int height, int outputWidth, int outputHeight, out nint input, out nint output);

    [LibraryImport(Library, EntryPoint = "gallean_fx_run")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static partial int Run(ScalerHandle state);

    [LibraryImport(Library, EntryPoint = "gallean_fx_free")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static partial void Free(nint state);
}
