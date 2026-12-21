using Avalonia;
using Avalonia.Headless.NUnit;
using SkiaSharp;

namespace Gallean.Client.Tests;

[NonParallelizable]
public sealed class AnimationVisualTests
{
    [AvaloniaTest]
    public void StaticLayerAndSourceChangesTest()
    {
        AssetAnimationKey.Cursor still = new(AssetAnimationKey.CursorType.Default) { ModId = null };
        AssetAnimationKey.Cursor loop = new(AssetAnimationKey.CursorType.Wait) { ModId = null };
        using TestAssetProvider assets = CreateAssets(still, loop);
        using TestAssetProvider replacement = CreateAssets(loop, still);
        AnimationVisual visual = new() { AnimationKey = still };

        Assert.That(visual.AdvanceFrame(TimeSpan.FromSeconds(1)), Is.False);
        AssetScope.SetAssets(visual, assets);
        Assert.That(visual.NeedsAnimationFrame, Is.False);
        Assert.That(visual.AdvanceFrame(TimeSpan.FromSeconds(2)), Is.False);

        visual.AnimationKey = loop;
        Assert.That(visual.NeedsAnimationFrame, Is.True);
        Assert.That(visual.AdvanceFrame(TimeSpan.FromSeconds(2)), Is.False);
        Assert.That(visual.AdvanceFrame(TimeSpan.FromSeconds(2.1)), Is.True);

        visual.Measure(new Size(100, 100));
        Assert.That(visual.IsMeasureValid, Is.True);
        AssetScope.SetAssets(visual, replacement);
        Assert.That(visual.NeedsAnimationFrame, Is.False);
        Assert.That(visual.IsMeasureValid, Is.False);
        Assert.That(visual.AdvanceFrame(TimeSpan.FromSeconds(3)), Is.False);

        visual.AnimationKey = still;
        Assert.That(visual.NeedsAnimationFrame, Is.True);
        Assert.That(visual.AdvanceFrame(TimeSpan.FromSeconds(4)), Is.True);
        visual.AnimationKey = null;
        Assert.That(visual.NeedsAnimationFrame, Is.False);
        Assert.That(visual.AdvanceFrame(TimeSpan.FromSeconds(5)), Is.False);
    }

    private static TestAssetProvider CreateAssets(AssetAnimationKey still, AssetAnimationKey loop)
    {
        TestAssetProviderBuilder builder = new();
        Sprite a = builder.CreateSprite(SKColors.Red, 1, 1);
        Sprite b = builder.CreateSprite(SKColors.Blue, 1, 1);
        Animation single = builder.CreateAnimation(new AssetAnimationMetadata(1, 1, 1, 0, 0, null, null), [a]);
        Animation animated = builder.CreateAnimation(new AssetAnimationMetadata(2, 1, 1, 0, 0, null, null), [a, b]);

        return builder
            .ResolveSprite(_ => null, 1024)
            .ResolveAnimation(key => key == still ? single : key == loop ? animated : null, 1024)
            .ResolveSound(_ => null, 1024)
            .Build();
    }
}
