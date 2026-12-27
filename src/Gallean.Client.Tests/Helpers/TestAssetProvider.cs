using Gallean.Common;

namespace Gallean.Client.Tests;

internal sealed partial class TestAssetProvider : IAssetProvider, IDisposable
{
    private readonly Lock requestLocker;
    private readonly Action<AssetKey>? onRequest;
    private readonly CleanupList cleanup;
    private readonly Source<Sprite> sprites;
    private readonly AssetCache<Sprite> spriteCache;
    private readonly Source<Animation> animations;
    private readonly AssetCache<Animation> animationCache;
    private readonly AssetCache<Sound> soundCache;
    private readonly Source<AssetSound> sounds;
    private readonly Source<AssetIcon> icons;

    internal TestAssetProvider(
        Source<Sprite> sprites,
        Source<Animation> animations,
        Source<AssetSound> sounds,
        Source<AssetIcon> icons,
        IReadOnlySet<ModId> modIds,
        Action<AssetKey>? onRequest,
        CleanupList cleanup)
    {
        this.sprites = sprites;
        this.animations = animations;
        this.sounds = sounds;
        this.icons = icons;
        ModIds = modIds;
        this.onRequest = onRequest;
        this.cleanup = cleanup;

        spriteCache = new AssetCache<Sprite>(sprites.CacheSizeLimit, LoadSprite, MeasureSprite, _ => { });
        animationCache = new AssetCache<Animation>(animations.CacheSizeLimit, LoadAnimation, MeasureAnimation, _ => { });
        soundCache = new AssetCache<Sound>(sounds.CacheSizeLimit, LoadSound, MeasureSound, _ => { });

        requestLocker = new Lock();
    }

    public List<AssetKey> RequiredAssets { get; } = [];
    public List<AssetKey> OptionalAssets { get; } = [];

    public IReadOnlySet<ModId> ModIds { get; }

    public AssetCache<Sprite>.Lease GetRequiredSprite(AssetSpriteKey key)
    {
        Request(key, RequiredAssets);

        AssetCache<Sprite>.Lease? sprite = spriteCache.Acquire(key);

        if (sprite is null)
        {
            throw new KeyNotFoundException($"No asset data found for key '{key}'.");
        }

        return sprite;
    }

    public AssetCache<Sprite>.Lease? GetOptionalSprite(AssetSpriteKey key)
    {
        Request(key, OptionalAssets);

        return spriteCache.Acquire(key);
    }

    public AssetCache<Animation>.Lease GetRequiredAnimation(AssetAnimationKey key)
    {
        Request(key, RequiredAssets);

        AssetCache<Animation>.Lease? animation = animationCache.Acquire(key);

        if (animation is null)
        {
            throw new KeyNotFoundException($"No asset data found for key '{key}'.");
        }

        return animation;
    }

    public AssetCache<Animation>.Lease? GetOptionalAnimation(AssetAnimationKey key)
    {
        Request(key, OptionalAssets);

        return animationCache.Acquire(key);
    }

    public Sprite? GetAnimationFrame(AssetAnimationKey key, int index)
    {
        return null;
    }

    public AssetCache<Sound>.Lease GetRequiredSound(AssetSoundKey key)
    {
        Request(key, RequiredAssets);

        AssetCache<Sound>.Lease? sound = soundCache.Acquire(key);

        if (sound is null)
        {
            throw new KeyNotFoundException($"No asset data found for key '{key}'.");
        }

        return sound;
    }

    public AssetSpriteMetadata? GetOptionalSpriteMetadata(AssetSpriteKey key)
    {
        Sprite? sprite = sprites.Resolve(key);

        if (sprite is null)
        {
            return null;
        }

        return sprite.Metadata;
    }

    public AssetAnimationMetadata? GetOptionalAnimationMetadata(AssetAnimationKey key)
    {
        Animation? animation = animations.Resolve(key);

        if (animation is null)
        {
            return null;
        }

        return animation.Metadata;
    }

    public AssetSoundMetadata? GetOptionalSoundMetadata(AssetSoundKey key)
    {
        AssetSound? sound = sounds.Resolve(key);

        return sound?.Metadata;
    }

    public AssetCache<Sound>.Lease? GetOptionalSound(AssetSoundKey key)
    {
        Request(key, OptionalAssets);

        return soundCache.Acquire(key);
    }

    public AssetIcon? GetOptionalIcon(AssetIconKey key)
    {
        Request(key, OptionalAssets);

        return icons.Resolve(key);
    }

    public AssetStream? GetOptionalStream(AssetKey key)
    {
        Request(key, OptionalAssets);

        AssetSound? sound = sounds.Resolve(key);

        return sound?.Data;
    }

    public void SetMaxPixelScale(int maxPixelScale)
    {
    }

    public void Dispose()
    {
        spriteCache.Dispose();
        animationCache.Dispose();
        soundCache.Dispose();
        cleanup.Dispose();
    }

    private Sprite? LoadSprite(AssetKey key)
    {
        return sprites.Resolve(key);
    }

    private Animation? LoadAnimation(AssetKey key)
    {
        return animations.Resolve(key);
    }

    private Sound? LoadSound(AssetKey key)
    {
        AssetSound? sound = sounds.Resolve(key);

        if (sound is null)
        {
            return null;
        }

        using Stream stream = sound.Data.Open();

        return SoundDecoder.DecodeToMemory(stream);
    }

    private static long MeasureSprite(Sprite sprite)
    {
        return (long)sprite.Metadata.PixelWidth * sprite.Metadata.PixelHeight * 4;
    }

    private static long MeasureAnimation(Animation animation)
    {
        long total = 0;

        for (int index = 0; index < animation.Metadata.FrameCount; index++)
        {
            total += MeasureSprite(animation[index]);
        }

        return total;
    }

    private static long MeasureSound(Sound sound)
    {
        return (long)sound.Samples.Length * sizeof(float);
    }

    private void Request(AssetKey key, List<AssetKey> assets)
    {
        lock (requestLocker)
        {
            assets.Add(key);
        }

        onRequest?.Invoke(key);
    }
}
