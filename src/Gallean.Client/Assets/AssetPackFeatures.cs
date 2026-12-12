using System.Collections.Immutable;
using Gallean.Engine;

namespace Gallean.Client;

internal static class AssetPackFeatures
{
    public static ImmutableArray<AssetPackFeatureType> GetMissing(IAssetMetadataProvider assets)
    {
        ImmutableArray<AssetPackFeatureType>.Builder missing = ImmutableArray.CreateBuilder<AssetPackFeatureType>();

        foreach (AssetPackFeatureType type in Enum.GetValues<AssetPackFeatureType>())
        {
            if (!IsSupported(assets, type))
            {
                missing.Add(type);
            }
        }

        return missing.ToImmutable();
    }

    private static bool IsSupported(IAssetMetadataProvider assets, AssetPackFeatureType type)
    {
        return type switch
        {
            AssetPackFeatureType.CapitalBackgrounds =>
                assets.GetOptionalSpriteMetadata(new AssetSpriteKey.CapitalBackgroundV2(WorldRace.Human, 0) { ModId = null }) is not null,
            AssetPackFeatureType.CapitalMusic =>
                assets.GetOptionalSoundMetadata(new AssetSoundKey.CapitalMusic(WorldRace.Human, AssetSoundKey.CapitalMusic.VariantCount - 1) { ModId = null }) is not null,
            AssetPackFeatureType.BattleMusic =>
                assets.GetOptionalSoundMetadata(new AssetSoundKey.BattleMusic(AssetSoundKey.BattleMusic.VariantCount - 1) { ModId = null }) is not null,
            AssetPackFeatureType.BriefingVideos =>
                assets.GetOptionalAnimationMetadata(new AssetAnimationKey.BriefingVideo(new ScenarioId("s095sc0000")) { ModId = null }) is not null,
            AssetPackFeatureType.VictoryVideos =>
                assets.GetOptionalAnimationMetadata(new AssetAnimationKey.VictoryVideo(new ScenarioId("s099sc0000")) { ModId = null }) is not null
        };
    }
}
