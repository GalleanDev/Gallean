using Gallean.Engine;

namespace Gallean.Client;

internal static class CapitalBackgroundResolver
{
    public static AssetSpriteKey Resolve(IAssetMetadataProvider assets, WorldRace race, int variant, ModId? modId)
    {
        AssetSpriteKey.CapitalBackgroundV2 key = new(race, variant) { ModId = modId };

        if (assets.GetOptionalSpriteMetadata(key) is not null)
        {
            return key;
        }
        else
        {
            return new AssetSpriteKey.CapitalBackground(race, variant) { ModId = modId };
        }
    }
}
