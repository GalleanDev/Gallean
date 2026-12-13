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
}
