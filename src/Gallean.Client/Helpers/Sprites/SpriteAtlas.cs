using System.Buffers;
using Avalonia;
using Avalonia.Skia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed class SpriteAtlas(
    SpriteAtlasSource source,
    AtlasTexture texture,
    SKRect[] sources,
    SKRotationScaleMatrix[] transforms,
    SKRect[] bounds,
    IReadOnlyList<SpriteAtlasSource.AnimatedCommand> animatedCommands)
{
    public SpriteAtlasSource Source { get; } = source;

    public int SpriteCount => sources.Length;

    public void UpdateAnimations(int frameIndex, Rect visible)
    {
        SKRect visibleRect = visible.ToSKRect();

        foreach (SpriteAtlasSource.AnimatedCommand command in animatedCommands)
        {
            if (visibleRect.IntersectsWith(command.Bounds))
            {
                int loopedIndex = frameIndex % command.Frames.Count;
                Sprite frame = command.Frames[loopedIndex];
                SKRect frameSource = command.Sources[loopedIndex];
                sources[command.CommandIndex] = frameSource;
                transforms[command.CommandIndex] = SpriteAtlasSource.CreateAnchoredTransform(frameSource, command.Metadata, frame, command.Anchor);
            }
        }
    }

    public void Draw(SKCanvas canvas, SKPaint paint, Rect visible, SKColor[]? tints = null)
    {
        if (sources.Length <= 0)
        {
            return;
        }

        SKRect visibleRect = visible.ToSKRect();

        canvas.DrawAtlas(
            texture.Image,
            sources,
            transforms,
            tints,
            SKBlendMode.Modulate,
            RenderSamplingOptions.Linear,
            visibleRect,
            paint);
    }

    public void DrawRange(SKCanvas canvas, SKPaint paint, Rect visible, int spriteStart, int spriteCount)
    {
        if (spriteCount <= 0)
        {
            return;
        }

        int spriteEnd = spriteStart + spriteCount;
        SKRect cullRect = visible.ToSKRect();

        while (spriteStart < spriteEnd && !cullRect.IntersectsWith(bounds[spriteStart]))
        {
            spriteStart++;
        }

        if (spriteStart == spriteEnd)
        {
            return;
        }

        while (spriteEnd > spriteStart + 1 && !cullRect.IntersectsWith(bounds[spriteEnd - 1]))
        {
            spriteEnd--;
        }

        int rangeCount = spriteEnd - spriteStart;
        int index = spriteStart + 1;

        while (index < spriteEnd - 1 && cullRect.IntersectsWith(bounds[index]))
        {
            index++;
        }

        if (index >= spriteEnd - 1)
        {
            SkiaApi.DrawAtlas(
                canvas,
                texture.Image,
                transforms.AsSpan(spriteStart, rangeCount),
                sources.AsSpan(spriteStart, rangeCount),
                SKBlendMode.Modulate,
                RenderSamplingOptions.Linear,
                cullRect,
                paint);

            return;
        }

        // Reserve at most 16 KiB across both arrays for ordinary batches.
        // On larger, potentially sparse ranges, retain exact sizing.
        int capacity = rangeCount;
        if (rangeCount > 512)
        {
            capacity = index - spriteStart;
            for (int i = index + 1; i < spriteEnd; i++)
            {
                if (cullRect.IntersectsWith(bounds[i]))
                {
                    capacity++;
                }
            }
        }

        SKRect[] visibleSources = ArrayPool<SKRect>.Shared.Rent(capacity);
        SKRotationScaleMatrix[] visibleTransforms = ArrayPool<SKRotationScaleMatrix>.Shared.Rent(capacity);

        try
        {
            int visibleCount = 0;

            for (index = spriteStart; index < spriteEnd; index++)
            {
                if (cullRect.IntersectsWith(bounds[index]))
                {
                    visibleSources[visibleCount] = sources[index];
                    visibleTransforms[visibleCount] = transforms[index];
                    visibleCount++;
                }
            }

            SkiaApi.DrawAtlas(
                canvas,
                texture.Image,
                visibleTransforms.AsSpan(0, visibleCount),
                visibleSources.AsSpan(0, visibleCount),
                SKBlendMode.Modulate,
                RenderSamplingOptions.Linear,
                cullRect,
                paint);
        }
        finally
        {
            ArrayPool<SKRect>.Shared.Return(visibleSources);
            ArrayPool<SKRotationScaleMatrix>.Shared.Return(visibleTransforms);
        }
    }
}
