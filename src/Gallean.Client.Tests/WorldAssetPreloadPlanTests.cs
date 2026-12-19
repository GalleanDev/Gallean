using Gallean.Engine.Tests;

namespace Gallean.Client.Tests;

public sealed class WorldAssetPreloadPlanTests
{
    [Test]
    public void InitialFeedbackUsesTheCurrentModAndOnlyTheFirstLeader()
    {
        ModId mod = new("test");
        UnitDefinitionId leader = new("ATK");
        AssetPreloadItem[] common = [.. WorldAssetPreloadPlan.InitialFeedback(mod, null)];
        AssetPreloadItem[] initial = [.. WorldAssetPreloadPlan.InitialFeedback(mod, leader)];

        Assert.That(common, Has.Length.EqualTo(3));
        Assert.That(initial, Has.Length.EqualTo(common.Length + 1 + AssetSoundKey.StackUnitResponse.VariantCount));
        Assert.That(initial.OfType<AssetPreloadItem.Sound>().All(item => item.Key.ModId == mod), Is.True);

        for (int i = 0; i < AssetSoundKey.StackUnitResponse.VariantCount; i++)
        {
            AssetSoundKey.StackUnitResponse key = new(leader, i) { ModId = mod };
            Assert.That(initial.Contains(new AssetPreloadItem.Sound(key)), Is.True);
        }
    }

    [Test]
    public void WorldPlanTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        AssetSpriteKey.Road road = new(AssetSpriteKey.RoadConnections.East | AssetSpriteKey.RoadConnections.West) { ModId = null };
        AssetSpriteKey.GroundBorder blendMask = new(
            AssetSpriteKey.GroundBorderSet.Mask,
            new AssetSpriteKey.GroundBorderShape.Edges(AssetSpriteKey.GroundBorderEdges.East),
            0) { ModId = null };
        AssetSpriteKey.GroundBorder coast = new(
            AssetSpriteKey.GroundBorderSet.Coast,
            new AssetSpriteKey.GroundBorderShape.Edges(AssetSpriteKey.GroundBorderEdges.West),
            0) { ModId = null };
        AssetSpriteKey.GroundBorder coastMask = new(
            AssetSpriteKey.GroundBorderSet.Mask,
            new AssetSpriteKey.GroundBorderShape.Edges(AssetSpriteKey.GroundBorderEdges.West),
            0) { ModId = null };
        AssetSpriteKey.Tree tree = new(WorldMapTerrain.Human, 0) { ModId = null };
        AssetAnimationKey.Crystal crystal = new(WorldResourceType.Gold) { ModId = null };
        AssetSpriteKey.Rod rod = new(WorldRace.Elf) { ModId = null };
        AssetAnimationKey.City city = new(1) { ModId = null };
        AssetAnimationKey.CityShadow cityShadow = new(2) { ModId = null };
        AssetAnimationKey.StackBoat boat = new(WorldRace.Neutral, AssetAnimationKey.StackUnitPose.Stop, 1) { ModId = null };
        AssetAnimationKey.StackBoatShadow boatShadowKey = new(WorldRace.Neutral, AssetAnimationKey.StackUnitPose.Stop, 1) { ModId = null };
        AssetSpriteKey.StackBanner banner = new(4) { ModId = null };
        AssetSpriteKey.CapitalBackground capitalBackground = new(WorldRace.Human, 0) { ModId = null };
        AssetAnimationKey.CapitalBackgroundOverlay capitalOverlay = new(WorldRace.Human, 0) { ModId = null };
        AssetAnimationKey.CapitalBuilding capitalBuilding = new(new WorldPlayerBuildingDefinitionId("G000BB0012")) { ModId = null };

