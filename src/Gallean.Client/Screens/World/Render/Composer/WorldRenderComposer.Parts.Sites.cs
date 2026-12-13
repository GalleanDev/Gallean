using System.Collections.Immutable;
using Gallean.Engine;
using static Gallean.Client.WorldRenderState;

namespace Gallean.Client;

internal sealed partial class WorldRenderComposer
{
    private static class Sites
    {
        public readonly record struct Input(
            ImmutableSortedDictionary<WorldSiteId, WorldSite> Sites,
            WorldVisibility Visibility);

        public static IReadOnlyList<MapObject> Build(Input input, IAssetMetadataProvider assets, ModId? modId)
        {
            List<MapObject> objects = [];

            foreach (WorldSite site in input.Sites.Values)
            {
                if (IsObjectVisible(input.Visibility, site.Footprint))
                {
                    AssetAnimationKey.SiteType type = GetSiteType(site, assets, modId);

                    objects.Add(new Site(
                        site.Entrance,
                        GetFootprintDepth(site.Footprint, Layer.Sites),
                        site.Footprint,
                        new AssetAnimationKey.Site(type, site.Variant.Value) { ModId = modId }));

                    AssetAnimationKey.SiteShadow shadowKey = new(type, site.Variant.Value) { ModId = modId };

                    if (assets.GetOptionalAnimationMetadata(shadowKey) is not null)
                    {
                        objects.Add(new ObjectShadow(
                            site.Entrance,
                            GetFootprintDepth(site.Footprint, Layer.StacksShadow),
                            site.Footprint,
                            shadowKey));
                    }

                    objects.Add(new LocationBanner(
                        site.Entrance,
                        GetDepth(site.Entrance, Layer.Banners),
                        site.Footprint,
                        new AssetAnimationKey.SiteBanner(GetBannerType(type, assets, modId)) { ModId = modId }));
                }
            }

            return objects;
        }

        private static AssetAnimationKey.SiteType GetSiteType(WorldSite site, IAssetMetadataProvider assets, ModId? modId)
        {
            return site switch
            {
                WorldMerchantSite => AssetAnimationKey.SiteType.Merchant,
                WorldMageSite => AssetAnimationKey.SiteType.Mage,
                WorldMercenarySite => AssetAnimationKey.SiteType.Mercenary,
                WorldTrainerSite => AssetAnimationKey.SiteType.Trainer,
                WorldMarketSite => GetMarketType(new AssetAnimationKey.Site(
                    AssetAnimationKey.SiteType.Market, site.Variant.Value) { ModId = modId }, assets)
            };
        }

        private static AssetAnimationKey.SiteType GetBannerType(AssetAnimationKey.SiteType type, IAssetMetadataProvider assets, ModId? modId)
        {
            return type switch
            {
                AssetAnimationKey.SiteType.Mage => type,
                AssetAnimationKey.SiteType.Merchant => type,
                AssetAnimationKey.SiteType.Mercenary => type,
                AssetAnimationKey.SiteType.Trainer => type,
                AssetAnimationKey.SiteType.Market => GetMarketType(
                    new AssetAnimationKey.SiteBanner(AssetAnimationKey.SiteType.Market) { ModId = modId }, assets)
            };
        }

        private static AssetAnimationKey.SiteType GetMarketType(AssetAnimationKey marketKey, IAssetMetadataProvider assets)
        {
            if (assets.GetOptionalAnimationMetadata(marketKey) is not null)
            {
                return AssetAnimationKey.SiteType.Market;
            }
            else
            {
                return AssetAnimationKey.SiteType.Merchant;
            }
        }
    }
}
