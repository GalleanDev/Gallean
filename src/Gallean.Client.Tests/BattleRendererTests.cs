using Avalonia;
using Gallean.Configuration;
using SkiaSharp;

namespace Gallean.Client.Tests;

public sealed class BattleRendererTests
{
    private static SKImage MakeImage(int width, int height, SKColor color)
    {
        SKImageInfo info = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);

        using SKSurface surface = SKSurface.Create(info);

        surface.Canvas.Clear(color);

        SKImage snapshot = surface.Snapshot();

        return snapshot.ToRasterImage(ensurePixelData: true);
    }

    private static int CountPixels(SKPixmap pixmap, SKColor color)
    {
        int count = 0;

        foreach (SKColor pixel in pixmap.GetPixelSpan<SKColor>())
        {
            if (pixel == color)
            {
                count++;
            }
        }

        return count;
    }

    [Test]
    public void RigLightsTest()
    {
        using SKImage image = MakeImage(288, 120, SKColors.Gray);
        using SKImage normals = MakeImage(288, 120, SKColors.Blue);
        using SKImage depth = MakeImage(288, 120, SKColors.Black);
        using SKImage albedo = MakeImage(288, 120, SKColors.Gray);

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
            new AssetSpriteKey.BattleBackground(new AssetSpriteKey.BattleLocation.Capital(WorldRace.Undead), 0) { ModId = null },
            new BattleMarkerConfiguration(0.5, 0.5),
            Units: [],
            Placeholders: [],
            HitTargets: [],
            BattleLightConfiguration.MakeMidday(
            [
                BattleLight.MakeGhostCrystal(new Point(691.0, 44.0), range: 54.0, power: 1.53),
                BattleLight.MakeGhostCrystal(new Point(863.0, 42.0), range: 54.0, power: 1.48),
                BattleLight.MakeGhostCrystal(new Point(812.0, 17.0), range: 126.0, power: 1.42)
            ]),
            FluidConfigurations: [],
            RainConfiguration: null,
            SnowConfiguration: null,
            AnimationRate.Sprites);

        BattleRenderContent content = new BattleRenderContentProvider().Get(state, assets);

        using SKSurface surface = SKSurface.Create(new SKImageInfo(950, 600, SKColorType.Bgra8888, SKAlphaType.Premul));

        Assert.DoesNotThrow(() => new BattleRenderer().Render(
            surface.Canvas,
            content,
            state,
            null,
            null,
            null,
            assets,
            TimeSpan.Zero,
            TimeSpan.Zero,
            TimeSpan.Zero,
            TimeSpan.Zero,
            renderResolution: 1.0f,
            lightOverlay: false,
            hitboxOverlay: false));
    }

    [Test]
    public void SpriteLightsTest()
    {
        TestAssetProviderBuilder builder = new();
        Sprite background = builder.CreateSprite(SKColors.Gray, 950, 600) with
        {
            Normal = builder.CreateSprite(SKColors.Blue, 950, 600).Image,
            Depth = builder.CreateSprite(SKColors.Black, 950, 600).Image,
            Albedo = builder.CreateSprite(SKColors.Gray, 950, 600).Image
        };
        Sprite effect = builder.CreateSprite(SKColors.Transparent, 20, 20, 0, 10) with
        {
            Lights = [new SpriteLight(new Point(10, 10), 30, new Vector3D(1, 0, 0), 1)]
        };
        Animation animation = new(new AssetAnimationMetadata(1, 20, 20, 0, 10, null, null), [effect], hitMask: null);

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => background, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        BattleRenderState state = new(
            ModId: null,
            new AssetSpriteKey.BattleBackground(new AssetSpriteKey.BattleLocation.Capital(WorldRace.Undead), 0) { ModId = null },
            new BattleMarkerConfiguration(0.5, 0.5),
            Units: [],
            Placeholders: [],
            HitTargets: [],
            BattleLightConfiguration.MakeMidday([]),
            FluidConfigurations: [],
            RainConfiguration: null,
            SnowConfiguration: null,
            AnimationRate.Sprites);

        AssetAnimationKey.BattleEffect.Item key = new(AssetAnimationKey.BattleEffect.ItemType.Orb) { ModId = null };
        TimeSpan duration = TimeSpan.FromSeconds(1);
        AnimationSequence sequence = new(duration,
        [
            new AnimationClip(key, new AnimationPlacement(new Point(90, 80), 1, default), TimeSpan.Zero, duration),
            new AnimationClip(key, new AnimationPlacement(new Point(790, 80), 1, default), TimeSpan.Zero, duration)
        ], Sounds: [], Properties: [], Pauses: []);
        BattleAnimationState playback = new(sequence, Units: [], Effects: [], Animations: [key], Shakes: [], AnimationRate.Sprites);
        BattleRenderContent content = new BattleRenderContentProvider().Get(state, assets);
        BattleRenderer renderer = new();

        using SKSurface surface = SKSurface.Create(new SKImageInfo(950, 600, SKColorType.Bgra8888, SKAlphaType.Premul));

        void Draw(TimeSpan time)
        {
            renderer.Render(surface.Canvas, content, state, playback, null, null, assets, time, time, TimeSpan.Zero, TimeSpan.Zero,
                renderResolution: 1.0f, lightOverlay: true, hitboxOverlay: false);
        }

        Draw(TimeSpan.Zero);
        using SKPixmap pixels = surface.PeekPixels();
        Assert.That(pixels.GetPixelColor(100, 100), Is.EqualTo(SKColors.Red));
        Assert.That(pixels.GetPixelColor(800, 100), Is.EqualTo(SKColors.Red));

        Draw(duration);
        using SKPixmap expired = surface.PeekPixels();
        Assert.That(expired.GetPixelColor(100, 100), Is.Not.EqualTo(SKColors.Red));
        Assert.That(expired.GetPixelColor(800, 100), Is.Not.EqualTo(SKColors.Red));
    }

    [Test]
    public void SideSwitchTest()
    {
        using SKImage image = MakeImage(288, 120, SKColors.Gray);
        using SKImage normals = MakeImage(288, 120, SKColors.Blue);
        using SKImage depth = MakeImage(288, 120, SKColors.Black);
        using SKImage albedo = MakeImage(288, 120, SKColors.Gray);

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
            new AssetSpriteKey.BattleBackground(new AssetSpriteKey.BattleLocation.Capital(WorldRace.Undead), 0) { ModId = null },
            new BattleMarkerConfiguration(0.5, 0.5),
            Units: [],
            Placeholders: [],
            HitTargets: [],
            BattleLightConfiguration.MakeMidday([]),
            FluidConfigurations: [],
            RainConfiguration: null,
            SnowConfiguration: null,
            AnimationRate.Sprites);

        BattleRenderContent content = new BattleRenderContentProvider().Get(state, assets);

        using SKSurface surface = SKSurface.Create(new SKImageInfo(950, 600, SKColorType.Bgra8888, SKAlphaType.Premul));

        Assert.DoesNotThrow(() => new BattleRenderer().Render(
            surface.Canvas,
            content,
            state,
            null,
            null,
            new BattleSideSwitchState(state, BattlePosition.Right),
            assets,
            TimeSpan.Zero,
            TimeSpan.Zero,
            TimeSpan.Zero,
            TimeSpan.FromSeconds(0.3),
            renderResolution: 1.0f,
            lightOverlay: false,
            hitboxOverlay: false));
    }

    [Test]
    public void ColorTableTest()
    {
        using SKImage image = MakeImage(288, 120, SKColors.Gray);
        using SKImage normals = MakeImage(288, 120, SKColors.Blue);
        using SKImage depth = MakeImage(288, 120, SKColors.Black);
        using SKImage albedo = MakeImage(288, 120, SKColors.Gray);
        using SKImage bodyImage = MakeImage(40, 60, SKColors.Red);
        using SKImage colorTable = MakeImage(4, 2, new SKColor(10, 200, 30));

        Sprite background = new(
            new AssetSpriteMetadata(1440, 600, 288, 120, -245, 0, Additive: false),
            image,
            normals,
            depth,
            albedo,
            ColorTable: null,
            Lights: []);

        Sprite body = new(
            new AssetSpriteMetadata(40, 60, 40, 60, 375, 420, Additive: false),
            bodyImage,
            Normal: null,
            Depth: null,
            Albedo: null,
            ColorTable: null,
            Lights: []);

        Animation bodyAnimation = new(
            new AssetAnimationMetadata(FrameCount: 1, Width: 40, Height: 60, OffsetX: 375, OffsetY: 420, TriggerFrame: null, SecondTriggerFrame: null),
            [body],
            hitMask: null);

        Animation recoloredBodyAnimation = new(
            new AssetAnimationMetadata(FrameCount: 1, Width: 40, Height: 60, OffsetX: 375, OffsetY: 420, TriggerFrame: null, SecondTriggerFrame: null),
            [body with { ColorTable = colorTable }],
            hitMask: null);

        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(
                key => key switch
                {
                    AssetSpriteKey.BattleBackground => background,
                    _ => null
                },
                long.MaxValue)
            .ResolveAnimation(
                key => key switch
                {
                    AssetAnimationKey.BattleUnit { Side: BattleSide.Attacker } => recoloredBodyAnimation,
                    _ => bodyAnimation
                },
                long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        BattleRenderState state = new(
            ModId: null,
            new AssetSpriteKey.BattleBackground(new AssetSpriteKey.BattleLocation.Capital(WorldRace.Undead), 0) { ModId = null },
            new BattleMarkerConfiguration(0.5, 0.5),
            [
                new BattleRenderState.Unit(
                    Id: new BattleUnitId(1),
                    DefinitionId: new UnitDefinitionId("ATK"),
                    Race: WorldRace.Human,
                    DeathAnimation: UnitDeathAnimation.Human,
                    Footprint: new BattleGridFootprint(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: false),
                    Facing: BattleSide.Attacker,
                    IdleOffset: TimeSpan.Zero,
                    CorpseVariant: 0,
                    Hitpoints: 10,
                    MaxHitpoints: 10,
                    Presence: BattleUnitState.Presence.Alive,
                    Marker: null,
                    Highlight: null,
                    Auras: BattleUnitState.Auras.None,
                    Frozen: false),
                new BattleRenderState.Unit(
                    Id: new BattleUnitId(2),
                    DefinitionId: new UnitDefinitionId("DEF"),
                    Race: WorldRace.Human,
                    DeathAnimation: UnitDeathAnimation.Human,
                    Footprint: new BattleGridFootprint(BattlePosition.Right, GridPosition.FrontCenter, IsLarge: false),
                    Facing: BattleSide.Defender,
                    IdleOffset: TimeSpan.Zero,
                    CorpseVariant: 0,
                    Hitpoints: 10,
                    MaxHitpoints: 10,
                    Presence: BattleUnitState.Presence.Alive,
                    Marker: null,
                    Highlight: null,
                    Auras: BattleUnitState.Auras.None,
                    Frozen: false)
            ],
            Placeholders: [],
            HitTargets: [],
            BattleLightConfiguration.MakeMidday([]),
            FluidConfigurations: [],
            RainConfiguration: null,
            SnowConfiguration: null,
            AnimationRate.Sprites);

        BattleRenderContent content = new BattleRenderContentProvider().Get(state, assets);

        using SKSurface surface = SKSurface.Create(new SKImageInfo(950, 600, SKColorType.Bgra8888, SKAlphaType.Premul));

        new BattleRenderer().Render(
            surface.Canvas,
            content,
            state,
            null,
            null,
            null,
            assets,
            TimeSpan.Zero,
            TimeSpan.Zero,
            TimeSpan.Zero,
            TimeSpan.Zero,
            renderResolution: 1.0f,
            lightOverlay: false,
            hitboxOverlay: false);

        using SKPixmap pixmap = surface.PeekPixels();

        Assert.That(CountPixels(pixmap, new SKColor(10, 200, 30)), Is.EqualTo(2501));
        Assert.That(CountPixels(pixmap, SKColors.Red), Is.EqualTo(2646));
    }

    [Test]
    public void ReusedSnowSurfaceOverwritesTransparentPixels()
    {
        SKImageInfo info = new(127, 71, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface reference = SKSurface.Create(info);
        using SKSurface actual = SKSurface.Create(info);
        using SKShader flakes = SKShader.CreateLinearGradient(
            new SKPoint(13, 0), new SKPoint(47, 0),
            new SKColor[] { SKColors.Transparent, new SKColor(80, 120, 160, 127) },
            SKShaderTileMode.Clamp);
        using SKPaint paint = new() { Shader = flakes };

        foreach (SKSurface target in new[] { reference, actual })
        {
            target.Canvas.Clear(SKColors.Navy);
            target.Canvas.ClipRect(new SKRect(3, 5, 120, 61));
            target.Canvas.Translate(7.5f, 4.75f);
            target.Canvas.Scale(1.75f);
        }

        using ScaledSurface fresh = ScaledSurface.Create(reference.Canvas, 0.5f, SKMatrix.Identity);
        fresh.Canvas.DrawRect(fresh.Canvas.LocalClipBounds, paint);
        fresh.DrawTo(reference.Canvas);

        using ScaledSurface reused = ScaledSurface.Create(actual.Canvas, 0.5f, SKMatrix.Identity);
        reused.Canvas.Clear(SKColors.Red);
        paint.BlendMode = SKBlendMode.Src;
        reused.Canvas.DrawPaint(paint);
        reused.DrawTo(actual.Canvas);

        using SKImage expected = reference.Snapshot();
        using SKImage observed = actual.Snapshot();
        using SKPixmap left = expected.PeekPixels();
        using SKPixmap right = observed.PeekPixels();
        for (int y = 0; y < info.Height; y++)
        {
            for (int x = 0; x < info.Width; x++)
            {
                if (left.GetPixelColor(x, y) != right.GetPixelColor(x, y))
                {
                    Assert.Fail($"Snow pixel differs at ({x}, {y}).");
                }
            }
        }
    }
}