        WorldRenderState state = new(
            Terrain: new WorldRenderState.MapTerrain(ModId: null, map,
                [
                    new WorldRenderState.MapTile(new WorldPosition(0, 0), new WorldRenderState.MapTileSurface.Ground(WorldMapTerrain.Human), RoadKey: null),
                    new WorldRenderState.MapTile(new WorldPosition(1, 0), new WorldRenderState.MapTileSurface.Water(), RoadKey: null),
                    new WorldRenderState.MapTile(new WorldPosition(2, 0), new WorldRenderState.MapTileSurface.Ground(WorldMapTerrain.Human), RoadKey: road)
                ],
                [WorldMapTerrain.Human],
                [
                    new WorldRenderState.MapTileBorder.Blend(new WorldPosition(0, 0), blendMask, WorldMapTerrain.Neutral),
                    new WorldRenderState.MapTileBorder.Coast(new WorldPosition(1, 0), coast, WorldMapTerrain.Human, coastMask)
                ]),
            FogTiles: [],
            MapObjects:
            [
                new WorldRenderState.MapTileFeature(new WorldPosition(0, 0), Depth: 0, tree),
                new WorldRenderState.ResourceNode(new WorldPosition(1, 0), Depth: 0, crystal),
                new WorldRenderState.Rod(new WorldPosition(2, 0), Depth: 0, rod),
                new WorldRenderState.Fortification(new WorldPosition(2, 0), Depth: 0, new WorldFootprint(new WorldPosition(2, 0), 1, 1), city),
                new WorldRenderState.ObjectShadow(new WorldPosition(2, 0), Depth: 0, new WorldFootprint(new WorldPosition(2, 0), 1, 1), cityShadow)
            ],
            Stacks:
            [
                new WorldRenderState.Stack(new WorldPosition(1, 0), Depth: 0, boat, boatShadowKey, AuraKey: null, banner, Opacity: 1.0)
            ],
            Minimap: new MinimapState(1, 1, [], []),
            Cursors: [],
            MapGrid: null,
            Reach: null,
            Highlights: new WorldRenderState.HighlightOverlay([]),
            SelectedPath: null,
            Animation: null,
            TerrainExpansion: null,
            ObjectiveMarkers: [], AmbientSounds: [],
            Clouds: []);

        CapitalSceneViewModel capitalScene = new(
            capitalBackground,
            [
                new CapitalSceneLayerViewModel(capitalBackground, AnimationKey: null, Building: null, IsConstructed: false),
                new CapitalSceneLayerViewModel(SpriteKey: null, capitalOverlay, Building: null, IsConstructed: false),
                new CapitalSceneLayerViewModel(SpriteKey: null, capitalBuilding, Building: null, IsConstructed: false)
            ]);

        AssetPreloadPlan plan = WorldAssetPreloadPlan.BuildWorld(state, capitalScene);

