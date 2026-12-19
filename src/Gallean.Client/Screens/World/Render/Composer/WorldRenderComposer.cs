using System.Collections.Immutable;
using System.Globalization;
using Avalonia.Media;
using Gallean.Common;
using Gallean.Engine;
using static Gallean.Client.WorldRenderState;

namespace Gallean.Client;

internal sealed partial class WorldRenderComposer(
    IGameDefinitionProvider definitions,
    IGameScenarioProvider scenario,
    IAssetMetadataProvider assets)
{
    private const double CursorScaleSmall = 1.0;
    private const double CursorScaleLarge = 1.3;

    private readonly Part<AmbientSounds.Input, IReadOnlyList<AmbientSound>> ambientSoundsPart = new(input => AmbientSounds.Build(input, definitions.ModId));
    private readonly Part<Bags.Input, IReadOnlyList<MapObject>> bagsPart = new(input => Bags.Build(input, definitions.ModId));
    private readonly Part<Clouds.Input, IReadOnlyList<Cloud>> cloudsPart = new(input => Clouds.Build(input, definitions.ModId));
    private readonly Part<Fog.Input, IReadOnlyList<FogTile>> fogPart = new(Fog.Build);
    private readonly Part<Fortifications.Input, IReadOnlyList<MapObject>> fortificationsPart = new(input => Fortifications.Build(input, assets, definitions.ModId));
    private readonly Part<Landmarks.Input, IReadOnlyList<MapObject>> landmarksPart = new(input => Landmarks.Build(input, definitions.ModId));
    private readonly Part<MapFeatures.Input, IReadOnlyList<MapObject>> mapFeaturesPart = new(input => MapFeatures.Build(input, definitions.ModId));
    private readonly Part<MapGrid.Input, MapGridOverlay> mapGridPart = new(MapGrid.Build);
    private readonly Part<MapObjects.Input, IReadOnlyList<MapObject>> mapObjectsPart = new(MapObjects.Build);
    private readonly Part<Minimap.Input, MinimapState> minimapPart = new(Minimap.Build);
    private readonly Part<Mountains.Input, IReadOnlyList<MapObject>> mountainsPart = new(input => Mountains.Build(input, definitions.ModId));
    private readonly Part<Objectives.Input, IReadOnlyList<ObjectiveMarker>> objectivesPart = new(Objectives.Build);
    private readonly Part<ResourceNodes.Input, IReadOnlyList<MapObject>> resourceNodesPart = new(input => ResourceNodes.Build(input, definitions.ModId));
    private readonly Part<Rods.Input, IReadOnlyList<MapObject>> rodsPart = new(input => Rods.Build(input, definitions.ModId));
    private readonly Part<Sites.Input, IReadOnlyList<MapObject>> sitesPart = new(input => Sites.Build(input, assets, definitions.ModId));
    private readonly Part<Stacks.Input, IReadOnlyList<MapObject>> stacksPart = new(input => Stacks.Build(input, definitions, assets));
    private readonly Part<Terrain.Input, MapTerrain> terrainPart = new(input => Terrain.Build(input, definitions.ModId));
    private readonly Part<Tombs.Input, IReadOnlyList<MapObject>> tombsPart = new(input => Tombs.Build(input, definitions.ModId));

    private WorldAnimation? currentAnimation;
    private WorldAnimationState? currentAnimationState;
    private WorldRenderState? previousState;
    private (WorldPathSelection Selection, PathOverlay Overlay)? lastPathOverlay;

    public WorldRenderState Compose(WorldRenderRequest request)
    {
        WorldState state = request.State;
        WorldPlan plan = WorldPlan.For(state);
        WorldVisibility visibility = WorldVisibility.Create(state, request.ViewPlayerId, request.FogEnabled);
        PlayerRaces playerRaces = PlayerRaces.Create(state.Players);
        ImmutableArray<WorldObjective> objectives = plan.GetObjectives(scenario, request.ViewPlayerId);
        WorldAnimation? animation = ResolveAnimation(request, objectives);
        WorldStackId? animatedStackId = animation?.Accept(WorldAnimationStackVisitor.Instance, Empty.Value);

        MapTerrain terrain = terrainPart.Resolve(new Terrain.Input(state.Map));
        TerrainExpansionAnimation? terrainExpansion = ResolveTerrainExpansion(terrain);
        IReadOnlyList<Cloud> clouds = cloudsPart.Resolve(new Clouds.Input(state.Map.Width, state.Map.Height));
        IReadOnlyList<FogTile> fogTiles = fogPart.Resolve(new Fog.Input(visibility));
        IReadOnlyList<MapObject> landmarks = landmarksPart.Resolve(new Landmarks.Input(state.Landmarks, state.Map, visibility));
        IReadOnlyList<MapObject> mountains = mountainsPart.Resolve(new Mountains.Input(state.Mountains, visibility));
        IReadOnlyList<MapObject> sites = sitesPart.Resolve(new Sites.Input(state.Sites, visibility));
        IReadOnlyList<MapObject> mapFeatures = mapFeaturesPart.Resolve(new MapFeatures.Input(state.Map, visibility));
        IReadOnlyList<MapObject> resourceNodes = resourceNodesPart.Resolve(new ResourceNodes.Input(state.ResourceNodes, visibility));
        IReadOnlyList<MapObject> rods = rodsPart.Resolve(new Rods.Input(state.Rods, playerRaces, visibility));
        IReadOnlyList<MapObject> tombs = tombsPart.Resolve(new Tombs.Input(state.Tombs, state.Map, visibility));
        IReadOnlyList<MapObject> bags = bagsPart.Resolve(new Bags.Input(state.Bags, state.Map, visibility));
        IReadOnlyList<MapObject> fortifications = fortificationsPart.Resolve(new Fortifications.Input(state.Fortifications, playerRaces, visibility));
        IReadOnlyList<MapObject> stacks = stacksPart.Resolve(new Stacks.Input(state.Stacks, state.Subraces, state.Fortifications, playerRaces, state.Map, visibility, request.ViewPlayerId, animatedStackId));
        IReadOnlyList<MapObject> mapObjects = mapObjectsPart.Resolve(new MapObjects.Input(landmarks, mountains, sites, mapFeatures, resourceNodes, rods, tombs, bags, fortifications));
        IReadOnlyList<ObjectiveMarker> objectiveMarkers = objectivesPart.Resolve(new Objectives.Input(objectives, visibility, animatedStackId));
        IReadOnlyList<AmbientSound> ambientSounds = ambientSoundsPart.Resolve(new AmbientSounds.Input(state.Fortifications, state.Landmarks, state.Sites, state.ResourceNodes, playerRaces, visibility));
        MinimapState minimap = minimapPart.Resolve(new Minimap.Input(state.Map, state.Fortifications, state.Sites, state.ResourceNodes, state.Stacks, playerRaces, visibility, request.ViewPlayerId, request.FogEnabled));

        MapGridOverlay? mapGrid = null;

        if (request.MapGridEnabled)
        {
            mapGrid = mapGridPart.Resolve(new MapGrid.Input(state.Map));
        }

        ReachOverlay? reach = null;
        List<Highlight> highlights = [];

        highlights.AddRange(BuildRiotHighlights(state.Fortifications, fortifications));
        highlights.AddRange(BuildSabotageHighlights(state.Sites, sites));

        if (animation is not (StackBattle or BattleTransition))
        {
            reach = BuildReachOverlay(request, animatedStackId);
            highlights.AddRange(BuildCursorHighlights(request, plan, stacks, fortifications, animatedStackId));
            highlights.AddRange(BuildObjectHighlights(request, plan, mapObjects, stacks, highlights));
        }

        HighlightOverlay highlightOverlay = new(highlights);

        PathOverlay? selectedPathOverlay = BuildSelectedPathOverlay(request, animatedStackId);
        IReadOnlyList<Cursor> cursors = BuildCursors(request, visibility, plan, definitions, selectedPathOverlay);

        WorldRenderState world = BuildWorld(
            terrain,
            mapObjects,
            stacks,
            animation,
            terrainExpansion,
            clouds,
            fogTiles,
            objectiveMarkers,
            ambientSounds,
            cursors,
            mapGrid,
            reach,
            highlightOverlay,
            selectedPathOverlay,
            minimap);

        previousState = world;

        return world;
    }

    private WorldRenderState BuildWorld(
        MapTerrain terrain,
        IReadOnlyList<MapObject> mapObjects,
        IReadOnlyList<MapObject> stacks,
        WorldAnimation? animation,
        TerrainExpansionAnimation? terrainExpansion,
        IReadOnlyList<Cloud> clouds,
        IReadOnlyList<FogTile> fogTiles,
        IReadOnlyList<ObjectiveMarker> objectiveMarkers,
        IReadOnlyList<AmbientSound> ambientSounds,
        IReadOnlyList<Cursor> cursors,
        MapGridOverlay? mapGrid,
        ReachOverlay? reach,
        HighlightOverlay highlights,
        PathOverlay? selectedPath,
        MinimapState minimap)
    {
        if (previousState is not null &&
            ReferenceEquals(previousState.Terrain, terrain) &&
            ReferenceEquals(previousState.MapObjects, mapObjects) &&
            ReferenceEquals(previousState.Stacks, stacks) &&
            ReferenceEquals(previousState.Animation, animation) &&
            ReferenceEquals(previousState.TerrainExpansion, terrainExpansion) &&
            ReferenceEquals(previousState.Clouds, clouds) &&
            ReferenceEquals(previousState.FogTiles, fogTiles) &&
            ReferenceEquals(previousState.ObjectiveMarkers, objectiveMarkers) &&
            ReferenceEquals(previousState.AmbientSounds, ambientSounds) &&
            ReferenceEquals(previousState.Minimap, minimap) &&
            cursors.SequenceEqual(previousState.Cursors) &&
            ReferenceEquals(previousState.MapGrid, mapGrid) &&
            previousState.Reach == reach &&
            previousState.Highlights == highlights &&
            previousState.SelectedPath == selectedPath)
        {
            return previousState;
        }
        else
        {
            return new WorldRenderState(
                terrain,
                mapObjects,
                stacks,
                animation,
                terrainExpansion,
                clouds,
                fogTiles,
                objectiveMarkers,
                ambientSounds,
                cursors,
                mapGrid,
                reach,
                highlights,
                selectedPath,
                minimap);
        }
    }

    private WorldAnimation? ResolveAnimation(WorldRenderRequest request, ImmutableArray<WorldObjective> objectives)
    {
        if (request.Animation is null)
        {
            currentAnimationState = null;
            currentAnimation = null;

            return null;
        }

        if (!ReferenceEquals(request.Animation, currentAnimationState))
        {
            currentAnimationState = request.Animation;
            currentAnimation = request.Animation switch
            {
                WorldAnimationState.StackMove data => AnimationBuilder.BuildStackMove(
                    request.State.Stacks,
                    request.State.Subraces,
                    request.State.Map,
                    definitions,
                    assets,
                    data.StackId,
                    data.Steps,
                    objectives.Any(objective => objective.StackId == data.StackId),
                    request.Cursor.StackId == data.StackId ? Theme.World.Highlight.SelectedColor : null),
                WorldAnimationState.StackDestroy data => AnimationBuilder.BuildStackDestroy(definitions, assets, data.Position, data.LeaderDefinitionId),
                WorldAnimationState.StackRemove data => AnimationBuilder.BuildStackRemove(definitions, assets, data.Position, data.LeaderDefinitionId),
                WorldAnimationState.StackCreate data => AnimationBuilder.BuildStackCreate(assets, data.Position, definitions.ModId),
                WorldAnimationState.StackOwnerChange data => AnimationBuilder.BuildStackOwnerChange(assets, data.Position, definitions.ModId),
                WorldAnimationState.MountainRemove data => AnimationBuilder.BuildMountainRemove(assets, data.Center, data.Radius, definitions.ModId),
                WorldAnimationState.Pause data => new Pause(data.Duration),
                WorldAnimationState.StackBattle data => AnimationBuilder.BuildStackBattle(assets, data.Position, definitions.ModId),
                WorldAnimationState.BattleStart data => new BattleTransition(data.Position, BattleTransitionType.In),
                WorldAnimationState.BattleEnd data => new BattleTransition(data.Position, BattleTransitionType.Out),
                WorldAnimationState.SpellCast data => AnimationBuilder.BuildSpellCast(
                    request.State.Stacks,
                    request.State.Subraces,
                    request.State.Map,
                    definitions,
                    assets,
                    data.SpellId,
                    data.Position,
                    data.SummonedStackId,
                    data.Rate)
            };
        }

        return currentAnimation;
    }

    private TerrainExpansionAnimation? ResolveTerrainExpansion(MapTerrain terrain)
    {
        TerrainExpansionAnimation? previous = previousState?.TerrainExpansion;

        if (previousState is not null && !ReferenceEquals(previousState.Terrain, terrain))
        {
            TerrainExpansionBuilder builder = new(previousState.Terrain.Map, terrain.Map, definitions.ModId);

            return builder.Build() ?? previous;
        }
        else
        {
            return previous;
        }
    }

    private static IReadOnlyList<Cursor> BuildCursors(
        WorldRenderRequest request,
        WorldVisibility visibility,
        WorldPlan plan,
        IGameDefinitionProvider definitions,
        PathOverlay? path)
    {
        List<Cursor> cursors = [];

        if (request.Cursor.Action is not null)
        {
            cursors.AddRange(BuildActionCursors(request, visibility));
        }
        else
        {
            cursors.AddRange(BuildHoverCursors(request, visibility, plan, definitions, path));
        }

        return [.. cursors.OrderBy(cursor => cursor.Depth)];
    }

    private static double GetCursorScale(WorldStack? stack, IGameDefinitionProvider definitions)
    {
        if (stack is not null)
        {
            (WorldUnit _, GridPosition _, UnitDefinition leaderDefinition) = stack.GetLeader(definitions);

            if (leaderDefinition.IsLarge)
            {
                return CursorScaleLarge;
            }
            else
            {
                return CursorScaleSmall;
            }
        }
        else
        {
            return CursorScaleSmall;
        }
    }

    private static IReadOnlyList<Cursor> BuildActionCursors(WorldRenderRequest request, WorldVisibility visibility)
    {
        WorldPosition? position = request.Cursor.HoverTile;

        if (position is not null &&
            request.State.Map.IsValidPosition(position.Value) &&
            visibility.IsRevealed(position.Value))
        {
            return
            [
                new Cursor(
                    position.Value,
                    GetDepth(position.Value, Layer.TileHighlight),
                    Theme.World.SpellCursorInnerColor,
                    Theme.World.SpellCursorOuterColor,
                    CursorScaleSmall)
            ];
        }
        else
        {
            return [];
        }
    }

    private static IReadOnlyList<Cursor> BuildHoverCursors(
        WorldRenderRequest request,
        WorldVisibility visibility,
        WorldPlan plan,
        IGameDefinitionProvider definitions,
        PathOverlay? path)
    {
        WorldStack? selected = null;

        if (request.Cursor.StackId is not null)
        {
            request.State.Stacks.TryGetValue(request.Cursor.StackId.Value, out selected);
        }

        PathStep? destination = path?.Steps[^1];
        List<Cursor> cursors = [];

        if (request.Cursor.HoverObject is { } hoverObject &&
            request.State.Map.IsValidPosition(hoverObject) &&
            visibility.IsRevealed(hoverObject) &&
            hoverObject != selected?.Position &&
            hoverObject != destination?.Position)
        {
            WorldStack? hoverStack = plan.GetStackAt(hoverObject);

            cursors.Add(new Cursor(
                hoverObject,
                GetDepth(hoverObject, Layer.SymbolStackHighlight),
                Theme.World.HoverCursorInnerColor,
                Theme.World.HoverCursorOuterColor,
                GetCursorScale(hoverStack, definitions)));
        }

        if (selected is not null &&
            selected.OwnerId == request.ViewPlayerId &&
            request.Cursor.HoverTarget is { } hoverTarget &&
            request.State.Map.IsValidPosition(hoverTarget) &&
            visibility.IsRevealed(hoverTarget) &&
            !plan.IsObstacleAt(hoverTarget) &&
            hoverTarget != selected.Position &&
            hoverTarget != destination?.Position &&
            hoverTarget != request.Cursor.HoverObject)
        {
            WorldStack? targetStack = plan.GetStackAt(hoverTarget);
            Layer layer = targetStack is null ? Layer.TileHighlight : Layer.SymbolStackHighlight;

            cursors.Add(new Cursor(
                hoverTarget,
                GetDepth(hoverTarget, layer),
                Theme.World.HoverCursorInnerColor,
                Theme.World.HoverCursorOuterColor,
                GetCursorScale(targetStack, definitions)));
        }

        if (destination is not null && visibility.IsRevealed(destination.Position))
        {
            WorldStack? stack = plan.GetStackAt(destination.Position);
            Layer layer = stack is null ? Layer.TileHighlight : Layer.SymbolStackHighlight;

            cursors.Add(new Cursor(
                destination.Position,
                GetDepth(destination.Position, layer),
                destination.InnerColor,
                destination.OuterColor,
                GetCursorScale(stack, definitions)));
        }

        return cursors;
    }

    private static IReadOnlyList<Highlight> BuildRiotHighlights(
        ImmutableSortedDictionary<WorldFortificationId, WorldFortification> fortifications,
        IReadOnlyList<MapObject> fortificationObjects)
    {
        List<Highlight> highlights = [];

        foreach (WorldFortification fortification in fortifications.Values)
        {
            if (fortification is WorldCity { RiotTurns: > 0 })
            {
                foreach (MapObject item in fortificationObjects)
                {
                    if (item is Fortification target && target.Footprint == fortification.Footprint)
                    {
                        highlights.Add(new Highlight(target, Theme.World.Highlight.RiotColor));
                    }
                }
            }
        }

        return highlights;
    }

    private static IReadOnlyList<Highlight> BuildSabotageHighlights(
        ImmutableSortedDictionary<WorldSiteId, WorldSite> sites,
        IReadOnlyList<MapObject> siteObjects)
    {
        List<Highlight> highlights = [];

        foreach (WorldSite site in sites.Values)
        {
            if (site is WorldMarketSite { SabotageTurns: > 0 })
            {
                foreach (MapObject item in siteObjects)
                {
                    if (item is Site target && target.Footprint == site.Footprint)
                    {
                        highlights.Add(new Highlight(target, Theme.World.Highlight.RiotColor));
                    }
                }
            }
        }

        return highlights;
    }

    private static IReadOnlyList<Highlight> BuildCursorHighlights(
        WorldRenderRequest request,
        WorldPlan plan,
        IReadOnlyList<MapObject> stacks,
        IReadOnlyList<MapObject> fortifications,
        WorldStackId? animatedStackId)
    {
        WorldCursor cursor = request.Cursor;
        List<Highlight> highlights = [];
        WorldStack? selected = null;

        if (!request.IsPlayingEvent &&
            cursor.StackId is not null &&
            cursor.StackId != animatedStackId)
        {
            selected = request.State.Stacks.GetValueOrDefault(cursor.StackId.Value);
        }

        if (selected is not null)
        {
            MapObject? target = FindStackObject(selected.Position);

            if (target is not null)
            {
                Color color = selected.MovementPoints > 0 ? Theme.World.Highlight.SelectedColor : Theme.World.Highlight.ExhaustedColor;

                highlights.Add(new Highlight(target, color));
            }
        }

        WorldPosition? hostileTarget = null;

        if (!request.IsPlayingEvent || cursor.StackId == animatedStackId)
        {
            hostileTarget = cursor.Path?.Encounter?.Accept(HostileEncounterVisitor.Instance, Empty.Value);
        }

        if (hostileTarget is not null)
        {
            MapObject? target = FindFortificationObject(hostileTarget.Value) ?? FindStackObject(hostileTarget.Value);

            if (target is not null)
            {
                highlights.Add(new Highlight(target, Theme.World.Highlight.HostileColor));
            }
        }

        return highlights;

        MapObject? FindStackObject(WorldPosition position)
        {
            foreach (MapObject item in stacks)
            {
                if (item is Stack or CityShield && item.Position == position)
                {
                    return item;
                }
            }

            return null;
        }

        MapObject? FindFortificationObject(WorldPosition position)
        {
            WorldFortification? fortification = plan.GetFortificationAt(position);

            if (fortification is not null)
            {
                foreach (MapObject item in fortifications)
                {
                    if (item is Fortification data && data.Footprint == fortification.Footprint)
                    {
                        return data;
                    }
                }
            }

            return null;
        }
    }

    private static IReadOnlyList<Highlight> BuildObjectHighlights(
        WorldRenderRequest request,
        WorldPlan plan,
        IReadOnlyList<MapObject> mapObjects,
        IReadOnlyList<MapObject> stacks,
        IReadOnlyList<Highlight> otherHighlights)
    {
        List<Highlight> highlights = [];

        if (request.ObjectHighlightEnabled)
        {
            IReadOnlyList<MapObject> items = [.. mapObjects, .. stacks];

            foreach (MapObject item in items)
            {
                if (HasObjectHighlight(item, plan) && !IsHighlighted(item))
                {
                    highlights.Add(new Highlight(item, GetObjectHighlightColor(item, request.ViewPlayerId, plan)));
                }
            }
        }

        return highlights;

        bool IsHighlighted(MapObject item)
        {
            foreach (Highlight highlight in otherHighlights)
            {
                if (highlight.Target == item)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private static Color GetObjectHighlightColor(MapObject item, WorldPlayerId viewPlayerId, WorldPlan plan)
    {
        WorldStack? stack = null;

        if (item is Stack or CityShield)
        {
            stack = plan.GetStackAt(item.Position);
        }

        if (stack is null)
        {
            return Theme.World.Highlight.ObjectColor;
        }
        else if (stack.OwnerId == viewPlayerId)
        {
            return Theme.World.Highlight.OwnedColor;
        }
        else
        {
            return Theme.World.Highlight.HostileColor;
        }
    }

    private static bool HasObjectHighlight(MapObject item, WorldPlan plan)
    {
        return item switch
        {
            Fortification fortification => !plan.IsObstacleAt(fortification.Position),
            Site => true,
            ResourceNode => true,
            Bag => true,
            Stack => true,
            CityShield => true,
            MapTileFeature => false,
            Landmark => false,
            ObjectShadow => false,
            Mountain => false,
            MountainCloud => false,
            LocationBanner => false,
            RuinBanner => false,
            Rod => false,
            Tomb => false
        };
    }

    private static ReachOverlay? BuildReachOverlay(WorldRenderRequest request, WorldStackId? animatedStackId)
    {
        WorldCursor cursor = request.Cursor;

        if (cursor.Action is not null &&
            cursor.Action.TargetPositions.Count > 0)
        {
            return new ReachOverlay(cursor.Action.TargetPositions);
        }
        else if (cursor.HoverArea.Count > 0)
        {
            return new ReachOverlay(cursor.HoverArea);
        }
        else if (request.ReachHighlightEnabled &&
                 !request.IsPlayingEvent &&
                 cursor.StackId is not null &&
                 cursor.StackId != animatedStackId &&
                 cursor.Action is null &&
                 cursor.ReachablePositions.Count > 0)
        {
            WorldStack? stack = request.State.Stacks.GetValueOrDefault(cursor.StackId.Value);

            if (stack is not null)
            {
                return new ReachOverlay([stack.Position, .. cursor.ReachablePositions]);
            }
        }

        return null;
    }

    private PathOverlay? BuildSelectedPathOverlay(WorldRenderRequest request, WorldStackId? animatedStackId)
    {
        WorldCursor cursor = request.Cursor;
        WorldPathSelection? selection = cursor.Path;

        if (selection is not null &&
            cursor.Action is null &&
            cursor.StackId is not null &&
            (!request.IsPlayingEvent || cursor.StackId == animatedStackId) &&
            request.State.Stacks.TryGetValue(cursor.StackId.Value, out WorldStack? stack))
        {
            if (lastPathOverlay is { } cached &&
                ReferenceEquals(selection, cached.Selection) &&
                stack.Position == cached.Overlay.Origin)
            {
                return cached.Overlay;
            }

            IReadOnlyList<PathStep> steps = BuildPathSteps(selection);

            if (steps.Count > 0)
            {
                PathOverlay overlay = new(stack.Position, steps);
                lastPathOverlay = (selection, overlay);

                return overlay;
            }
        }

        return null;
    }

    private static IReadOnlyList<PathStep> BuildPathSteps(WorldPathSelection selection)
    {
        WorldPosition? hostileTarget = selection.Encounter?.Accept(HostileEncounterVisitor.Instance, Empty.Value);
        Color innerColor;
        Color outerColor;

        if (hostileTarget is null)
        {
            innerColor = Theme.World.Path.ValidInnerColor;
            outerColor = Theme.World.Path.ValidOuterColor;
        }
        else
        {
            innerColor = Theme.World.Path.AttackInnerColor;
            outerColor = Theme.World.Path.AttackOuterColor;
        }

        List<PathStep> steps = [];
        int totalCost = 0;

        foreach (WorldPathSegment segment in selection.Path.Segments)
        {
            Color stepInnerColor;
            Color stepOuterColor;

            if (segment.Turn > 0)
            {
                stepInnerColor = Theme.World.Path.UnreachedInnerColor;
                stepOuterColor = Theme.World.Path.UnreachedOuterColor;
            }
            else
            {
                stepInnerColor = innerColor;
                stepOuterColor = outerColor;
            }

            totalCost += segment.Cost;
            steps.Add(new PathStep(segment.End, stepInnerColor, stepOuterColor, FormatCost(totalCost)));
        }

        foreach (WorldPathSegment segment in selection.Remainder.Segments)
        {
            totalCost += segment.Cost;

            if (segment.Turn > 0)
            {
                steps.Add(new PathStep(segment.End, Theme.World.Path.UnreachedInnerColor, Theme.World.Path.UnreachedOuterColor, FormatCost(totalCost)));
            }
            else if (segment.End == hostileTarget)
            {
                steps.Add(new PathStep(segment.End, Theme.World.Path.AttackInnerColor, Theme.World.Path.AttackOuterColor, FormatCost(totalCost)));
            }
            else if (selection.Encounter is WorldPathEncounter.Site or WorldPathEncounter.Rod && segment.End == selection.Destination.Position)
            {
                steps.Add(new PathStep(segment.End, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, FormatCost(totalCost)));
            }
            else
            {
                steps.Add(new PathStep(segment.End, Theme.World.Path.UnreachedInnerColor, Theme.World.Path.UnreachedOuterColor, FormatCost(totalCost)));
            }
        }

        return steps;
    }

    private static string FormatCost(int cost)
    {
        return cost.ToString(CultureInfo.InvariantCulture);
    }

    private static bool IsObjectVisible(WorldVisibility visibility, WorldPosition position)
    {
        return IsObjectVisible(visibility, new WorldFootprint(position, 1, 1));
    }

    private static bool IsObjectVisible(WorldVisibility visibility, WorldFootprint footprint)
    {
        WorldPosition topLeft = footprint.TopLeft;
        WorldPosition bottomRight = new(topLeft.X + footprint.Width - 1, topLeft.Y + footprint.Height - 1);
        int edgePadding = Math.Max(footprint.Width, footprint.Height) + 1;

        bool onEdge = topLeft.X < edgePadding ||
                      topLeft.Y < edgePadding ||
                      bottomRight.X >= visibility.Width - edgePadding ||
                      bottomRight.Y >= visibility.Height - edgePadding;

        if (onEdge && !visibility.IsAnyRevealed(footprint))
        {
            return false;
        }

        const int isometricPadding = 7;

        for (int y = topLeft.Y - isometricPadding; y < topLeft.Y + footprint.Height; y++)
        {
            for (int x = topLeft.X - isometricPadding; x < topLeft.X + footprint.Width; x++)
            {
                if (visibility.IsRevealed(new WorldPosition(x, y)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int GetDepth(WorldPosition position, Layer layer)
    {
        return GetLayerDepth(GetTileDepth(position), layer);
    }

    private static int GetFootprintDepth(WorldFootprint footprint, Layer layer)
    {
        WorldPosition topLeft = footprint.TopLeft;
        WorldPosition bottomRight = new(topLeft.X + footprint.Width - 1, topLeft.Y + footprint.Height - 1);

        return GetLayerDepth((GetTileDepth(topLeft) + GetTileDepth(bottomRight)) / 2, layer);
    }

    private static int GetLayerDepth(int tileDepth, Layer layer)
    {
        int value = (int)layer;

        return value + ((tileDepth + ((value >> 9) << 8)) << 9);
    }

    private static int GetTileDepth(WorldPosition position)
    {
        return position.X + position.Y;
    }
}
