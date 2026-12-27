using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;
using static Gallean.Client.BattleRenderState;

namespace Gallean.Client;

internal sealed class BattleTextureUploadOperation(Rect bounds, BattleRenderState state, IAssetProvider assets) : ICustomDrawOperation
{
    private bool uploaded;

    public Rect Bounds => bounds;

    public bool HitTest(Point point)
    {
        return false;
    }

    public bool Equals(ICustomDrawOperation? other)
    {
        return ReferenceEquals(this, other);
    }

    public void Dispose()
    {
    }

    public void Render(ImmediateDrawingContext context)
    {
        if (!uploaded)
        {
            uploaded = true;

            using ISkiaSharpApiLease lease = context.GetSkiaApiLease();

            GRRecordingContext? recordingContext = lease.SkCanvas.Context;

            if (recordingContext is not null)
            {
                SKImageInfo info = new(1, 1, SKImageInfo.PlatformColorType, SKAlphaType.Premul);

                using SKSurface? surface = SKSurface.Create(recordingContext, true, info);

                if (surface is not null)
                {
                    UploadTextures(surface);
                }
            }
        }
    }

    private void UploadTextures(SKSurface surface)
    {
        using AssetCache<Sprite>.Lease background = assets.GetRequiredSprite(state.Background);

        UploadSprite(surface, background);

        foreach (Unit unit in state.Units)
        {
            UploadAnimation(surface, new AssetAnimationKey.BattleUnitShadow(unit.DefinitionId, AssetAnimationKey.BattleUnitPose.Idle, unit.Facing) { ModId = state.ModId });
            UploadAnimation(surface, new AssetAnimationKey.BattleUnit(unit.DefinitionId, AssetAnimationKey.BattleUnitPose.Idle, unit.Facing) { ModId = state.ModId });

            if (unit.Auras.Idle is not null)
            {
                UploadAnimation(surface, unit.Auras.Idle);
            }
        }
    }

    private void UploadAnimation(SKSurface surface, AssetAnimationKey key)
    {
        using AssetCache<Animation>.Lease lease = assets.GetRequiredAnimation(key);

        Animation animation = lease;

        for (int index = 0; index < animation.Metadata.FrameCount; index++)
        {
            UploadSprite(surface, animation[index]);
        }
    }

    private static void UploadSprite(SKSurface surface, Sprite sprite)
    {
        UploadImage(surface, sprite.Image);
        UploadImage(surface, sprite.Normal);
        UploadImage(surface, sprite.Depth);
        UploadImage(surface, sprite.Albedo);
        UploadImage(surface, sprite.ColorTable);
    }

    private static void UploadImage(SKSurface surface, SKImage? image)
    {
        if (image is not null)
        {
            surface.Canvas.DrawImage(image, SKRect.Create(1, 1), RenderSamplingOptions.Linear);
            surface.Flush();
        }
    }
}
