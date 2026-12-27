namespace Gallean.Client;

internal interface IAssetProvider : IAssetMetadataProvider
{
    IReadOnlySet<ModId> ModIds { get; }

    AssetCache<Sprite>.Lease GetRequiredSprite(AssetSpriteKey key)
    {
        AssetCache<Sprite>.Lease? sprite = GetOptionalSprite(key);

        if (sprite is null)
        {
            throw new KeyNotFoundException($"No asset data found for key '{key}'.");
        }

        return sprite;
    }

    AssetCache<Sprite>.Lease? GetOptionalSprite(AssetSpriteKey key);

    AssetCache<Animation>.Lease GetRequiredAnimation(AssetAnimationKey key)
    {
        AssetCache<Animation>.Lease? animation = GetOptionalAnimation(key);

        if (animation is null)
        {
            throw new KeyNotFoundException($"No asset data found for key '{key}'.");
        }

        return animation;
    }

    AssetCache<Animation>.Lease? GetOptionalAnimation(AssetAnimationKey key);

    Sprite? GetAnimationFrame(AssetAnimationKey key, int index);

    AssetCache<Sound>.Lease GetRequiredSound(AssetSoundKey key)
    {
        AssetCache<Sound>.Lease? sound = GetOptionalSound(key);

        if (sound is null)
        {
            throw new KeyNotFoundException($"No asset data found for key '{key}'.");
        }

        return sound;
    }

    AssetCache<Sound>.Lease? GetOptionalSound(AssetSoundKey key);

    AssetIcon? GetOptionalIcon(AssetIconKey key);

    AssetStream? GetOptionalStream(AssetKey key);

    void SetMaxPixelScale(int maxPixelScale);
}
