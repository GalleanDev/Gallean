using Gallean.Common;
using SkiaSharp;

namespace Gallean.Client.Tests;

internal sealed class TestAssetProviderBuilder
{
    private readonly CleanupList cleanup = new();
    private readonly HashSet<ModId> modIds = [];
    private Action<AssetKey>? onRequest;
    private TestAssetProvider.Source<Sprite>? sprites;
    private TestAssetProvider.Source<Animation>? animations;
    private TestAssetProvider.Source<AssetSound>? sounds;
    private TestAssetProvider.Source<AssetIcon> icons = new(_ => null, CacheSizeLimit: 0);

    public TestAssetProviderBuilder ResolveSprite(Func<AssetKey, Sprite?> resolver, long cacheSizeLimit)
    {
        sprites = new TestAssetProvider.Source<Sprite>(resolver, cacheSizeLimit);
        return this;
    }

    public TestAssetProviderBuilder ResolveAnimation(Func<AssetKey, Animation?> resolver, long cacheSizeLimit)
    {
        animations = new TestAssetProvider.Source<Animation>(resolver, cacheSizeLimit);
        return this;
    }

    public TestAssetProviderBuilder ResolveSound(Func<AssetKey, AssetSound?> resolver, long cacheSizeLimit)
    {
        sounds = new TestAssetProvider.Source<AssetSound>(resolver, cacheSizeLimit);
        return this;
    }

    public TestAssetProviderBuilder ResolveIcon(Func<AssetKey, AssetIcon?> resolver)
    {
        icons = new TestAssetProvider.Source<AssetIcon>(resolver, CacheSizeLimit: 0);
        return this;
    }

    public TestAssetProviderBuilder WithMod(ModId modId)
    {
        modIds.Add(modId);
        return this;
    }

    public TestAssetProviderBuilder OnRequest(Action<AssetKey> handler)
    {
        onRequest = handler;
        return this;
    }

    public Sprite CreateSprite(SKColor color, int width, int height)
    {
        return CreateSprite(color, width, height, 0, 0);
    }

    public Sprite CreateSprite(SKColor color, int width, int height, int offsetX, int offsetY)
    {
        SKImageInfo info = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        surface.Canvas.Clear(color);

        SKImage snapshot = surface.Snapshot();
        SKImage image = snapshot.ToRasterImage(ensurePixelData: true);
        Sprite sprite = new(new AssetSpriteMetadata(width, height, width, height, offsetX, offsetY, Additive: false), image, Normal: null, Depth: null, Albedo: null, ColorTable: null, Lights: []);
        cleanup.Add(sprite.Image);

        return sprite;
    }

    public AssetSound CreateSound(params byte[] data)
    {
        return new AssetSound(new AssetSoundMetadata(AnimationFrame: null, StartTime: null), AssetStream.FromBytes(data));
    }

    public Animation CreateAnimation(AssetAnimationMetadata metadata, IReadOnlyList<Sprite> frames)
    {
        return new Animation(metadata, frames, AnimationHitMaskBuilder.Build(metadata, frames));
    }

    public TestAssetProvider Build()
    {
        return new TestAssetProvider(
            sprites ?? throw new InvalidOperationException("A sprite resolver is required."),
            animations ?? throw new InvalidOperationException("An animation resolver is required."),
            sounds ?? throw new InvalidOperationException("A sound resolver is required."),
            icons,
            modIds,
            onRequest,
            cleanup);
    }
}
