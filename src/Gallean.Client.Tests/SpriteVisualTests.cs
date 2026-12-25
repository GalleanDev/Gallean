using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Gallean.Common;
using SkiaSharp;

namespace Gallean.Client.Tests;

[NonParallelizable]
public sealed class SpriteVisualTests
{
    [AvaloniaTest]
    public void MissingAssetScopeTest()
    {
        SpriteVisual sprite = new();

        Assert.DoesNotThrow(() => sprite.SpriteKey = new AssetSpriteKey.Tree(WorldMapTerrain.Neutral, 0) { ModId = null });
    }

    [AvaloniaTest]
    public void RemovedFromAssetScopeTest()
    {
        SpriteVisual sprite = new()
        {
            SpriteKey = new AssetSpriteKey.Tree(WorldMapTerrain.Neutral, 0) { ModId = null }
        };

        Panel panel = new();
        AssetScope.SetAssets(panel, NullAssetProvider.Instance);
        panel.Children.Add(sprite);

        Assert.DoesNotThrow(() => panel.Children.Clear());
    }

    [AvaloniaTest]
    public void DetachedDrawTest()
    {
        TestAssetProviderBuilder builder = new();
        Sprite sprite = builder.CreateSprite(SKColors.Red, 10, 10);

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => sprite, cacheSizeLimit: 0)
            .ResolveAnimation(_ => null, cacheSizeLimit: 0)
            .ResolveSound(_ => null, cacheSizeLimit: 0)
            .Build();

        AssetSpriteKey key = new AssetSpriteKey.Tree(WorldMapTerrain.Neutral, 0) { ModId = null };
        SpriteVisual visual = new() { SpriteKey = key, Width = 10.0, Height = 10.0 };
        Window window = new() { Content = visual };

        AssetScope.SetAssets(window, assets);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        visual.InvalidateVisual();
        Dispatcher.UIThread.RunJobs();
        window.Content = null;

        Assert.That(assets.OptionalAssets, Is.EqualTo([key, key, key]));

        AvaloniaHeadlessPlatform.ForceRenderTimerTick();

        Assert.That(assets.OptionalAssets, Is.EqualTo([key, key, key, key]));

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }
}
