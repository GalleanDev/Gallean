using System.Collections.Frozen;
using Gallean.Common;

namespace Gallean.Client.Tests;

internal sealed class NullAssetProvider : IAssetProvider, IStaticInstance<NullAssetProvider>
{
    public IReadOnlySet<ModId> ModIds => FrozenSet<ModId>.Empty;

    public AssetCache<Sprite>.Lease? GetOptionalSprite(AssetSpriteKey key) => null;

    public AssetCache<Animation>.Lease? GetOptionalAnimation(AssetAnimationKey key) => null;

    public Sprite? GetAnimationFrame(AssetAnimationKey key, int index) => null;

    public AssetCache<Sound>.Lease? GetOptionalSound(AssetSoundKey key) => null;

    public AssetSpriteMetadata? GetOptionalSpriteMetadata(AssetSpriteKey key) => null;

    public AssetAnimationMetadata? GetOptionalAnimationMetadata(AssetAnimationKey key) => null;

    public AssetSoundMetadata? GetOptionalSoundMetadata(AssetSoundKey key) => null;

    public AssetIcon? GetOptionalIcon(AssetIconKey key) => null;

    public AssetStream? GetOptionalStream(AssetKey key) => null;

    public void SetMaxPixelScale(int maxPixelScale)
    {
    }
}
