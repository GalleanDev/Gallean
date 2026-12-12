using System.Collections.Immutable;
using Avalonia.Media;
using SkiaSharp;
using static Gallean.Client.WorldRenderState;

namespace Gallean.Client.Tests;

public sealed class WorldOverlayRenderTests
{
    private static MapTerrain BuildTerrain()
    {
        const int side = 5;
        List<MapTile> tiles = [];
        ImmutableArray<WorldMapCell>.Builder cells = ImmutableArray.CreateBuilder<WorldMapCell>(side * side);

        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                tiles.Add(new MapTile(new WorldPosition(x, y), new MapTileSurface.Ground(WorldMapTerrain.Human), RoadKey: null));
                cells.Add(new WorldMapCell(WorldMapTerrain.Human, WorldMapFeature.None, new WorldObjectVariant(0)));
            }
        }

        return new MapTerrain(ModId: null, new WorldMap(side, side, cells.MoveToImmutable()), tiles, [WorldMapTerrain.Human], []);
    }

    private static MapGridOverlay BuildMapGrid(Color color)
    {
        List<WorldPosition> tiles = [];

        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                tiles.Add(new WorldPosition(x, y));
            }
        }

        return new MapGridOverlay([new MapGridArea(color, tiles)]);
    }

    private static IReadOnlyList<SKColor> RenderColors(TestAssetProvider assets, WorldRenderState state, float scale, IReadOnlyList<SKPointI> points)
    {
        WorldRenderContentProvider provider = new();
        WorldRenderer renderer = new();
        WorldRenderContent content = provider.Get(state, assets);

        SKImageInfo info = new(256, 160, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.Translate(128, 0);
        surface.Canvas.Scale(scale);

        renderer.Render(surface.Canvas, content, state, assets, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, renderResolution: 1.0f, hitboxOverlay: false);

        using SKImage snapshot = surface.Snapshot();
        using SKPixmap pixels = snapshot.PeekPixels();
        List<SKColor> colors = [];

        foreach (SKPointI point in points)
        {
            colors.Add(pixels.GetPixelColor(point.X, point.Y));
        }

        return colors;
    }

    [Test]
    public void ReachTest()
    {
        TestAssetProviderBuilder builder = new();
        Sprite groundSprite = builder.CreateSprite(SKColors.Black, 64, 32);

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => groundSprite, long.MaxValue)
            .ResolveAnimation(_ => throw new InvalidOperationException("No animations."), long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        List<WorldPosition> reach = [];

        for (int y = 1; y <= 3; y++)
        {
            for (int x = 1; x <= 3; x++)
            {
                reach.Add(new WorldPosition(x, y));
            }
        }

        WorldRenderState state = new(Terrain: BuildTerrain(), FogTiles: [], ObjectiveMarkers: [], AmbientSounds: [], MapObjects: [], Stacks: [], Minimap: new MinimapState(5, 5, [], []), Cursors: [], MapGrid: null, Reach: new ReachOverlay(reach), Highlights: new HighlightOverlay([]), SelectedPath: null, Animation: null, TerrainExpansion: null, Clouds: []);

        IReadOnlyList<SKColor> colors = RenderColors(assets, state, 1.0f, [new SKPointI(128, 10), new SKPointI(128, 24), new SKPointI(128, 26), new SKPointI(128, 29), new SKPointI(128, 64)]);

        Assert.That(colors, Is.EqualTo(new SKColor[]
        {
            new(0, 0, 0, 255), new(186, 208, 229, 255), new(42, 61, 82, 255), new(22, 33, 47, 255), new(18, 28, 40, 255)
        }));
    }

    [Test]
    public void HighlightTest()
    {
        TestAssetProviderBuilder builder = new();
        Sprite groundSprite = builder.CreateSprite(SKColors.Black, 64, 32);
        Sprite bannerSprite = builder.CreateSprite(SKColors.Transparent, 1, 1);
        Animation body = builder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 4, Height: 6, OffsetX: -3, OffsetY: -5, TriggerFrame: null, SecondTriggerFrame: null),
            [builder.CreateSprite(SKColors.White, 4, 6, offsetX: -3, offsetY: -5)]);

        using TestAssetProvider assets = builder
            .ResolveSprite(key => key is AssetSpriteKey.Ground ? groundSprite : bannerSprite, long.MaxValue)
            .ResolveAnimation(_ => body, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        Stack stack = new(
            new WorldPosition(2, 2),
            Depth: 0,
            new AssetAnimationKey.StackUnit(new UnitDefinitionId("g000uu0019"), AssetAnimationKey.StackUnitPose.Stop, 0) { ModId = null },
            ShadowKey: null,
            AuraKey: null,
            new AssetSpriteKey.StackBanner(0) { ModId = null },
            Opacity: 1.0);

        WorldRenderState state = new(Terrain: BuildTerrain(), FogTiles: [], ObjectiveMarkers: [], AmbientSounds: [], MapObjects: [], Stacks: [stack], Minimap: new MinimapState(5, 5, [], []), Cursors: [], MapGrid: null, Reach: null, Highlights: new HighlightOverlay([new Highlight(stack, Theme.World.Highlight.SelectedColor)]), SelectedPath: null, Animation: null, TerrainExpansion: null, Clouds: []);

        IReadOnlyList<SKColor> colors = RenderColors(assets, state, 1.0f, [new SKPointI(126, 62), new SKPointI(124, 62), new SKPointI(121, 62), new SKPointI(116, 62), new SKPointI(105, 62)]);

        Assert.That(colors, Is.EqualTo(new SKColor[]
        {
            new(255, 255, 255, 255), new(124, 180, 254, 255), new(11, 17, 25, 255), new(0, 0, 0, 255), new(0, 0, 0, 255)
        }));
    }

    [Test]
    public void SingleTileReachTest()
    {
        TestAssetProviderBuilder builder = new();
        Sprite groundSprite = builder.CreateSprite(SKColors.Black, 64, 32);

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => groundSprite, long.MaxValue)
            .ResolveAnimation(_ => throw new InvalidOperationException("No animations."), long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        WorldRenderState state = new(Terrain: BuildTerrain(), FogTiles: [], ObjectiveMarkers: [], AmbientSounds: [], MapObjects: [], Stacks: [], Minimap: new MinimapState(5, 5, [], []), Cursors: [], MapGrid: null, Reach: new ReachOverlay([new WorldPosition(2, 2)]), Highlights: new HighlightOverlay([]), SelectedPath: null, Animation: null, TerrainExpansion: null, Clouds: []);

        IReadOnlyList<SKColor> colors = RenderColors(assets, state, 1.0f, [new SKPointI(128, 40), new SKPointI(128, 56), new SKPointI(128, 58), new SKPointI(128, 64)]);

        Assert.That(colors, Is.EqualTo(new SKColor[]
        {
            new(0, 0, 0, 255), new(170, 195, 220, 255), new(42, 60, 82, 255), new(18, 28, 40, 255)
        }));
    }

    [Test]
    public void RiotHighlightTest()
    {
        TestAssetProviderBuilder builder = new();
        Sprite groundSprite = builder.CreateSprite(SKColors.Black, 64, 32);
        Animation body = builder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 4, Height: 6, OffsetX: -3, OffsetY: -5, TriggerFrame: null, SecondTriggerFrame: null),
            [builder.CreateSprite(SKColors.White, 4, 6, offsetX: -3, offsetY: -5)]);

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => groundSprite, long.MaxValue)
            .ResolveAnimation(_ => body, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        Fortification city = new(
            new WorldPosition(2, 2),
            Depth: 0,
            new WorldFootprint(new WorldPosition(2, 2), 1, 1),
            new AssetAnimationKey.City(2) { ModId = null });

        WorldRenderState state = new(Terrain: BuildTerrain(), FogTiles: [], ObjectiveMarkers: [], AmbientSounds: [], MapObjects: [city], Stacks: [], Minimap: new MinimapState(5, 5, [], []), Cursors: [], MapGrid: null, Reach: null, Highlights: new HighlightOverlay([new Highlight(city, Theme.World.Highlight.RiotColor)]), SelectedPath: null, Animation: null, TerrainExpansion: null, Clouds: []);

        IReadOnlyList<SKColor> colors = RenderColors(assets, state, 1.0f, [new SKPointI(126, 62), new SKPointI(124, 62), new SKPointI(121, 62), new SKPointI(116, 62), new SKPointI(105, 62)]);

        Assert.That(colors, Is.EqualTo(new SKColor[]
        {
            new(255, 255, 255, 255), new(127, 78, 27, 255), new(12, 7, 2, 255), new(0, 0, 0, 255), new(0, 0, 0, 255)
        }));
    }

    [Test]
    public void MapGridTest()
    {
        TestAssetProviderBuilder builder = new();
        Sprite groundSprite = builder.CreateSprite(new SKColor(64, 64, 64), 64, 32);

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => groundSprite, long.MaxValue)
            .ResolveAnimation(_ => throw new InvalidOperationException("No animations."), long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        WorldRenderState state = new(Terrain: BuildTerrain(), FogTiles: [], ObjectiveMarkers: [], AmbientSounds: [], MapObjects: [], Stacks: [], Minimap: new MinimapState(5, 5, [], []), Cursors: [], MapGrid: BuildMapGrid(Theme.World.MapGrid.LightLineColor), Reach: null, Highlights: new HighlightOverlay([]), SelectedPath: null, Animation: null, TerrainExpansion: null, Clouds: []);

        IReadOnlyList<SKColor> colors = RenderColors(assets, state, 1.0f, [new SKPointI(128, 15), new SKPointI(128, 16), new SKPointI(128, 17), new SKPointI(96, 32), new SKPointI(96, 33), new SKPointI(128, 32), new SKPointI(80, 8)]);

        Assert.That(colors, Is.EqualTo(new SKColor[]
        {
            new(94, 93, 89, 255), new(94, 92, 89, 255), new(64, 64, 64, 255), new(94, 92, 89, 255), new(64, 64, 64, 255), new(64, 64, 64, 255), new(75, 74, 73, 255)
        }));
    }

    [Test]
    public void MapGridScaledTest()
    {
        TestAssetProviderBuilder builder = new();
        Sprite groundSprite = builder.CreateSprite(new SKColor(64, 64, 64), 64, 32);

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => groundSprite, long.MaxValue)
            .ResolveAnimation(_ => throw new InvalidOperationException("No animations."), long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        WorldRenderState state = new(Terrain: BuildTerrain(), FogTiles: [], ObjectiveMarkers: [], AmbientSounds: [], MapObjects: [], Stacks: [], Minimap: new MinimapState(5, 5, [], []), Cursors: [], MapGrid: BuildMapGrid(Theme.World.MapGrid.LightLineColor), Reach: null, Highlights: new HighlightOverlay([]), SelectedPath: null, Animation: null, TerrainExpansion: null, Clouds: []);

        IReadOnlyList<SKColor> colors = RenderColors(assets, state, 2.0f, [new SKPointI(128, 30), new SKPointI(128, 31), new SKPointI(128, 32), new SKPointI(128, 33), new SKPointI(128, 34), new SKPointI(128, 35), new SKPointI(128, 64)]);

        Assert.That(colors, Is.EqualTo(new SKColor[]
        {
            new(78, 77, 76, 255), new(101, 99, 95, 255), new(101, 99, 95, 255), new(78, 77, 76, 255), new(64, 64, 64, 255), new(64, 64, 64, 255), new(64, 64, 64, 255)
        }));
    }

    [Test]
    public void MapGridLightGroundTest()
    {
        TestAssetProviderBuilder builder = new();
        Sprite groundSprite = builder.CreateSprite(new SKColor(192, 192, 192), 64, 32);

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => groundSprite, long.MaxValue)
            .ResolveAnimation(_ => throw new InvalidOperationException("No animations."), long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        WorldRenderState state = new(Terrain: BuildTerrain(), FogTiles: [], ObjectiveMarkers: [], AmbientSounds: [], MapObjects: [], Stacks: [], Minimap: new MinimapState(5, 5, [], []), Cursors: [], MapGrid: BuildMapGrid(Theme.World.MapGrid.DarkLineColor), Reach: null, Highlights: new HighlightOverlay([]), SelectedPath: null, Animation: null, TerrainExpansion: null, Clouds: []);

        IReadOnlyList<SKColor> colors = RenderColors(assets, state, 1.0f, [new SKPointI(128, 15), new SKPointI(128, 16), new SKPointI(128, 17), new SKPointI(96, 32), new SKPointI(96, 33), new SKPointI(128, 32), new SKPointI(80, 8)]);

        Assert.That(colors, Is.EqualTo(new SKColor[]
        {
            new(142, 141, 139, 255), new(142, 141, 139, 255), new(192, 192, 192, 255), new(143, 141, 140, 255), new(192, 192, 192, 255), new(192, 192, 192, 255), new(174, 173, 173, 255)
        }));
    }
}
