using Gallean.Common;
using static Gallean.Client.WorldRenderState;

namespace Gallean.Client;

internal static partial class WorldAssetPreloadPlan
{
    // Only the first interactive load needs this. Collect variants without
    // drawing a random response or replaying a sound during snapshot updates.
    public static IEnumerable<AssetPreloadItem> InitialFeedback(ModId? modId, UnitDefinitionId? firstLeader)
    {
        yield return new AssetPreloadItem.Sound(new AssetSoundKey.TurnStart { ModId = modId });
        yield return new AssetPreloadItem.Sound(new AssetSoundKey.InterfaceOpen { ModId = modId });
        yield return new AssetPreloadItem.Animation(new AssetAnimationKey.Cursor(AssetAnimationKey.CursorType.ViewCity) { ModId = null });

        if (firstLeader is { } leader)
        {
            yield return new AssetPreloadItem.Sprite(new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leader)) { ModId = modId });

            for (int i = 0; i < AssetSoundKey.StackUnitResponse.VariantCount; i++)
            {
                yield return new AssetPreloadItem.Sound(new AssetSoundKey.StackUnitResponse(leader, i) { ModId = modId });
            }
        }
    }

    public static AssetPreloadPlan BuildWorld(WorldRenderState state, CapitalSceneViewModel? capitalScene)
    {
        List<AssetPreloadItem> required = [];
        List<AssetPreloadItem> optional = [];

        AddTerrain(required, state.Terrain);
        AddObjects(required, state.MapObjects);
        AddObjects(required, state.Stacks);

        if (state.Animation is not null)
        {
            state.Animation.Accept(new AnimationVisitor(required, optional), Empty.Value);
        }

        if (state.TerrainExpansion is not null)
        {
            optional.Add(new AssetPreloadItem.Sound(state.TerrainExpansion.SoundKey));

            AddTerrain(required, state.TerrainExpansion.OldTerrain);

            foreach (TerrainExpansionTree tree in state.TerrainExpansion.Trees)
            {
                required.Add(new AssetPreloadItem.Sprite(tree.AssetKey));
            }
        }

        AddClouds(required, state.Clouds);

        if (capitalScene is not null)
        {
            foreach (CapitalSceneLayerViewModel layer in capitalScene.Layers)
            {
                if (layer.SpriteKey is not null)
                {
                    required.Add(new AssetPreloadItem.Sprite(layer.SpriteKey));
                }

                if (layer.AnimationKey is not null)
                {
                    required.Add(new AssetPreloadItem.Animation(layer.AnimationKey));
                }
            }
        }

        return MakePlan(required, optional);
    }

    public static AssetPreloadPlan BuildObjects(IReadOnlyList<MapObject> objects)
    {
        List<AssetPreloadItem> required = [];

        AddObjects(required, objects);

        return MakePlan(required, []);
    }

    public static AssetPreloadPlan BuildClouds(IReadOnlyList<Cloud> clouds)
    {
        List<AssetPreloadItem> required = [];

        AddClouds(required, clouds);

        return MakePlan(required, []);
    }

    public static AssetPreloadPlan BuildAnimation(WorldAnimation animation)
    {
        List<AssetPreloadItem> required = [];
        List<AssetPreloadItem> optional = [];

        animation.Accept(new AnimationVisitor(required, optional), Empty.Value);

        return MakePlan(required, optional);
    }

    private static AssetPreloadPlan MakePlan(List<AssetPreloadItem> required, List<AssetPreloadItem> optional)
    {
        return new AssetPreloadPlan([.. required.Distinct()], [.. optional.Distinct()], []);
    }

    private static void AddObjects(List<AssetPreloadItem> required, IReadOnlyList<MapObject> objects)
    {
        foreach (MapObject mapObject in objects)
        {
            switch (mapObject)
            {
                case MapTileFeature feature:
                    required.Add(new AssetPreloadItem.Sprite(feature.AssetKey));
                    break;

                case ResourceNode resource:
                    required.Add(new AssetPreloadItem.Animation(resource.AssetKey));
                    break;

                case Bag bag:
                    required.Add(new AssetPreloadItem.Sprite(bag.AssetKey));
                    break;

                case Rod rod:
                    required.Add(new AssetPreloadItem.Sprite(rod.AssetKey));
                    break;

                case Tomb tomb:
                    required.Add(new AssetPreloadItem.Sprite(tomb.AssetKey));
                    break;

                case Fortification fortification:
                    required.Add(new AssetPreloadItem.Animation(fortification.AssetKey));
                    break;

                case Site site:
                    required.Add(new AssetPreloadItem.Animation(site.AssetKey));
                    break;

                case Landmark landmark:
                    required.Add(new AssetPreloadItem.Animation(landmark.AssetKey));
                    break;

                case ObjectShadow objectShadow:
                    required.Add(new AssetPreloadItem.Animation(objectShadow.AssetKey));
                    break;

                case Mountain mountain:
                    required.Add(new AssetPreloadItem.Sprite(mountain.AssetKey));
                    break;

                case LocationBanner locationBanner:
                    required.Add(new AssetPreloadItem.Animation(locationBanner.AssetKey));
                    break;

                case RuinBanner ruinBanner:
                    required.Add(new AssetPreloadItem.Sprite(ruinBanner.AssetKey));
                    break;

                case CityShield cityShield:
                    required.Add(new AssetPreloadItem.Sprite(cityShield.AssetKey));
                    break;

                case Stack stack:
                    required.Add(new AssetPreloadItem.Animation(stack.AssetKey));
                    required.Add(new AssetPreloadItem.Sprite(stack.BannerKey));

                    if (stack.ShadowKey is not null)
                    {
                        required.Add(new AssetPreloadItem.Animation(stack.ShadowKey));
                    }

                    if (stack.AuraKey is not null)
                    {
                        required.Add(new AssetPreloadItem.Animation(stack.AuraKey));
                    }

                    break;
            }
        }
    }

    private static void AddClouds(List<AssetPreloadItem> required, IReadOnlyList<Cloud> clouds)
    {
        foreach (Cloud cloud in clouds)
        {
            required.Add(new AssetPreloadItem.Animation(cloud.AssetKey));
        }
    }

    private static void AddTerrain(List<AssetPreloadItem> required, MapTerrain terrain)
    {
        foreach (WorldMapTerrain groundTerrain in GroundTerrains(terrain.MapTiles))
        {
            required.Add(new AssetPreloadItem.Sprite(new AssetSpriteKey.Ground(groundTerrain) { ModId = terrain.ModId }));
        }

        required.Add(new AssetPreloadItem.Animation(new AssetAnimationKey.Water { ModId = terrain.ModId }));

        foreach (MapTile tile in terrain.MapTiles)
        {
            if (tile.RoadKey is not null)
            {
                required.Add(new AssetPreloadItem.Sprite(tile.RoadKey));
            }
        }

        foreach (MapTileBorder border in terrain.Borders)
        {
            switch (border)
            {
                case MapTileBorder.Blend blend:
                    required.Add(new AssetPreloadItem.Sprite(blend.MaskKey));
                    break;

                case MapTileBorder.Coast coast:
                    required.Add(new AssetPreloadItem.Sprite(coast.CoastKey));
                    required.Add(new AssetPreloadItem.Sprite(coast.MaskKey));
                    break;
            }
        }
    }

    private static IEnumerable<WorldMapTerrain> GroundTerrains(IReadOnlyList<MapTile> tiles)
    {
        return tiles
            .Select(tile => tile.Surface)
            .OfType<MapTileSurface.Ground>()
            .Select(ground => ground.Terrain)
            .Distinct();
    }
}