        Assert.That(plan, Is.EqualTo(new AssetPreloadPlan(
            [
                new AssetPreloadItem.Sprite(new AssetSpriteKey.Ground(WorldMapTerrain.Human) { ModId = null }),
                new AssetPreloadItem.Animation(new AssetAnimationKey.Water { ModId = null }),
                new AssetPreloadItem.Sprite(road),
                new AssetPreloadItem.Sprite(blendMask),
                new AssetPreloadItem.Sprite(coast),
                new AssetPreloadItem.Sprite(coastMask),
                new AssetPreloadItem.Sprite(tree),
                new AssetPreloadItem.Animation(crystal),
                new AssetPreloadItem.Sprite(rod),
                new AssetPreloadItem.Animation(city),
                new AssetPreloadItem.Animation(cityShadow),
                new AssetPreloadItem.Animation(boat),
                new AssetPreloadItem.Sprite(banner),
                new AssetPreloadItem.Animation(boatShadowKey),
                new AssetPreloadItem.Sprite(capitalBackground),
                new AssetPreloadItem.Animation(capitalOverlay),
                new AssetPreloadItem.Animation(capitalBuilding)
            ],
            [],
            [])));
    }

    [Test]
    public void ObjectsPlanTest()
    {
        AssetSpriteKey.Tree tree = new(WorldMapTerrain.Human, 0) { ModId = null };
        AssetAnimationKey.Crystal crystal = new(WorldResourceType.Gold) { ModId = null };
        AssetAnimationKey.City city = new(1) { ModId = null };
        AssetAnimationKey.CityShadow cityShadow = new(2) { ModId = null };
        AssetAnimationKey.StackBoat boat = new(WorldRace.Neutral, AssetAnimationKey.StackUnitPose.Stop, 1) { ModId = null };
        AssetAnimationKey.StackBoatShadow boatShadowKey = new(WorldRace.Neutral, AssetAnimationKey.StackUnitPose.Stop, 1) { ModId = null };
        AssetSpriteKey.StackBanner banner = new(4) { ModId = null };

        AssetPreloadPlan plan = WorldAssetPreloadPlan.BuildObjects(
        [
            new WorldRenderState.MapTileFeature(new WorldPosition(0, 0), Depth: 0, tree),
            new WorldRenderState.MapTileFeature(new WorldPosition(1, 0), Depth: 0, tree),
            new WorldRenderState.ResourceNode(new WorldPosition(1, 0), Depth: 0, crystal),
            new WorldRenderState.Fortification(new WorldPosition(2, 0), Depth: 0, new WorldFootprint(new WorldPosition(2, 0), 1, 1), city),
            new WorldRenderState.ObjectShadow(new WorldPosition(2, 0), Depth: 0, new WorldFootprint(new WorldPosition(2, 0), 1, 1), cityShadow),
            new WorldRenderState.Stack(new WorldPosition(1, 0), Depth: 0, boat, boatShadowKey, AuraKey: null, banner, Opacity: 1.0)
        ]);

        Assert.That(plan, Is.EqualTo(new AssetPreloadPlan(
            [
                new AssetPreloadItem.Sprite(tree),
                new AssetPreloadItem.Animation(crystal),
                new AssetPreloadItem.Animation(city),
                new AssetPreloadItem.Animation(cityShadow),
                new AssetPreloadItem.Animation(boat),
                new AssetPreloadItem.Sprite(banner),
                new AssetPreloadItem.Animation(boatShadowKey)
            ],
            [],
            [])));
    }

    [Test]
    public void CloudsPlanTest()
    {
        AssetPreloadPlan plan = WorldAssetPreloadPlan.BuildClouds(
        [
            new WorldRenderState.Cloud(new AssetAnimationKey.Cloud(1) { ModId = null }, FrameOffset: 0, HeightFraction: 0.25, PeriodSeconds: 60.0, Phase: 0.0, LeftToRight: true),
            new WorldRenderState.Cloud(new AssetAnimationKey.Cloud(2) { ModId = null }, FrameOffset: 3, HeightFraction: 0.5, PeriodSeconds: 90.0, Phase: 0.5, LeftToRight: false),
            new WorldRenderState.Cloud(new AssetAnimationKey.Cloud(1) { ModId = null }, FrameOffset: 5, HeightFraction: 0.75, PeriodSeconds: 120.0, Phase: 0.25, LeftToRight: true)
        ]);

        Assert.That(plan, Is.EqualTo(new AssetPreloadPlan(
            [
                new AssetPreloadItem.Animation(new AssetAnimationKey.Cloud(1) { ModId = null }),
                new AssetPreloadItem.Animation(new AssetAnimationKey.Cloud(2) { ModId = null })
            ],
            [],
            [])));
    }

    [Test]
    public void StackMovePlanTest()
    {
        AssetAnimationKey.StackUnit unit = new(new UnitDefinitionId("G000UU0001"), AssetAnimationKey.StackUnitPose.Move, Direction: 2) { ModId = null };
        AssetAnimationKey.StackUnitShadow shadow = new(new UnitDefinitionId("G000UU0001"), AssetAnimationKey.StackUnitPose.Move, Direction: 2) { ModId = null };
        AssetSpriteKey.StackBanner banner = new(4) { ModId = null };

        WorldRenderState.StackMove stackMove = new(
            new WorldStackId("Stack"),
            new AssetSoundKey.StackUnitMove(new UnitDefinitionId("G000UU0001"), Variant: 2) { ModId = null },
            banner,
            [
                new WorldRenderState.StackMoveStep(new WorldPosition(0, 0), Depth: 0, unit, shadow, AuraKey: null, TimeSpan.Zero),
                new WorldRenderState.StackMoveStep(new WorldPosition(1, 0), Depth: 0, unit, shadow, AuraKey: null, TimeSpan.FromMilliseconds(200))
            ],
            Opacity: 1.0,
            IsObjective: false,
            Highlight: null);

        AssetPreloadPlan plan = WorldAssetPreloadPlan.BuildAnimation(stackMove);

        Assert.That(plan, Is.EqualTo(new AssetPreloadPlan(
            [
                new AssetPreloadItem.Sprite(banner),
                new AssetPreloadItem.Animation(unit),
                new AssetPreloadItem.Animation(shadow)
            ],
            [new AssetPreloadItem.Sound(new AssetSoundKey.StackUnitMove(new UnitDefinitionId("G000UU0001"), Variant: 2) { ModId = null })],
            [])));
    }

    [Test]
    public void SpellCastPlanTest()
    {
        AssetAnimationKey.WorldSpellEffect layer = new(
            new WorldSpellDefinitionId("G000SS0008"),
            AssetAnimationKey.WorldSpellEffectLayer.Ground,
            Sublayer: 0) { ModId = null };

        WorldRenderState.SpellCast spellCast = new(
            new AssetSoundKey.WorldSpellCast(new WorldSpellDefinitionId("G000SS0008")) { ModId = null },
            new WorldPosition(0, 0),
            [new WorldRenderState.SpellCastLayer.Effect(layer, Depth: 1, FrameCount: 46)],
            SummonedStackId: null,
            FrameCount: 46,
            AnimationRate.Sprites);

        AssetPreloadPlan plan = WorldAssetPreloadPlan.BuildAnimation(spellCast);

        Assert.That(plan, Is.EqualTo(new AssetPreloadPlan(
            [new AssetPreloadItem.Animation(layer)],
            [new AssetPreloadItem.Sound(new AssetSoundKey.WorldSpellCast(new WorldSpellDefinitionId("G000SS0008")) { ModId = null })],
            [])));
    }

    [Test]
    public void StackDestroyPlanTest()
    {
        AssetAnimationKey.StackDestroyEffect key = new() { ModId = null };

        WorldRenderState.Effect stackDestroy = new(
            new AssetSoundKey.StackDestroy { ModId = null },
            new WorldPosition(0, 0),
            Depth: 1,
            key,
            FrameCount: 16);

        AssetPreloadPlan plan = WorldAssetPreloadPlan.BuildAnimation(stackDestroy);

        Assert.That(plan, Is.EqualTo(new AssetPreloadPlan(
            [new AssetPreloadItem.Animation(key)],
            [new AssetPreloadItem.Sound(new AssetSoundKey.StackDestroy { ModId = null })],
            [])));
    }

    [Test]
    public void StackCreatePlanTest()
    {
        AssetAnimationKey.StackCreateEffect key = new() { ModId = null };

        WorldRenderState.Effect stackCreate = new(
            new AssetSoundKey.StackCreate { ModId = null },
            new WorldPosition(0, 0),
            Depth: 1,
            key,
            FrameCount: 16);

        AssetPreloadPlan plan = WorldAssetPreloadPlan.BuildAnimation(stackCreate);

        Assert.That(plan, Is.EqualTo(new AssetPreloadPlan(
            [new AssetPreloadItem.Animation(key)],
            [new AssetPreloadItem.Sound(new AssetSoundKey.StackCreate { ModId = null })],
            [])));
    }

    [Test]
    public void StackOwnerChangePlanTest()
    {
        AssetAnimationKey.StackOwnerChangeEffect key = new() { ModId = null };

        WorldRenderState.Effect stackOwnerChange = new(
            SoundKey: null,
            new WorldPosition(0, 0),
            Depth: 1,
            key,
            FrameCount: 26);

        AssetPreloadPlan plan = WorldAssetPreloadPlan.BuildAnimation(stackOwnerChange);

        Assert.That(plan, Is.EqualTo(new AssetPreloadPlan([new AssetPreloadItem.Animation(key)], [], [])));
    }

    [Test]
    public void MountainRemovePlanTest()
    {
        AssetAnimationKey.MountainRemoveEffect key = new(5) { ModId = null };

        WorldRenderState.Effect mountainRemove = new(
            SoundKey: null,
            new WorldPosition(0, 0),
            Depth: 1,
            key,
            FrameCount: 16);

        AssetPreloadPlan plan = WorldAssetPreloadPlan.BuildAnimation(mountainRemove);

        Assert.That(plan, Is.EqualTo(new AssetPreloadPlan([new AssetPreloadItem.Animation(key)], [], [])));
    }
}
