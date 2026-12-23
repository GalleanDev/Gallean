namespace Gallean.Assets;

public interface IAssetSource<TPixels> : IDisposable
{
    AssetSprite<TPixels>? TryGetSprite(AssetSpriteKey key);
    AssetSpriteMetadata? TryGetSpriteMetadata(AssetSpriteKey key);
    AssetSpriteLayer<TPixels>? TryGetSpriteLayer(AssetSpriteKey key, AssetSpriteLayerType type);
    AssetColorTable<TPixels>? TryGetSpriteColorTable(AssetSpriteKey key);

    AssetAnimation<TPixels>? TryGetAnimation(AssetAnimationKey key);
    AssetAnimationMetadata? TryGetAnimationMetadata(AssetAnimationKey key);
    AssetSprite<TPixels>? TryGetAnimationFrame(AssetAnimationKey key, int index);
    IReadOnlyList<AssetSpriteLayer<TPixels>>? TryGetAnimationLayer(AssetAnimationKey key, AssetSpriteLayerType type);
    AssetColorTable<TPixels>? TryGetAnimationColorTable(AssetAnimationKey key);

    AssetSound? TryGetSound(AssetSoundKey key);
    AssetSoundMetadata? TryGetSoundMetadata(AssetSoundKey key);

    AssetIcon? TryGetIcon(AssetIconKey key);

    AssetStream? TryGetStream(AssetKey key);
}
