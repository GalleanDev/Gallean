using Avalonia;
using SkiaSharp;

namespace Gallean.Client.Tests;

public sealed class BattleRenderContentProviderTests
{
    internal static SKImage MakeGradientImage(int width, int height, SKColor top, SKColor bottom)
    {
        SKImageInfo info = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);

        using SKSurface surface = SKSurface.Create(info);
        using SKShader gradient = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, height), [top, bottom], SKShaderTileMode.Clamp);
        using SKPaint paint = new() { Shader = gradient };

        surface.Canvas.DrawRect(SKRect.Create(width, height), paint);

        SKImage snapshot = surface.Snapshot();

        return snapshot.ToRasterImage(ensurePixelData: true);
    }

    [Test]
    public void GroundTest()
    {
        using SKImage image = MakeGradientImage(288, 120, SKColors.Gray, SKColors.Gray);
        using SKImage normals = MakeGradientImage(288, 120, SKColors.Blue, SKColors.Blue);
        using SKImage depth = MakeGradientImage(288, 120, SKColors.White, SKColors.Black);
        using SKImage albedo = MakeGradientImage(288, 120, SKColors.Gray, SKColors.Gray);

        Sprite background = new(
            new AssetSpriteMetadata(1440, 600, 288, 120, -245, 0, Additive: false),
            image,
            normals,
            depth,
            albedo,
            ColorTable: null,
            Lights: []);

        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => background, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        BattleRenderState state = new(
            ModId: null,
            new AssetSpriteKey.BattleBackground(new AssetSpriteKey.BattleLocation.Terrain(WorldMapTerrain.Undead), 1) { ModId = null },
            new BattleMarkerConfiguration(0.5, 0.5),
            Units: [],
            Placeholders: [],
            HitTargets: [],
            BattleLightConfiguration.MakeMidday([]),
            FluidConfigurations: [],
            RainConfiguration: null,
            SnowConfiguration: null,
            AnimationRate.Sprites);

        BattleRenderContentProvider provider = new();
        BattleRenderContent content = provider.Get(state, assets);
        BattleGround ground = content.Ground;

        Assert.That(provider.Get(state, assets), Is.SameAs(content));
        Assert.That(provider.Get(state with { }, assets), Is.Not.SameAs(content));

        using TestAssetProvider replacement = new TestAssetProviderBuilder()
            .ResolveSprite(_ => background, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        BattleRenderContent changed = provider.Get(state, replacement);
        Assert.That(changed.Ground, Is.Not.SameAs(ground));
        replacement.SetMaxPixelScale(2);
        Assert.That(provider.Get(state, replacement).Ground, Is.Not.SameAs(changed.Ground));

        Assert.That(ground.Bounds, Is.EqualTo(new Rect(-245.0, 0.0, 1440.0, 600.0)));
        Assert.That(ground.Columns, Is.EqualTo(360));
        Assert.That(ground.Rows, Is.EqualTo(150));
        Assert.That(ground.DepthScale, Is.EqualTo(829.89).Within(0.01));
        Assert.That(ground.GetDistance(new Point(475.0, 0.0)), Is.EqualTo(826.63).Within(0.01));
        Assert.That(ground.GetDistance(new Point(475.0, 599.0)), Is.EqualTo(3.25).Within(0.01));
    }
}
