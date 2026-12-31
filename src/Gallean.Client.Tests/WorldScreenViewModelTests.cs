using System.Text;
using Gallean.Configuration;
using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;
using Gallean.Tests.Common;
using SkiaSharp;

namespace Gallean.Client.Tests;

public sealed class WorldScreenViewModelTests
{
    private sealed class TestAssetPreloader : IAssetPreloader
    {
        private readonly TaskCompletionSource<IDisposable> initialCompleted = new();

        public List<string> Actions { get; } = [];

        public Task<IDisposable> PreloadAsync(IEnumerable<AssetPreloadItem> items)
        {
            Actions.Add("Preload");

            return initialCompleted.Task;
        }

        public void CompleteInitial()
        {
            initialCompleted.SetResult(new CleanupList());
        }
    }

    private sealed class TestAudioPlayer : IAudioPlayer
    {
        public List<string> Actions { get; } = [];
        public float SoundVolume { get; set; }
        public float MusicVolume { get; set; }

        public IAudioPlayback? PlaySound(AssetSoundKey key)
        {
            Actions.Add($"Sound:{key.CanonicalId}");

            return null;
        }

        public IMusicPlayback? PlayMusic(MusicQueue queue, MusicPosition position)
        {
            Actions.Add($"Music:{string.Join(',', queue.Tracks.Select(track => track.CanonicalId))}");

            return new RecordingPlayback(string.Join(',', queue.Tracks.Select(track => track.CanonicalId)), Actions);
        }

        public IAudioPlayback? PlayVoice(AssetSoundKey key)
        {
            Actions.Add($"Voice:{key.CanonicalId}");

            return new RecordingPlayback(key.CanonicalId, Actions);
        }

        public IAmbientAudioPlayback? PlayAmbientSound(AssetSoundKey key, float volume, float pan)
        {
            return null;
        }
    }

    private sealed class RecordingPlayback(string name, List<string> actions) : IMusicPlayback
    {
        public MusicPosition Position => MusicPosition.Start;

        public void Stop()
        {
            actions.Add($"Stop:{name}");
        }
    }

    private static IReadOnlyList<string> FormatLines(IReadOnlyList<TextSpans> lines)
    {
        List<string> rows = [];

        foreach (TextSpans line in lines)
        {
            rows.Add(line.Text);
        }

        return rows;
    }

    private static IReadOnlyList<WorldThiefActionType> FormatThiefActions(ThiefActionScreenViewModel screen)
    {
        List<WorldThiefActionType> types = [];

        foreach (ThiefActionItemViewModel action in screen.Actions)
        {
            types.Add(action.Type);
        }

        return types;
    }

    private static List<string> FormatStackItems(IEnumerable<WorldStackItemViewModel> items)
    {
        List<string> rows = [];

        foreach (WorldStackItemViewModel item in items)
        {
            string selection = item.IsSelected ? "selected" : "-";
            string finished = item.IsFinished ? "finished" : "-";
            string fortification = item.IsInFortification ? "fortification" : "-";
            rows.Add($"{item.StackId.Value} | {item.PortraitKey} | {item.LeaderName} | level {item.Level} | {item.MovementPoints} / {item.MaxMovementPoints} | {selection} | {finished} | {fortification}");
        }

        return rows;
    }

    private static List<string> FormatExchangeTargets(IEnumerable<ExchangeTargetItemViewModel> targets)
    {
        List<string> rows = [];

        foreach (ExchangeTargetItemViewModel target in targets)
        {
            rows.Add($"{target.StackId.Value} | {target.PortraitKey} | {target.Name} | {target.LevelText} | {string.Join(", ", target.UnitPortraitKeys)}");
        }

        return rows;
    }

    private static List<string> FormatReach(WorldMap map, WorldRenderState.ReachOverlay overlay)
    {
        List<string> rows = [];

        for (int y = 0; y < map.Height; y++)
        {
            StringBuilder row = new();

            for (int x = 0; x < map.Width; x++)
            {
                row.Append(overlay.Tiles.Contains(new WorldPosition(x, y)) ? '*' : '.');
            }

            rows.Add(row.ToString());
        }

        return rows;
    }

    private static List<string> FormatHighlights(WorldRenderState.HighlightOverlay overlay)
    {
        List<string> rows = [];

        foreach (WorldRenderState.Highlight highlight in overlay.Items)
        {
            rows.Add($"{highlight.Target.GetType().Name} {highlight.Target.Position.X},{highlight.Target.Position.Y} | {highlight.Color}");
        }

        return rows;
    }

    private static WorldRenderState BuildWorldState(WorldScreenViewModel world)
    {
        IAssetMetadataProvider metadata = new TestMetadataProviderBuilder()
            .WithAnimation(
                new AssetAnimationKey.StackBattleEffect { ModId = null },
                new AssetAnimationMetadata(FrameCount: 17, Width: 86, Height: 67, OffsetX: -43, OffsetY: -34, TriggerFrame: null, SecondTriggerFrame: null))
            .Build();

        return new WorldRenderComposer(world.GameModel.Definitions, GameScenarioProvider.Empty, metadata).Compose(world.RenderRequest);
    }

    [Test]
    public async Task StartBattleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleUnitDefinition("Unit_Stack1", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6
        };
        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("Unit_Stack2", maxHitpoints: 10, initiative: 50, damage: 5) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6
        };
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .AddUnit(defender)
            .Build();

        WorldStack stack1 = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 10, 3, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        WorldStack stack2 = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("defender"), defender.Id, 10, 4, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(defender)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack1)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack2)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        TestAssetPreloader preloader = new();

        TestAssetProviderBuilder assetBuilder = new();
        Sprite unitSprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation unitAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [unitSprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => unitSprite, long.MaxValue)
            .ResolveAnimation(_ => unitAnimation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).WithAssetPreloader(preloader).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(2, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(2, 0), 1054, Theme.World.Path.AttackInnerColor, Theme.World.Path.AttackOuterColor, 1.0)],
            Highlights = new WorldRenderState.HighlightOverlay(
            [
                new WorldRenderState.Highlight(
                    new WorldRenderState.Stack(
                        Position: new WorldPosition(0, 0),
                        Depth: 391,
                        AssetKey: new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Stop, 7) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        BannerKey: new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                        Opacity: 1.0),
                    Theme.World.Highlight.SelectedColor),
                new WorldRenderState.Highlight(
                    new WorldRenderState.Stack(
                        Position: new WorldPosition(2, 0),
                        Depth: 1415,
                        AssetKey: new AssetAnimationKey.StackUnit(defender.Id, AssetAnimationKey.StackUnitPose.Stop, 7) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        BannerKey: new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                        Opacity: 1.0),
                    Theme.World.Highlight.HostileColor)
            ]),
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.AttackInnerColor, Theme.World.Path.AttackOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.AttackInnerColor, Theme.World.Path.AttackOuterColor, "5")
            ])
        }));
        Assert.That(gameModel.Snapshot.BattleState, Is.Null);

        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Stacks =
            [
                new WorldRenderState.Stack(
                    Position: new WorldPosition(2, 0),
                    Depth: 1415,
                    AssetKey: new AssetAnimationKey.StackUnit(defender.Id, AssetAnimationKey.StackUnitPose.Stop, 7) { ModId = null },
                    ShadowKey: null,
                    AuraKey: null,
                    BannerKey: new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                    Opacity: 1.0)
            ],
            Minimap = renderState.Minimap with
            {
                Markers =
                [
                    new MinimapState.Marker(new WorldPosition(1, 0), Theme.World.Race.UndeadColor, MinimapState.MarkerType.Stack),
                    new MinimapState.Marker(new WorldPosition(2, 0), Theme.World.Race.HereticColor, MinimapState.MarkerType.Stack)
                ]
            },
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(2, 0), 1054, Theme.World.Path.AttackInnerColor, Theme.World.Path.AttackOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(1, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.AttackInnerColor, Theme.World.Path.AttackOuterColor, "1")
            ]),
            Animation = new WorldRenderState.StackMove(
                stack1.Id,
                new AssetSoundKey.StackUnitMove(leader.Id, Variant: 1) { ModId = null },
                new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                [
                    new WorldRenderState.StackMoveStep(
                        new WorldPosition(0, 0),
                        391,
                        new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        TimeSpan.Zero),
                    new WorldRenderState.StackMoveStep(
                        new WorldPosition(1, 0),
                        903,
                        new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        TimeSpan.FromMilliseconds(200))
                ],
                Opacity: 1.0,
                IsObjective: false,
                Highlight: Theme.World.Highlight.SelectedColor)
        }));
        Assert.That(gameModel.Snapshot.BattleState, Is.Not.Null);
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(1, 0)));

        world.CompleteAnimation();

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Stacks =
            [
                new WorldRenderState.Stack(
                    Position: new WorldPosition(1, 0),
                    Depth: 903,
                    AssetKey: new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Stop, 6) { ModId = null },
                    ShadowKey: null,
                    AuraKey: null,
                    BannerKey: new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                    Opacity: 1.0),
                new WorldRenderState.Stack(
                    Position: new WorldPosition(2, 0),
                    Depth: 1415,
                    AssetKey: new AssetAnimationKey.StackUnit(defender.Id, AssetAnimationKey.StackUnitPose.Stop, 7) { ModId = null },
                    ShadowKey: null,
                    AuraKey: null,
                    BannerKey: new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                    Opacity: 1.0)
            ],
            Animation = new WorldRenderState.StackBattle(
                new WorldPosition(2, 0),
                132910,
                new AssetAnimationKey.StackBattleEffect { ModId = null },
                FrameCount: 17)
        }));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(preloader.Actions, Is.EqualTo(["Preload"]));
        Assert.That(world.IsInBattle, Is.False);

        preloader.CompleteInitial();

        BattleScreenViewModel battle = Assert.IsOfType<BattleScreenViewModel>(gameViewModel.TopScreen);

        battle.StartTransition();

        Assert.That(preloader.Actions, Is.EqualTo(["Preload"]));
        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.BattleStart(new WorldPosition(2, 0))));
        Assert.That(world.IsInBattle, Is.True);

        await battle.CompleteTransitionAsync();

        Assert.That(preloader.Actions, Is.EqualTo(["Preload", "Preload"]));
    }

    [Test]
    public async Task LeaderUpgradePromptAfterBattleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleUnitDefinition("Unit_Stack1", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Race = WorldRace.Undead,
            Leadership = 6,
            MovementPoints = 6,
            ExperienceNextLevel = 10
        };
        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("Unit_Stack2", maxHitpoints: 10, initiative: 1, damage: 1) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6,
            ExperienceKilled = 20
        };
        UnitModifierDefinition banner = TestHelpers.SimpleModifier("banner");
        LeaderUpgradeDefinition upgrade = new(
            player1.LordId,
            banner.Id,
            MinLevel: 1,
            LeaderCategory: null,
            Priority: 80,
            new GlobalTextId("nameBanner"),
            new GlobalTextId("descriptionBanner"));

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .AddUnit(defender)
            .Build();

        WorldStack stack1 = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        WorldStack stack2 = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("defender"), defender.Id, 10, 0, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(defender)
            .WithDefinition(banner)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 5,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, Damage = 1, ExperienceKilled = 5, ExperienceNextLevel = 50 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, Damage = 1, ExperienceKilled = 5, ExperienceNextLevel = 50 }))
            .WithLeaderUpgrade(upgrade)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack1)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack2)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite unitSprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation unitAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [unitSprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => unitSprite, long.MaxValue)
            .ResolveAnimation(_ => unitAnimation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        world.CompleteAnimation();

        BattleScreenViewModel battle = Assert.IsOfType<BattleScreenViewModel>(gameViewModel.TopScreen);

        battle.StartTransition();

        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.BattleStart(new WorldPosition(2, 0))));

        await battle.CompleteTransitionAsync();
        battle.AutoResolveCommand.Execute(null);

        ConfirmPromptViewModel autoResolvePrompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await autoResolvePrompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(battle));

        battle.Close();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(battle));
        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.BattleEnd(new WorldPosition(2, 0))));
        Assert.That(world.IsInBattle, Is.False);

        await battle.CompleteTransitionAsync();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.BattleEnd(new WorldPosition(2, 0))));

        world.CompleteAnimation();

        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.StackDestroy(new WorldPosition(2, 0), defender.Id)));

        world.CompleteAnimation();

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<LeaderUpgradeViewModel>());
    }

    [Test]
    public async Task LeaderUpgradePromptWhileModalTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleUnitDefinition("Unit_Stack1", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Race = WorldRace.Undead,
            Leadership = 6,
            MovementPoints = 6,
            ExperienceNextLevel = 10
        };
        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("Unit_Stack2", maxHitpoints: 10, initiative: 1, damage: 1) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6,
            ExperienceKilled = 20
        };
        UnitModifierDefinition banner = TestHelpers.SimpleModifier("banner");
        LeaderUpgradeDefinition upgrade = new(
            player1.LordId,
            banner.Id,
            MinLevel: 1,
            LeaderCategory: null,
            Priority: 80,
            new GlobalTextId("nameBanner"),
            new GlobalTextId("descriptionBanner"));

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .AddUnit(defender)
            .Build();

        WorldStack stack1 = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        WorldStack stack2 = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("defender"), defender.Id, 10, 0, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(defender)
            .WithDefinition(banner)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 5,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, Damage = 1, ExperienceKilled = 5, ExperienceNextLevel = 50 },
                HighLevelUpgrade: UnitDynamicUpgrade.Empty with { MaxHitpoints = 10, Damage = 1, ExperienceKilled = 5, ExperienceNextLevel = 50 }))
            .WithLeaderUpgrade(upgrade)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack1)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack2)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite unitSprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation unitAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [unitSprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => unitSprite, long.MaxValue)
            .ResolveAnimation(_ => unitAnimation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        world.CompleteAnimation();

        BattleScreenViewModel battle = Assert.IsOfType<BattleScreenViewModel>(gameViewModel.TopScreen);

        battle.StartTransition();

        await battle.CompleteTransitionAsync();
        battle.AutoResolveCommand.Execute(null);

        ConfirmPromptViewModel autoResolvePrompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await autoResolvePrompt.ConfirmCommand.ExecuteAsync(null);

        battle.Close();
        await battle.CompleteTransitionAsync();
        world.CompleteAnimation();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.StackDestroy(new WorldPosition(2, 0), defender.Id)));

        LoadingScreenViewModel blocking = new("Busy");
        gameViewModel.OpenScreen(blocking);
        world.CompleteAnimation();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(blocking));

        gameViewModel.CloseScreen(blocking);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<LeaderUpgradeViewModel>());
    }

    [Test]
    public async Task BankedLeaderUpgradePromptTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleUnitDefinition("Unit_Stack1", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Race = WorldRace.Undead,
            Leadership = 6,
            MovementPoints = 6
        };
        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("Unit_Stack2", maxHitpoints: 10, initiative: 1, damage: 1) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6
        };
        UnitModifierDefinition banner = TestHelpers.SimpleModifier("banner");
        LeaderUpgradeDefinition upgrade = new(
            player1.LordId,
            banner.Id,
            MinLevel: 1,
            LeaderCategory: null,
            Priority: 80,
            new GlobalTextId("nameBanner"),
            new GlobalTextId("descriptionBanner"));

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .AddUnit(defender)
            .Build();

        WorldStack stack1 = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player1.Id,
                new WorldPosition(0, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), new GridPosition(0, 0))]),
                movementPoints: 6) with
            {
                PendingLeaderUpgrades = 1
            };

        WorldStack stack2 = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("defender"), defender.Id, 10, 0, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(defender)
            .WithDefinition(banner)
            .WithLeaderUpgrade(upgrade)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack1)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack2)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite unitSprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation unitAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [unitSprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => unitSprite, long.MaxValue)
            .ResolveAnimation(_ => unitAnimation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        HotseatTurnScreenViewModel hotseatTurn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        hotseatTurn.Close();
        CloseTurnIncome(gameViewModel);

        LeaderUpgradeViewModel upgradeScreen = Assert.IsOfType<LeaderUpgradeViewModel>(gameViewModel.TopScreen);

        upgradeScreen.Close();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        BattleScreenViewModel battle = Assert.IsOfType<BattleScreenViewModel>(gameViewModel.TopScreen);

        await battle.CompleteTransitionAsync();
        battle.AutoResolveCommand.Execute(null);

        ConfirmPromptViewModel autoResolvePrompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await autoResolvePrompt.ConfirmCommand.ExecuteAsync(null);
        battle.Close();
        CloseTurnIncome(gameViewModel);
        await battle.CompleteTransitionAsync();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task BankedLeaderUpgradeOtherRaceTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Elf, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleUnitDefinition("Unit_Stack1", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Race = WorldRace.Dwarf,
            Leadership = 6,
            MovementPoints = 6
        };
        UnitModifierDefinition banner = TestHelpers.SimpleModifier("banner");
        LeaderUpgradeDefinition upgrade = new(
            player1.LordId,
            banner.Id,
            MinLevel: 1,
            LeaderCategory: null,
            Priority: 80,
            new GlobalTextId("nameBanner"),
            new GlobalTextId("descriptionBanner"));

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack1 = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player1.Id,
                new WorldPosition(0, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 8, [], null, false), new GridPosition(0, 0))]),
                movementPoints: 6) with
            {
                PendingLeaderUpgrades = 7
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(banner)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 5,
                LowLevelUpgrade: UnitDynamicUpgrade.Empty,
                HighLevelUpgrade: UnitDynamicUpgrade.Empty))
            .WithLeaderUpgrade(upgrade)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack1)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite unitSprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation unitAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [unitSprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => unitSprite, long.MaxValue)
            .ResolveAnimation(_ => unitAnimation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        HotseatTurnScreenViewModel hotseatTurn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        hotseatTurn.Close();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(gameModel.World.State.Stacks[stack1.Id].PendingLeaderUpgrades, Is.EqualTo(7));
    }

    [Test]
    public async Task ScenarioPopupTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects: [new ScenarioEventPopupEffect(new ScenarioTextId("Greetings Milord!"), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);

        Assert.That(
            popup.Messages,
            Is.EqualTo(new ScenarioEventPopupMessageViewModel[]
            {
                new(new ScenarioEventPopupMessage([new ScenarioTextSpan("Greetings Milord!", ScenarioTextSpanType.Text)], Emote: null, "", PortraitKey: null, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("Greetings Milord!")) { ModId = null }))
            }));
        Assert.That(world.IsActive, Is.False);

        gameViewModel.EscapeCommand.Execute(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);
    }

    [Test]
    public async Task ScenarioPopupQueueTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition firstUnit = TestHelpers.SimpleUnitDefinition("G000UU0001", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            NameTextId = new GlobalTextId("Squire")
        };
        UnitDefinition secondUnit = TestHelpers.SimpleUnitDefinition("G000UU0002", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            NameTextId = new GlobalTextId("Wizard")
        };
        ScenarioEventPortraitId firstPortraitId = ScenarioEventPortraitId.Unit(firstUnit.Id);
        ScenarioEventPortraitId secondPortraitId = ScenarioEventPortraitId.Unit(secondUnit.Id);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects:
            [
                new ScenarioEventPopupEffect(new ScenarioTextId("First"), ScenarioEventPopupAudience.Triggerer, firstPortraitId, IsPortraitLeft: true, IsPortraitTriggerer: false),
                new ScenarioEventPopupEffect(new ScenarioTextId("Second"), ScenarioEventPopupAudience.Triggerer, secondPortraitId, IsPortraitLeft: false, IsPortraitTriggerer: false)
            ],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(firstUnit)
            .WithDefinition(secondUnit)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        ScenarioEventPopupMessage firstMessage = new([new ScenarioTextSpan("First", ScenarioTextSpanType.Text)], Emote: null, "Squire", new AssetSpriteKey.UnitEventPortrait(firstPortraitId) { ModId = null }, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("First")) { ModId = null });
        ScenarioEventPopupMessage secondMessage = new([new ScenarioTextSpan("Second", ScenarioTextSpanType.Text)], Emote: null, "Wizard", new AssetSpriteKey.UnitEventPortrait(secondPortraitId) { ModId = null }, IsPortraitLeft: false, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("Second")) { ModId = null });

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);

        Assert.That(popup.Messages, Is.EqualTo([new ScenarioEventPopupMessageViewModel(firstMessage)]));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(popup));

        popup.CloseCommand.Execute(null);

        Assert.That(popup.Messages, Is.EqualTo([new ScenarioEventPopupMessageViewModel(firstMessage), new ScenarioEventPopupMessageViewModel(secondMessage)]));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(popup));

        popup.CloseCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task ScenarioPopupTriggererUnitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);
        ScenarioLocationDefinition zone = new(
            new ScenarioLocationId("Zone1"),
            new ScenarioTextId("Greeting"),
            new WorldPosition(1, 0),
            0);
        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventEnteringZoneCondition(zone.Id)],
            Effects: [new ScenarioEventPopupEffect(new ScenarioTextId("Welcome."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: false, IsPortraitTriggerer: true)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithScenarioLocation(zone)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);
        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(stack.Id, zone.Position, AvoidBattles: false));

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.Pause(TimeSpan.FromSeconds(0.25))));
        Assert.That(world.RenderRequest.IsPlayingEvent, Is.True);

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);

        Assert.That(world.RenderRequest.IsPlayingEvent, Is.True);

        Assert.That(
            popup.Messages,
            Is.EqualTo(new ScenarioEventPopupMessageViewModel[]
            {
                new(new ScenarioEventPopupMessage([new ScenarioTextSpan("Welcome.", ScenarioTextSpanType.Text)], Emote: null, "name", new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leader.Id)) { ModId = null }, IsPortraitLeft: false, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("Welcome.")) { ModId = null }))
            }));

        gameViewModel.CloseScreen(popup);

        Assert.That(world.RenderRequest.IsPlayingEvent, Is.False);
    }

    [Test]
    public async Task ScenarioPopupNamedPortraitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        ScenarioEventPortraitId portraitId = new("FYRWENN");

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects:
            [
                new ScenarioEventPopupEffect(
                    new ScenarioTextId("The elves speak."),
                    ScenarioEventPopupAudience.Triggerer,
                    portraitId,
                    IsPortraitLeft: true,
                    IsPortraitTriggerer: false)
            ],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);

        Assert.That(
            popup.Messages,
            Is.EqualTo(new ScenarioEventPopupMessageViewModel[]
            {
                new(new ScenarioEventPopupMessage([new ScenarioTextSpan("The elves speak.", ScenarioTextSpanType.Text)], Emote: null, string.Empty, new AssetSpriteKey.UnitEventPortrait(portraitId) { ModId = null }, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("The elves speak.")) { ModId = null }))
            }));
    }

    [Test]
    public async Task ScenarioPopupOtherTriggererTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer computer = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Undead],
            VerifiedRaces: [WorldRace.Undead],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects: [new ScenarioEventPopupEffect(new ScenarioTextId("Rise, my minions."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, human.Id))
            .WithDefinition(TestHelpers.SimpleLord(computer.LordId, computer.Race, LordCategory.Warrior))
            .WithPlayer(computer)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task ScenarioPopupForAllPlayersTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer computer = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Undead],
            VerifiedRaces: [WorldRace.Undead],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects: [new ScenarioEventPopupEffect(new ScenarioTextId("The dead walk again."), ScenarioEventPopupAudience.AllPlayers, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, human.Id))
            .WithDefinition(TestHelpers.SimpleLord(computer.LordId, computer.Race, LordCategory.Warrior))
            .WithPlayer(computer)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);

        Assert.That(
            popup.Messages,
            Is.EqualTo(new ScenarioEventPopupMessageViewModel[]
            {
                new(new ScenarioEventPopupMessage([new ScenarioTextSpan("The dead walk again.", ScenarioTextSpanType.Text)], Emote: null, "", PortraitKey: null, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("The dead walk again.")) { ModId = null }))
            }));
    }

    [Test]
    public async Task ScenarioPopupForAffectedRacesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer computer = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Undead, WorldRace.Human],
            VerifiedRaces: [WorldRace.Undead, WorldRace.Human],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects: [new ScenarioEventPopupEffect(new ScenarioTextId("The graves are empty."), ScenarioEventPopupAudience.AffectedRaces, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, human.Id))
            .WithDefinition(TestHelpers.SimpleLord(computer.LordId, computer.Race, LordCategory.Warrior))
            .WithPlayer(computer)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);

        Assert.That(
            popup.Messages,
            Is.EqualTo(new ScenarioEventPopupMessageViewModel[]
            {
                new(new ScenarioEventPopupMessage([new ScenarioTextSpan("The graves are empty.", ScenarioTextSpanType.Text)], Emote: null, "", PortraitKey: null, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("The graves are empty.")) { ModId = null }))
            }));
    }

    [Test]
    public async Task ScenarioPopupUnaffectedRaceTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer computer = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Undead],
            VerifiedRaces: [WorldRace.Undead],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects: [new ScenarioEventPopupEffect(new ScenarioTextId("The graves are empty."), ScenarioEventPopupAudience.AffectedRaces, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, human.Id))
            .WithDefinition(TestHelpers.SimpleLord(computer.LordId, computer.Race, LordCategory.Warrior))
            .WithPlayer(computer)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public void FogSwitchTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["?."])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(gameViewModel.DevTools.IsFogEnabled, Is.True);
        Assert.That(renderState, Is.EqualTo(new WorldRenderState(
            Terrain: new WorldRenderState.MapTerrain(
                ModId: null,
                map,
                [
                    new WorldRenderState.MapTile(
                        new WorldPosition(0, 0),
                        new WorldRenderState.MapTileSurface.Ground(WorldMapTerrain.Neutral),
                        RoadKey: null),
                    new WorldRenderState.MapTile(
                        new WorldPosition(1, 0),
                        new WorldRenderState.MapTileSurface.Ground(WorldMapTerrain.Neutral),
                        RoadKey: null)
                ],
                [WorldMapTerrain.Neutral],
                []),
            MapObjects: [],
            Stacks: [],
            Animation: null,
            TerrainExpansion: null,
            Clouds: [],
            FogTiles:
            [
                new WorldRenderState.FogTile(new WorldPosition(0, 0))
            ],
            ObjectiveMarkers: [], AmbientSounds: [],
            SelectedPath: null,
            Cursors: [],
            MapGrid: null,
            Reach: null,
            Highlights: new WorldRenderState.HighlightOverlay([]),
            Minimap: new MinimapState(
                2,
                1,
                [
                    new WorldPosition(0, 0)
                ],
                []))));

        gameViewModel.DevTools.IsFogEnabled = false;

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            FogTiles = [],
            Minimap = new MinimapState(
                2,
                1,
                [],
                [])
        }));
    }

    [Test]
    public void StackItemsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 2);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar([
                "...",
                "?.?"
            ])
        };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack first = TestHelpers.SimpleStack(
            new WorldStackId("First"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 2, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack enemy = TestHelpers.SimpleStack(
            new WorldStackId("Enemy"),
            player2.Id,
            new WorldPosition(1, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader2"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack second = TestHelpers.SimpleStack(
            new WorldStackId("Second"),
            player1.Id,
            new WorldPosition(2, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader3"), leader.Id, 100, 0, 3, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack hidden = TestHelpers.SimpleStack(
            new WorldStackId("Hidden"),
            player1.Id,
            new WorldPosition(0, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader4"), leader.Id, 100, 0, 4, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack third = TestHelpers.SimpleStack(
            new WorldStackId("Third"),
            player1.Id,
            new WorldPosition(1, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader5"), leader.Id, 100, 0, 2, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 10,
                UnitDynamicUpgrade.Empty,
                UnitDynamicUpgrade.Empty))
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(first)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(enemy)
            .WithStack(second)
            .WithStack(hidden)
            .WithStack(third)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Second | unit-event-portrait/leader | name | level 3 | 6 / 6 | - | - | -",
            "First | unit-event-portrait/leader | name | level 2 | 6 / 6 | - | - | -",
            "Third | unit-event-portrait/leader | name | level 2 | 6 / 6 | - | - | -"
        ]));

        world.SelectStackItemCommand.Execute(third.Id);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with { Cursors = [] }));
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Second | unit-event-portrait/leader | name | level 3 | 6 / 6 | - | - | -",
            "First | unit-event-portrait/leader | name | level 2 | 6 / 6 | - | - | -",
            "Third | unit-event-portrait/leader | name | level 2 | 6 / 6 | selected | - | -"
        ]));
    }

    [Test]
    public void SelectStackItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(1, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        List<(WorldPosition Position, TimeSpan Duration)> cameraFocusRequests = [];
        world.CameraFocusRequested += (position, duration) => cameraFocusRequests.Add((position, duration));

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(0, 0)));

        world.SelectStackItemCommand.Execute(stack.Id);

        WorldRenderState selectedState = BuildWorldState(world);

        Assert.That(selectedState, Is.EqualTo(selectedState with { Cursors = [] }));
        Assert.That(cameraFocusRequests, Is.EqualTo([(new WorldPosition(0, 0), TimeSpan.Zero)]));

        world.SelectStackItemCommand.Execute(stack.Id);

        Assert.That(cameraFocusRequests, Is.EqualTo([(new WorldPosition(0, 0), TimeSpan.Zero), (new WorldPosition(0, 0), TimeSpan.Zero)]));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public void SelectionPreservesTerrainTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 2);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack first = TestHelpers.SimpleStack(
            new WorldStackId("First"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack second = TestHelpers.SimpleStack(
            new WorldStackId("Second"),
            player.Id,
            new WorldPosition(2, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader2"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(first)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(second)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        WorldRenderComposer composer = new(world.GameModel.Definitions, GameScenarioProvider.Empty, new TestMetadataProviderBuilder().Build());
        WorldRenderState initialState = composer.Compose(world.RenderRequest);

        world.SelectStackItemCommand.Execute(first.Id);

        WorldRenderState renderState = composer.Compose(world.RenderRequest);

        Assert.That(renderState, Is.EqualTo(renderState with { Cursors = [] }));
        Assert.That(renderState.Terrain, Is.SameAs(initialState.Terrain));
        Assert.That(renderState.MapObjects, Is.SameAs(initialState.MapObjects));

        world.SelectStackItemCommand.Execute(second.Id);

        renderState = composer.Compose(world.RenderRequest);

        Assert.That(renderState, Is.EqualTo(renderState with { Cursors = [] }));
        Assert.That(renderState.Terrain, Is.SameAs(initialState.Terrain));
        Assert.That(renderState.MapObjects, Is.SameAs(initialState.MapObjects));
    }

    [Test]
    public void CameraFocusTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(5, 5),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithCapital(capital)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));
        Assert.That(renderState, Is.EqualTo(renderState with { Cursors = [] }));
    }

    [Test]
    public async Task CameraFocusStartTurnTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldCapital capital1 = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital1"),
            player1.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldCapital capital2 = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital2"),
            player2.Id,
            new WorldPosition(9, 9),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithCapital(capital1)
            .WithCapital(capital2)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        HotseatTurnScreenViewModel firstTurn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        firstTurn.Close();
        CloseTurnIncome(gameViewModel);
        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);
        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());
        CloseTurnIncome(gameViewModel);

        HotseatTurnScreenViewModel secondTurn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));

        secondTurn.Close();
        CloseTurnIncome(gameViewModel);

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(9, 9)));
    }

    [Test]
    public async Task CameraFocusStartTurnStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack alpha = TestHelpers.SimpleStack(
            new WorldStackId("Alpha"),
            player.Id,
            new WorldPosition(2, 7),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack beta = TestHelpers.SimpleStack(
            new WorldStackId("Beta"),
            player.Id,
            new WorldPosition(7, 2),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader2"), leader.Id, 100, 0, 3, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 10,
                UnitDynamicUpgrade.Empty,
                UnitDynamicUpgrade.Empty))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(alpha)
            .WithStack(beta)
            .WithCapital(capital)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Beta | unit-event-portrait/leader | name | level 3 | 6 / 6 | - | - | -",
            "Alpha | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(7, 2)));
    }

    [Test]
    public async Task CameraFocusStartTurnSelectedStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack alpha = TestHelpers.SimpleStack(
            new WorldStackId("Alpha"),
            player.Id,
            new WorldPosition(2, 7),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack beta = TestHelpers.SimpleStack(
            new WorldStackId("Beta"),
            player.Id,
            new WorldPosition(7, 2),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader2"), leader.Id, 100, 0, 3, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 10,
                UnitDynamicUpgrade.Empty,
                UnitDynamicUpgrade.Empty))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(alpha)
            .WithStack(beta)
            .WithCapital(capital)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));

        world.SelectStackItemCommand.Execute(alpha.Id);
        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Beta | unit-event-portrait/leader | name | level 3 | 6 / 6 | - | - | -",
            "Alpha | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -"
        ]));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(2, 7)));
    }

    [Test]
    public async Task CameraFocusStartTurnCapitalTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            human.Id,
            new WorldPosition(6, 6),
            UnitGrid<WorldUnit>.Empty);

        WorldStack mover = TestHelpers.SimpleStack(
                new WorldStackId("Mover"),
                ai.Id,
                new WorldPosition(0, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 6) with
            {
                Order = new WorldStackOrder.MoveToLocation(new ScenarioLocationId("Target"), new WorldPosition(2, 0), Radius: 0)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(mover)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithCapital(capital)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        List<WorldPosition?> focuses = [];
        world.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WorldScreenViewModel.CameraFocus))
            {
                focuses.Add(world.CameraFocus);
            }

            if (e.PropertyName == nameof(WorldScreenViewModel.RenderRequest) && world.RenderRequest.Animation is not null)
            {
                world.CompleteAnimation();
                CloseTurnIncome(gameViewModel);
            }
        };

        await world.EndTurnCommand.ExecuteAsync(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(focuses, Is.EqualTo([new WorldPosition(1, 0), new WorldPosition(6, 6)]));
    }

    [Test]
    public async Task StackMoveAnimationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(2, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(2, 0), 1344, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4")
            ])
        }));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 0)));

        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);
        world.Update(TimeSpan.Zero, TimeSpan.FromMilliseconds(100));

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Stacks = [],
            Minimap = renderState.Minimap with
            {
                Markers = [new MinimapState.Marker(new WorldPosition(2, 0), Theme.World.Race.UndeadColor, MinimapState.MarkerType.Stack)]
            },
            Cursors = [],
            SelectedPath = null,
            Animation = new WorldRenderState.StackMove(
                stack.Id,
                new AssetSoundKey.StackUnitMove(leader.Id, Variant: 2) { ModId = null },
                new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                [
                    new WorldRenderState.StackMoveStep(
                        new WorldPosition(0, 0),
                        391,
                        new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        TimeSpan.Zero),
                    new WorldRenderState.StackMoveStep(
                        new WorldPosition(1, 0),
                        903,
                        new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        TimeSpan.FromMilliseconds(200)),
                    new WorldRenderState.StackMoveStep(
                        new WorldPosition(2, 0),
                        1415,
                        new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        TimeSpan.FromMilliseconds(400))
                ],
                Opacity: 1.0,
                IsObjective: false,
                Highlight: Theme.World.Highlight.SelectedColor)
        }));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));

        world.CompleteAnimation();

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            MapObjects = [],
            Stacks =
            [
                new WorldRenderState.Stack(
                    Position: new WorldPosition(2, 0),
                    Depth: 1415,
                    AssetKey: new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Stop, 6) { ModId = null },
                    ShadowKey: null,
                    AuraKey: null,
                    BannerKey: new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                    Opacity: 1.0)
            ],
            Minimap = renderState.Minimap with
            {
                Markers = [new MinimapState.Marker(new WorldPosition(2, 0), Theme.World.Race.UndeadColor, MinimapState.MarkerType.Stack)]
            },
            Cursors = [],
            Animation = null
        }));
    }

    [Test]
    public async Task StackMoveFogRevealTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["....?"])
        };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                VisionRadius = 1
            };
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(3, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            FogTiles = [new WorldRenderState.FogTile(new WorldPosition(4, 0))],
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        world.Update(TimeSpan.Zero, TimeSpan.FromMilliseconds(100));
        world.Update(TimeSpan.Zero, TimeSpan.FromMilliseconds(300));

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            FogTiles = [],
            Stacks = [],
            Minimap = renderState.Minimap with
            {
                HiddenPositions = [],
                Markers = [new MinimapState.Marker(new WorldPosition(3, 0), Theme.World.Race.UndeadColor, MinimapState.MarkerType.Stack)]
            },
            Cursors = [],
            Animation = new WorldRenderState.StackMove(
                stack.Id,
                new AssetSoundKey.StackUnitMove(leader.Id, Variant: 1) { ModId = null },
                new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                [
                    new WorldRenderState.StackMoveStep(
                        new WorldPosition(0, 0),
                        391,
                        new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        TimeSpan.Zero),
                    new WorldRenderState.StackMoveStep(
                        new WorldPosition(1, 0),
                        903,
                        new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        TimeSpan.FromMilliseconds(200)),
                    new WorldRenderState.StackMoveStep(
                        new WorldPosition(2, 0),
                        1415,
                        new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        TimeSpan.FromMilliseconds(400)),
                    new WorldRenderState.StackMoveStep(
                        new WorldPosition(3, 0),
                        1927,
                        new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null },
                        ShadowKey: null,
                        AuraKey: null,
                        TimeSpan.FromMilliseconds(600))
                ],
                Opacity: 1.0,
                IsObjective: false,
                Highlight: Theme.World.Highlight.SelectedColor)
        }));

        world.CompleteAnimation();

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            FogTiles = [],
            Stacks =
            [
                new WorldRenderState.Stack(
                    Position: new WorldPosition(3, 0),
                    Depth: 1927,
                    AssetKey: new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Stop, 6) { ModId = null },
                    ShadowKey: null,
                    AuraKey: null,
                    BannerKey: new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                    Opacity: 1.0)
            ],
            Minimap = renderState.Minimap with
            {
                HiddenPositions = [],
                Markers = [new MinimapState.Marker(new WorldPosition(3, 0), Theme.World.Race.UndeadColor, MinimapState.MarkerType.Stack)]
            },
            Cursors = [],
            SelectedPath = null,
            Animation = null
        }));
    }

    [Test]
    public async Task StackDestroyAnimationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Summoned"),
                player.Id,
                new WorldPosition(1, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 6) with
            {
                ExpirationTurn = 1
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        Assert.That(world.RenderRequest.Animation, Is.EqualTo(
            new WorldAnimationState.StackDestroy(new WorldPosition(1, 0), leader.Id)));
        Assert.That(world.RenderRequest.State.Stacks, Is.Empty);

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.RenderRequest.State, Is.SameAs(gameModel.Snapshot.WorldState));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task CapitalStackCreateTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                Race = WorldRace.Undead,
                PurchaseCost = new WorldResourceSet(100, 0, 0, 0, 0, 0)
            };

        WorldRaceDefinition race = new(
            Race: WorldRace.Undead,
            NameTextId: new GlobalTextId("Undead"),
            Income: WorldResourceSet.Empty,
            NativeTerrain: WorldMapTerrain.Undead,
            IsPlayable: true,
            CapitalRegeneration: 35,
            CapitalProtectionModifierId: null,
            Cities: [],
            Leaders: [leader.Id],
            Units: [],
            MaleLeaderNameCount: 1,
            FemaleLeaderNameCount: 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital1"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithRace(race)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);
        await gameModel.World.DispatchCommandAsync(new WorldPurchaseLeaderCommand(capital.Id, leader.Id));

        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.RenderRequest.State, Is.SameAs(gameModel.Snapshot.WorldState));
        Assert.That(world.RenderRequest.State.Stacks.Keys, Is.EqualTo([new WorldStackId("Stack0001")]));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task CapitalStackPurchaseSelectTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                Race = WorldRace.Undead,
                PurchaseCost = new WorldResourceSet(100, 0, 0, 0, 0, 0)
            };

        WorldRaceDefinition race = new(
            Race: WorldRace.Undead,
            NameTextId: new GlobalTextId("Undead"),
            Income: WorldResourceSet.Empty,
            NativeTerrain: WorldMapTerrain.Undead,
            IsPlayable: true,
            CapitalRegeneration: 35,
            CapitalProtectionModifierId: null,
            Cities: [],
            Leaders: [leader.Id],
            Units: [],
            MaleLeaderNameCount: 1,
            FemaleLeaderNameCount: 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital1"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithRace(race)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        world.OpenCapitalCommand.Execute(null);
        ManagementScreenViewModel management = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        LeaderPurchaseViewModel purchase = new(gameModel, gameViewModel, capital.Id);
        gameViewModel.OpenScreen(purchase);
        purchase.ConfirmPurchase(purchase.Options[0]);
        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(management));
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo(["Stack0001 | unit-event-portrait/leader | Nigosh | level 1 | 6 / 6 | selected | - | fortification"]));
        Assert.That(world.OpenStackCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task CityStackPurchaseSelectTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                Race = WorldRace.Undead,
                PurchaseCost = new WorldResourceSet(100, 0, 0, 0, 0, 0)
            };

        WorldRaceDefinition race = new(
            Race: WorldRace.Undead,
            NameTextId: new GlobalTextId("Undead"),
            Income: WorldResourceSet.Empty,
            NativeTerrain: WorldMapTerrain.Undead,
            IsPlayable: true,
            CapitalRegeneration: 35,
            CapitalProtectionModifierId: null,
            Cities: [],
            Leaders: [leader.Id],
            Units: [],
            MaleLeaderNameCount: 1,
            FemaleLeaderNameCount: 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Undead, 3),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City1"),
            cityDefinition,
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(cityDefinition)
            .WithRace(race)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        ManagementScreenViewModel management = ManagementScreenViewModel.CreateForFortification(gameModel, gameViewModel, city.Id);
        gameViewModel.OpenScreen(management);

        LeaderPurchaseViewModel purchase = new(gameModel, gameViewModel, city.Id);
        gameViewModel.OpenScreen(purchase);
        purchase.ConfirmPurchase(purchase.Options[0]);
        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await prompt.ConfirmCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(management));
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo(["Stack0001 | unit-event-portrait/leader | Nigosh | level 1 | 6 / 6 | selected | - | fortification"]));
        Assert.That(world.OpenStackCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task AiStackMoveAnimationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack mover = TestHelpers.SimpleStack(
                new WorldStackId("Mover"),
                ai.Id,
                new WorldPosition(0, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 6) with
            {
                Order = new WorldStackOrder.MoveToLocation(new ScenarioLocationId("Target"), new WorldPosition(2, 0), Radius: 0)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(mover)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        List<WorldAnimationState> animations = [];
        world.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WorldScreenViewModel.RenderRequest) && world.RenderRequest.Animation is { } current)
            {
                animations.Add(current);
                world.CompleteAnimation();
                CloseTurnIncome(gameViewModel);
            }
        };

        await world.EndTurnCommand.ExecuteAsync(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(animations, Is.EqualTo([
            new WorldAnimationState.StackMove(
                mover.Id,
                [
                    new WorldAnimationState.StackMoveStep(new WorldPosition(0, 0), WorldStackDirection.SouthEast, TimeSpan.Zero),
                    new WorldAnimationState.StackMoveStep(new WorldPosition(1, 0), WorldStackDirection.SouthEast, TimeSpan.FromMilliseconds(200)),
                    new WorldAnimationState.StackMoveStep(new WorldPosition(2, 0), WorldStackDirection.SouthEast, TimeSpan.FromMilliseconds(400))
                ])
        ]));
        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.RenderRequest.State, Is.SameAs(gameModel.Snapshot.WorldState));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(1, 0)));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[mover.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));
        Assert.That(gameModel.Snapshot.WorldState.TurnInfo.CurrentPlayerId, Is.EqualTo(human.Id));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task AiStackMoveHiddenTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["???."])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack mover = TestHelpers.SimpleStack(
                new WorldStackId("Mover"),
                ai.Id,
                new WorldPosition(0, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 6) with
            {
                Order = new WorldStackOrder.MoveToLocation(new ScenarioLocationId("Target"), new WorldPosition(2, 0), Radius: 0)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(mover)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        List<WorldAnimationState> animations = [];
        world.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WorldScreenViewModel.RenderRequest) && world.RenderRequest.Animation is { } current)
            {
                animations.Add(current);
                world.CompleteAnimation();
                CloseTurnIncome(gameViewModel);
            }
        };

        await world.EndTurnCommand.ExecuteAsync(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(animations, Is.Empty);
        Assert.That(gameModel.Snapshot.WorldState.Stacks[mover.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));
        Assert.That(gameModel.Snapshot.WorldState.TurnInfo.CurrentPlayerId, Is.EqualTo(human.Id));
    }

    [Test]
    public async Task AiTurnCommandsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 2);
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("HumanStack"),
            human.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack otherHumanStack = TestHelpers.SimpleStack(
            new WorldStackId("OtherHumanStack"),
            human.Id,
            new WorldPosition(4, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader2"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack aiStack = TestHelpers.SimpleStack(
                new WorldStackId("AiStack"),
                ai.Id,
                new WorldPosition(2, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader3"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 6) with
            {
                Order = WorldStackOrder.Stand.Instance
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(otherHumanStack)
            .WithStack(aiStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
        Assert.That(world.SelectStackItemCommand.CanExecute(otherHumanStack.Id), Is.True);
        Assert.That(world.FastForwardCommand.CanExecute(null), Is.False);

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());
        CloseTurnIncome(gameViewModel);

        Assert.That(world.EndTurnCommand.CanExecute(null), Is.False);
        Assert.That(world.SelectStackItemCommand.CanExecute(otherHumanStack.Id), Is.False);
        Assert.That(world.OpenSpellbookCommand.CanExecute(null), Is.False);

        world.UpdateHover(new WorldPosition(4, 0), new WorldPosition(4, 0));

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Wait));

        Assert.That(world.FastForwardCommand.CanExecute(null), Is.True);

        world.FastForwardCommand.Execute(null);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        Assert.That(world.FastForwardCommand.CanExecute(null), Is.False);

        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);
        world.UpdateHover(new WorldPosition(1, 0), null);

        WorldRenderState state = BuildWorldState(world);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsFastForward, Is.True);
        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Wait));
        Assert.That(state, Is.EqualTo(state with { Cursors = [] }));

        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(aiStack.Id, new WorldPosition(2, 1), AvoidBattles: false));

        Assert.That(gameModel.Snapshot.WorldState.Stacks[aiStack.Id].Position, Is.EqualTo(new WorldPosition(2, 1)));
        Assert.That(world.IsFastForward, Is.True);

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.IsFastForward, Is.True);

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());
        CloseTurnIncome(gameViewModel);

        Assert.That(gameModel.Snapshot.WorldState.TurnInfo.CurrentPlayerId, Is.EqualTo(human.Id));
        Assert.That(world.IsFastForward, Is.False);
        Assert.That(world.FastForwardCommand.CanExecute(null), Is.False);
    }

    [Test]
    public async Task PathTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [],
            SelectedPath = null
        }));

        world.UpdateHover(new WorldPosition(2, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(2, 0), 1344, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4")
            ])
        }));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 0)));

        world.UpdateHover(new WorldPosition(3, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 0)));

        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Stacks =
            [
                new WorldRenderState.Stack(
                    Position: new WorldPosition(3, 0),
                    Depth: 1927,
                    AssetKey: new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Stop, 6) { ModId = null },
                    ShadowKey: null,
                    AuraKey: null,
                    BannerKey: new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                    Opacity: 1.0)
            ],
            Minimap = renderState.Minimap with
            {
                Markers = [new MinimapState.Marker(new WorldPosition(3, 0), Theme.World.Race.UndeadColor, MinimapState.MarkerType.Stack)]
            },
            Cursors = [],
            SelectedPath = null,
            Animation = null
        }));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(3, 0)));
    }

    [Test]
    public async Task SelectionAcrossTurnsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);

        await world.EndTurnCommand.ExecuteAsync(null);
        CloseTurnIncome(gameViewModel);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [],
            Reach = new WorldRenderState.ReachOverlay(
            [
                new WorldPosition(0, 0),
                new WorldPosition(1, 0),
                new WorldPosition(2, 0),
                new WorldPosition(3, 0)
            ]),
            SelectedPath = null
        }));

        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);
        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);
        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Stacks =
            [
                new WorldRenderState.Stack(
                    Position: new WorldPosition(3, 0),
                    Depth: 1927,
                    AssetKey: new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Stop, 6) { ModId = null },
                    ShadowKey: null,
                    AuraKey: null,
                    BannerKey: new AssetSpriteKey.StackBanner(TestHelpers.NeutralSubrace.BannerVariant.Value) { ModId = null },
                    Opacity: 1.0)
            ],
            Minimap = renderState.Minimap with
            {
                Markers = [new MinimapState.Marker(new WorldPosition(3, 0), Theme.World.Race.UndeadColor, MinimapState.MarkerType.Stack)]
            },
            Cursors = [],
            SelectedPath = null,
            Animation = null
        }));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(3, 0)));
    }

    [Test]
    public async Task PathAfterAiTurnTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            human.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);

        await world.EndTurnCommand.ExecuteAsync(null);
        CloseTurnIncome(gameViewModel);

        world.UpdateHover(new WorldPosition(3, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));
        Assert.That(gameModel.Snapshot.WorldState.TurnInfo.CurrentPlayerId, Is.EqualTo(human.Id));
    }

    [Test]
    public async Task PathAfterWorldChangeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 2);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);
        WorldSubrace subrace = new(new WorldSubraceId("undead"), player1.Id, WorldSubraceType.Undead, new WorldObjectVariant(1));

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player1.Id,
                new WorldPosition(0, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 24) with
            {
                SubraceId = subrace.Id
            };

        WorldStack other = TestHelpers.SimpleStack(
                new WorldStackId("Other"),
                player1.Id,
                new WorldPosition(5, 1),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader2"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 24) with
            {
                SubraceId = subrace.Id
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithSubrace(subrace)
            .WithStack(other)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(3, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));

        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(other.Id, new WorldPosition(2, 0), AvoidBattles: false));
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Stacks =
            [
                new WorldRenderState.Stack(
                    Position: new WorldPosition(0, 0),
                    Depth: 391,
                    AssetKey: new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Stop, 7) { ModId = null },
                    ShadowKey: null,
                    AuraKey: null,
                    BannerKey: new AssetSpriteKey.StackBanner(subrace.BannerVariant.Value) { ModId = null },
                    Opacity: 1.0),
                new WorldRenderState.Stack(
                    Position: new WorldPosition(2, 0),
                    Depth: 1415,
                    AssetKey: new AssetAnimationKey.StackUnit(leader.Id, AssetAnimationKey.StackUnitPose.Stop, 2) { ModId = null },
                    ShadowKey: null,
                    AuraKey: null,
                    BannerKey: new AssetSpriteKey.StackBanner(subrace.BannerVariant.Value) { ModId = null },
                    Opacity: 1.0)
            ],
            Minimap = renderState.Minimap with
            {
                Markers =
                [
                    new MinimapState.Marker(new WorldPosition(2, 0), Theme.World.Race.UndeadColor, MinimapState.MarkerType.Stack),
                    new MinimapState.Marker(new WorldPosition(0, 0), Theme.World.Race.UndeadColor, MinimapState.MarkerType.Stack)
                ]
            },
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));
    }

    [Test]
    public async Task PathFollowsSelectionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 2);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        WorldStack other = TestHelpers.SimpleStack(
            new WorldStackId("Other"),
            player.Id,
            new WorldPosition(5, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader2"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithStack(other)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(3, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(5, 1), null, 1);
        world.UpdateHover(new WorldPosition(2, 1), null);
        await world.HandleMapClickAsync(new WorldPosition(2, 1), null, 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(2, 1), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(5, 1),
            [
                new WorldRenderState.PathStep(new WorldPosition(4, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(3, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(2, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));
    }

    [Test]
    public async Task HoverCursorTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.UpdateHover(new WorldPosition(1, 0), null);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = []
        }));

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(2, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors =
            [
                new WorldRenderState.Cursor(new WorldPosition(2, 0), 1344, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)
            ],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4")
            ])
        }));

        world.UpdateHover(new WorldPosition(0, 0), null);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors =
            [
                new WorldRenderState.Cursor(new WorldPosition(2, 0), 1344, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)
            ]
        }));

        world.UpdateHover(new WorldPosition(1, 0), null);
        world.ClearHover();

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors =
            [
                new WorldRenderState.Cursor(new WorldPosition(2, 0), 1344, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)
            ]
        }));
    }

    [Test]
    public async Task HoverStackMarkersTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(1, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.UpdateHover(new WorldPosition(0, 0), new WorldPosition(1, 0));

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors =
            [
                new WorldRenderState.Cursor(new WorldPosition(1, 0), 542, Theme.World.HoverCursorInnerColor, Theme.World.HoverCursorOuterColor, 1.0)
            ]
        }));

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        world.UpdateHover(new WorldPosition(2, 0), new WorldPosition(1, 0));
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors =
            [
                new WorldRenderState.Cursor(new WorldPosition(2, 0), 1344, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)
            ]
        }));
    }

    [Test]
    public async Task OpenCapitalTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        gameViewModel.DevTools.IsFogEnabled = false;

        Assert.That(world.OpenCapitalCommand.CanExecute(null), Is.True);

        world.OpenCapitalCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.IsOfType<CityTabViewModel>(screen.Tab);
        Assert.That(screen.Type, Is.EqualTo(ManagementScreenType.Capital));
        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, screen }));

        world.OpenCapitalCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        world.OpenCapitalCommand.Execute(null);

        Assert.That(world.OpenBuildingsCommand.CanExecute(null), Is.True);

        world.OpenBuildingsCommand.Execute(null);

        ManagementScreenViewModel buildings = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.IsOfType<BuildingTabViewModel>(buildings.Tab);
        Assert.That(buildings.Type, Is.EqualTo(ManagementScreenType.Buildings));
        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, buildings }));

        buildings.Close();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);

        ManagementScreenViewModel city = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.IsOfType<CityTabViewModel>(city.Tab);
        Assert.That(city.Type, Is.EqualTo(ManagementScreenType.Capital));

        city.Close();

        await world.HandleMapClickAsync(new WorldPosition(7, 7), null, 1);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
    }

    [Test]
    public async Task OpenStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(2, 2),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        gameViewModel.DevTools.IsFogEnabled = false;

        Assert.That(world.OpenStackCommand.CanExecute(null), Is.False);

        world.SelectStackItemCommand.Execute(stack.Id);

        Assert.That(world.OpenStackCommand.CanExecute(null), Is.True);

        world.OpenStackCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(screen.Tab, Is.InstanceOf<StackTabViewModel>());
    }

    [Test]
    public async Task OpenStackAfterCapitalTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital1"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack visitingStack = TestHelpers.SimpleStack(
            new WorldStackId("Visiting"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("visiting"), leader.Id, 100, 0, 1, [], new LiteralUnitName("Ardobert"), false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack fieldStack = TestHelpers.SimpleStack(
            new WorldStackId("Field"),
            player.Id,
            new WorldPosition(7, 7),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("field"), leader.Id, 100, 0, 1, [], new LiteralUnitName("Hubert"), false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .WithStack(visitingStack)
            .WithStack(fieldStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        gameViewModel.DevTools.IsFogEnabled = false;

        world.SelectStackItemCommand.Execute(fieldStack.Id);
        world.OpenCapitalCommand.Execute(null);
        world.OpenBuildingsCommand.Execute(null);
        world.OpenStackCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        StackTabViewModel tab = Assert.IsOfType<StackTabViewModel>(screen.Tab);

        Assert.That(tab.StackGridTitle, Is.EqualTo("Ardobert's party"));

        world.OpenCapitalCommand.Execute(null);
        world.OpenSpellbookCommand.Execute(null);
        world.OpenStackCommand.Execute(null);

        screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        tab = Assert.IsOfType<StackTabViewModel>(screen.Tab);

        Assert.That(tab.StackGridTitle, Is.EqualTo("Ardobert's party"));

        world.OpenStackCommand.Execute(null);
        world.OpenStackCommand.Execute(null);

        screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        tab = Assert.IsOfType<StackTabViewModel>(screen.Tab);

        Assert.That(tab.StackGridTitle, Is.EqualTo("Hubert's party"));
    }

    [Test]
    public void OpenQuestTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(world.OpenQuestCommand.CanExecute(null), Is.True);

        world.OpenQuestCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.IsOfType<QuestTabViewModel>(screen.Tab);
    }

    [Test]
    public async Task MusicOnViewPlayerChangeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        IReadOnlyList<AssetSoundKey> tracks =
        [
            new AssetSoundKey.AmbientMusic(3) { ModId = null },
            new AssetSoundKey.WorldMusic(7) { ModId = null },
            new AssetSoundKey.AmbientMusic(5) { ModId = null },
            new AssetSoundKey.WorldMusic(9) { ModId = null },
            new AssetSoundKey.AmbientMusic(7) { ModId = null },
            new AssetSoundKey.WorldMusic(8) { ModId = null },
            new AssetSoundKey.AmbientMusic(6) { ModId = null },
            new AssetSoundKey.WorldMusic(0) { ModId = null },
            new AssetSoundKey.AmbientMusic(10) { ModId = null },
            new AssetSoundKey.WorldMusic(5) { ModId = null },
            new AssetSoundKey.AmbientMusic(1) { ModId = null },
            new AssetSoundKey.WorldMusic(2) { ModId = null },
            new AssetSoundKey.AmbientMusic(4) { ModId = null },
            new AssetSoundKey.WorldMusic(10) { ModId = null },
            new AssetSoundKey.AmbientMusic(0) { ModId = null },
            new AssetSoundKey.WorldMusic(4) { ModId = null },
            new AssetSoundKey.AmbientMusic(2) { ModId = null },
            new AssetSoundKey.WorldMusic(6) { ModId = null },
            new AssetSoundKey.AmbientMusic(9) { ModId = null },
            new AssetSoundKey.WorldMusic(1) { ModId = null },
            new AssetSoundKey.AmbientMusic(8) { ModId = null },
            new AssetSoundKey.WorldMusic(3) { ModId = null }
        ];

        MusicQueue queue = Assert.NotNull(world.Music.Queue);

        Assert.That(queue.Tracks, Is.EqualTo(tracks));

        session.World.DispatchCommand(new WorldStartGameCommand());
        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        MusicQueue queueAfterFirstTurn = Assert.NotNull(world.Music.Queue);

        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(player2.Id));
        Assert.That(queueAfterFirstTurn.Tracks, Is.EqualTo(tracks));

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        MusicQueue queueAfterSecondTurn = Assert.NotNull(world.Music.Queue);

        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(player1.Id));
        Assert.That(queueAfterSecondTurn.Tracks, Is.EqualTo(tracks));
    }

    [Test]
    public async Task PerspectiveOnAiTurnTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(Gold: 250, DeathMana: 1, RuneMana: 2, LifeMana: 3, InfernalMana: 4, GroveMana: 5)
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(Gold: 900, DeathMana: 91, RuneMana: 92, LifeMana: 93, InfernalMana: 94, GroveMana: 95)
        };

        WorldCapital humanCapital = TestHelpers.SimpleCapital(
            new WorldFortificationId("HumanCapital"),
            human.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldCapital aiCapital = TestHelpers.SimpleCapital(
            new WorldFortificationId("AiCapital"),
            ai.Id,
            new WorldPosition(9, 9),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithCapital(humanCapital)
            .WithCapital(aiCapital)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        IReadOnlyList<AssetSoundKey> tracks =
        [
            new AssetSoundKey.AmbientMusic(3) { ModId = null },
            new AssetSoundKey.WorldMusic(7) { ModId = null },
            new AssetSoundKey.AmbientMusic(5) { ModId = null },
            new AssetSoundKey.WorldMusic(9) { ModId = null },
            new AssetSoundKey.AmbientMusic(7) { ModId = null },
            new AssetSoundKey.WorldMusic(8) { ModId = null },
            new AssetSoundKey.AmbientMusic(6) { ModId = null },
            new AssetSoundKey.WorldMusic(0) { ModId = null },
            new AssetSoundKey.AmbientMusic(10) { ModId = null },
            new AssetSoundKey.WorldMusic(5) { ModId = null },
            new AssetSoundKey.AmbientMusic(1) { ModId = null },
            new AssetSoundKey.WorldMusic(2) { ModId = null },
            new AssetSoundKey.AmbientMusic(4) { ModId = null },
            new AssetSoundKey.WorldMusic(10) { ModId = null },
            new AssetSoundKey.AmbientMusic(0) { ModId = null },
            new AssetSoundKey.WorldMusic(4) { ModId = null },
            new AssetSoundKey.AmbientMusic(2) { ModId = null },
            new AssetSoundKey.WorldMusic(6) { ModId = null },
            new AssetSoundKey.AmbientMusic(9) { ModId = null },
            new AssetSoundKey.WorldMusic(1) { ModId = null },
            new AssetSoundKey.AmbientMusic(8) { ModId = null },
            new AssetSoundKey.WorldMusic(3) { ModId = null }
        ];

        MusicQueue queue = Assert.NotNull(world.Music.Queue);

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));
        Assert.That(queue.Tracks, Is.EqualTo(tracks));

        session.World.DispatchCommand(new WorldStartGameCommand());
        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        MusicQueue queueAfterAiTurn = Assert.NotNull(world.Music.Queue);

        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(human.Id));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));
        Assert.That(queueAfterAiTurn.Tracks, Is.EqualTo(tracks));

        WorldStatusViewModel expectedStatus = new(
            human.Id,
            "Turn 1",
            new ResourceSetViewModel(new WorldResourceSet(350, 26, 2, 3, 4, 5), new WorldResourceSet(250, 1, 2, 3, 4, 5), ResourceSetProjection.All),
            new WorldIncomeViewModel(new WorldGetPlayerInfoCommand.Result(
                TotalIncome: new WorldResourceSet(100, 25, 0, 0, 0, 0),
                CapitalIncome: new WorldResourceSet(100, 25, 0, 0, 0, 0),
                CitiesIncome: WorldResourceSet.Empty,
                ResourceNodesIncome: WorldResourceSet.Empty,
                PurchasableUnitIds: [])),
            new WorldTerrainViewModel([
                new WorldTerrainRowViewModel(new AssetSpriteKey.CityShield(WorldRace.Undead, IsCapital: true) { ModId = null }, "Undead Hordes", 0, IsViewPlayer: true),
                new WorldTerrainRowViewModel(new AssetSpriteKey.CityShield(WorldRace.Heretic, IsCapital: true) { ModId = null }, "Legions of the Damned", 0, IsViewPlayer: false)
            ]));

        Assert.That(world.Status, Is.EqualTo(expectedStatus));
    }

    [Test]
    public async Task CameraFocusOnBattleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition attacker = TestHelpers.SimpleUnitDefinition("Unit_Attacker", maxHitpoints: 100, initiative: 50, damage: 50) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6
        };
        UnitDefinition defender = TestHelpers.SimpleUnitDefinition("Unit_Defender", maxHitpoints: 10, initiative: 40, damage: 5) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6
        };
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(attacker)
            .AddUnit(defender)
            .Build();

        WorldCapital humanCapital = TestHelpers.SimpleCapital(
            new WorldFortificationId("HumanCapital"),
            human.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("AiStack"),
            ai.Id,
            new WorldPosition(8, 8),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("attacker"), attacker.Id, 100, 3, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("HumanStack"),
            human.Id,
            new WorldPosition(9, 8),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("defender"), defender.Id, 10, 4, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, ai.Id))
            .WithDefinition(attacker)
            .WithDefinition(defender)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithCapital(humanCapital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(aiStack)
            .WithStack(humanStack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite unitSprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation unitAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [unitSprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => unitSprite, long.MaxValue)
            .ResolveAnimation(_ => unitAnimation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(human.Id));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));

        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(aiStack.Id, humanStack.Position, AvoidBattles: false));

        Assert.That(gameModel.Snapshot.BattleState, Is.Not.Null);
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(9, 8)));
    }

    [Test]
    public async Task CameraFocusOnCaptureTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldCapital humanCapital = TestHelpers.SimpleCapital(
            new WorldFortificationId("HumanCapital"),
            human.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Heretic, 1),
            WorldResourceSet.Empty);
        WorldCity humanCity = TestHelpers.SimpleCity(
            new WorldFortificationId("HumanCity"),
            cityDefinition,
            human.Id,
            new WorldPosition(8, 8),
            UnitGrid<WorldUnit>.Empty);

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("AiStack"),
            ai.Id,
            new WorldPosition(5, 9),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, ai.Id))
            .WithDefinition(leader)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithCapital(humanCapital)
            .WithCity(humanCity)
            .WithStack(aiStack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(human.Id));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));

        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(aiStack.Id, humanCity.Entrance, AvoidBattles: false));

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(6, 9)));

        world.CompleteAnimation();

        WorldCity capturedCity = Assert.IsOfType<WorldCity>(gameModel.Snapshot.WorldState.Fortifications[humanCity.Id]);

        Assert.That(capturedCity.OwnerId, Is.EqualTo(ai.Id));
        Assert.That(world.CameraFocus, Is.EqualTo(humanCity.Entrance));
        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.Pause(TimeSpan.FromSeconds(0.75))));

        world.CompleteAnimation();

        Assert.That(world.RenderRequest.Animation, Is.Null);
    }

    [Test]
    public async Task CameraFocusOnScenarioPopupTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(8, 8),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        ScenarioLocationDefinition zone = new(
            new ScenarioLocationId("Zone1"),
            new ScenarioTextId("Greeting"),
            new WorldPosition(6, 6),
            0);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventEnteringZoneCondition(zone.Id)],
            Effects: [new ScenarioEventPopupEffect(new ScenarioTextId("Welcome."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: false, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .WithStack(stack)
            .WithScenarioLocation(zone)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);
        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(stack.Id, zone.Position, AvoidBattles: false));

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(7, 7)));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.Pause(TimeSpan.FromSeconds(0.25))));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(6, 6)));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ScenarioEventPopupViewModel>());
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(6, 6)));
    }

    [Test]
    public async Task CameraFocusOnUnfogTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer other = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map) with { IsAi = true };
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(8, 8),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        ScenarioLocationDefinition zone = new(
            new ScenarioLocationId("Zone1"),
            new ScenarioTextId("Greeting"),
            new WorldPosition(6, 6),
            0);

        ScenarioLocationDefinition crypt = new(
            new ScenarioLocationId("Crypt"),
            new ScenarioTextId("Crypt"),
            new WorldPosition(8, 1),
            2);

        ScenarioLocationDefinition watchtower = new(
            new ScenarioLocationId("Watchtower"),
            new ScenarioTextId("Watchtower"),
            new WorldPosition(1, 2),
            2);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventEnteringZoneCondition(zone.Id)],
            Effects:
            [
                new ScenarioEventUnfogEffect(crypt.Id, Reveal: true, Radius: null, [other.Id]),
                new ScenarioEventUnfogEffect(watchtower.Id, Reveal: true, Radius: null, [player.Id]),
                new ScenarioEventPopupEffect(new ScenarioTextId("The watchtower is in sight."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: false, IsPortraitTriggerer: false)
            ],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(other.LordId, other.Race, LordCategory.Warrior))
            .WithPlayer(other)
            .WithCapital(capital)
            .WithStack(stack)
            .WithScenarioLocation(zone)
            .WithScenarioLocation(crypt)
            .WithScenarioLocation(watchtower)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);
        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(stack.Id, zone.Position, AvoidBattles: false));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.Pause(TimeSpan.FromSeconds(0.75))));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(1, 2)));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.Pause(TimeSpan.FromSeconds(0.25))));
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(6, 6)));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ScenarioEventPopupViewModel>());
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(6, 6)));

        gameViewModel.EscapeCommand.Execute(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(6, 6)));
    }

    [Test]
    public async Task CameraFocusOnLeaderUpgradeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                Race = WorldRace.Undead
            };
        UnitModifierDefinition banner = TestHelpers.SimpleModifier("banner");
        LeaderUpgradeDefinition upgrade = new(
            player.LordId,
            banner.Id,
            MinLevel: 1,
            LeaderCategory: null,
            Priority: 80,
            new GlobalTextId("nameBanner"),
            new GlobalTextId("descriptionBanner"));

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player.Id,
                new WorldPosition(8, 8),
                TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
                movementPoints: 6) with
            {
                PendingLeaderUpgrades = 1
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(banner)
            .WithLeaderUpgrade(upgrade)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(4, 4)));

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<LeaderUpgradeViewModel>());
        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(8, 8)));
    }

    [Test]
    public void SpellCursorTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldSpellDefinition restore = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("restore"), new WorldRestoreMovementSpellEffect(50));

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(restore)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.UpdateHover(new WorldPosition(2, 0), null);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with { Cursors = [] }));

        world.SelectAction(new WorldCursorAction.CastSpell(new WorldSpellDefinitionId("restore")));

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors =
            [
                new WorldRenderState.Cursor(new WorldPosition(2, 0), 1344, Theme.World.SpellCursorInnerColor, Theme.World.SpellCursorOuterColor, 1.0)
            ],
            Reach = new WorldRenderState.ReachOverlay([new WorldPosition(2, 0)])
        }));

        world.CancelSelectedActionCommand.Execute(null);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with { Cursors = [] }));
    }

    [Test]
    public void SpellCursorTypeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldSpellDefinitionId restoreId = new("restore");

        WorldSpellDefinition restore = new(
            restoreId,
            new GlobalTextId("Restoration"),
            new GlobalTextId("description"),
            new GlobalTextId("effect"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [restoreId])
        };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom, false)
                .Build(),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(restore)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.UpdateHover(new WorldPosition(0, 0), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.SelectUnit));

        world.SelectAction(new WorldCursorAction.CastSpell(restoreId));

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.CastSpell));

        world.UpdateHover(new WorldPosition(2, 0), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.CastSpellInvalid));

        world.ClearHover();

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));

        world.UpdateHover(new WorldPosition(0, 0), null);
        world.CancelSelectedActionCommand.Execute(null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.SelectUnit));
    }

    [Test]
    public async Task ClickOnCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 1),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City"),
            cityDefinition,
            player.Id,
            new WorldPosition(5, 5),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(5, 7),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(5, 7), null, 1);
        world.UpdateHover(new WorldPosition(5, 5), null);
        await world.HandleMapClickAsync(new WorldPosition(5, 5), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(5, 5), 5440, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(5, 7),
            [
                new WorldRenderState.PathStep(new WorldPosition(5, 6), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(5, 5), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(5, 5), null, 1);
        world.CompleteAnimation();

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(5, 5)));
    }

    [Test]
    public async Task ClickOnCityBodyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 1),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City"),
            cityDefinition,
            player.Id,
            new WorldPosition(5, 5),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(5, 7),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(5, 7), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 3), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ManagementScreenViewModel>());
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(5, 7)));
        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [],
            SelectedPath = null
        }));
    }

    [Test]
    public async Task ClickNearCityEntranceTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 1),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City"),
            cityDefinition,
            player.Id,
            new WorldPosition(5, 5),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(5, 7),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(5, 7), null, 1);
        world.UpdateHover(new WorldPosition(4, 4), null);
        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.EnterCity));
        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(5, 5), 5440, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(5, 7),
            [
                new WorldRenderState.PathStep(new WorldPosition(5, 6), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(5, 5), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        world.CompleteAnimation();
        world.CompleteAnimation();

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(5, 5)));

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, screen }));
    }

    [Test]
    public async Task ClickOnEnemyCityBodyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Heretic, 1),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City"),
            cityDefinition,
            enemy.Id,
            new WorldPosition(5, 5),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(5, 7),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithCity(city)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(5, 7), null, 1);
        world.UpdateHover(new WorldPosition(3, 3), null);
        await world.HandleMapClickAsync(new WorldPosition(3, 3), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(5, 5), 5440, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(5, 7),
            [
                new WorldRenderState.PathStep(new WorldPosition(5, 6), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(5, 5), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(3, 3), null, 1);
        world.CompleteAnimation();

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(5, 5)));
    }

    [Test]
    public async Task ClickOnSiteTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldTrainerSite site = new(
            Id: new WorldSiteId("trainer"),
            Footprint: new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(4, 6),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(4, 6), null, 1);
        world.UpdateHover(new WorldPosition(4, 4), null);
        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(4, 4), 4416, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(4, 6),
            [
                new WorldRenderState.PathStep(new WorldPosition(4, 5), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(4, 4), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        world.CompleteAnimation();

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(4, 5)));
    }

    [Test]
    public async Task ClickOnSiteBodyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldTrainerSite site = new(
            Id: new WorldSiteId("trainer"),
            Footprint: new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(4, 6),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(4, 6), null, 1);
        world.UpdateHover(new WorldPosition(2, 2), null);
        await world.HandleMapClickAsync(new WorldPosition(2, 2), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(4, 4), 4416, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(4, 6),
            [
                new WorldRenderState.PathStep(new WorldPosition(4, 5), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(4, 4), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(2, 2), null, 1);
        world.CompleteAnimation();

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(4, 5)));
    }

    [Test]
    public async Task EventsBeforeGameStartTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects: [new ScenarioEventPopupEffect(new ScenarioTextId("Greetings Milord!"), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.Null);

        gameViewModel.ShowScreen(world);

        LoadingScreenViewModel loading = Assert.IsOfType<LoadingScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(loading.Message, Is.EqualTo("Loading world…"));
        Assert.That(loading.RevealDuration, Is.EqualTo(TimeSpan.Zero));
        Assert.That(loading.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Wait));

        world.CompleteGameStart();
        CloseTurnIncome(gameViewModel);

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);

        Assert.That(
            popup.Messages,
            Is.EqualTo(new ScenarioEventPopupMessageViewModel[]
            {
                new(new ScenarioEventPopupMessage([new ScenarioTextSpan("Greetings Milord!", ScenarioTextSpanType.Text)], Emote: null, "", PortraitKey: null, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("Greetings Milord!")) { ModId = null }))
            }));
    }

    [Test]
    public async Task StackResponseSoundTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(1, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        TestAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        audioPlayer.Actions.Clear();
        world.Update(TimeSpan.FromSeconds(60), TimeSpan.Zero);

        Assert.That(audioPlayer.Actions, Is.Empty);

        await world.HandleMapClickAsync(new WorldPosition(1, 1), null, 1);
        world.SelectStackItemCommand.Execute(stack.Id);

        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:stack-unit-response/leader/2"]));

        audioPlayer.Actions.Clear();
        world.Update(TimeSpan.FromSeconds(180), TimeSpan.Zero);
        world.Update(TimeSpan.FromSeconds(180), TimeSpan.Zero);

        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:stack-unit-idle/leader/0", "Sound:stack-unit-idle/leader/0"]));
    }

    [Test]
    public async Task StackDeathSoundTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 3);
        UnitDefinition summonDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("summon", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 1) with
            {
                Category = UnitCategory.Summon
            };

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(summonDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack summonedStack = TestHelpers.SimpleStack(
                new WorldStackId("Summon"),
                player.Id,
                new WorldPosition(2, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(TestHelpers.SimpleUnit(new WorldUnitId("summon"), summonDefinition), GridPosition.FrontBottom)]),
                movementPoints: 6) with
            {
                ExpirationTurn = 1
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(summonDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithStack(summonedStack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        TestAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        audioPlayer.Actions.Clear();

        await world.EndTurnCommand.ExecuteAsync(null);

        Assert.That(gameModel.Snapshot.WorldState.Stacks.Keys, Is.EqualTo([new WorldStackId("Stack")]));
        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:stack-unit-death/summon"]));
    }

    [Test]
    public async Task StackAttackSoundTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 3);
        UnitDefinition defenderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 3);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(defenderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack defenderStack = TestHelpers.SimpleStack(
            new WorldStackId("Defender"),
            enemy.Id,
            new WorldPosition(1, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("defender"), defenderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithStack(defenderStack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        TestAudioPlayer audioPlayer = new();
        TestAssetPreloader preloader = new();

        TestAssetProviderBuilder assetBuilder = new();
        Sprite unitSprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation unitAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [unitSprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => unitSprite, long.MaxValue)
            .ResolveAnimation(_ => unitAnimation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithAssetPreloader(preloader)
            .WithAudioPlayer(audioPlayer)
            .Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        audioPlayer.Actions.Clear();

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);

        Assert.That(gameModel.Snapshot.BattleState, Is.Not.Null);
        Assert.That(audioPlayer.Actions, Is.EqualTo([
            "Sound:stack-unit-attack/leader",
            "Sound:world-battle-start"
        ]));

        audioPlayer.Actions.Clear();
        world.CompleteAnimation();
        preloader.CompleteInitial();

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<BattleScreenViewModel>());
        Assert.That(audioPlayer.Actions, Is.EqualTo([
            "Stop:ambient-music/3,world-music/7,ambient-music/5,world-music/9,ambient-music/7,world-music/8,ambient-music/6,world-music/0,ambient-music/10,world-music/5,ambient-music/1,world-music/2,ambient-music/4,world-music/10,ambient-music/0,world-music/4,ambient-music/2,world-music/6,ambient-music/9,world-music/1,ambient-music/8,world-music/3",
            "Music:battle-music/5,battle-music/0,battle-music/2,battle-music/1,battle-music/3,battle-music/4"
        ]));
    }

    [Test]
    public async Task ConsecutivePauseAnimationsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6, 'U');

        UnitDefinition rodLeaderDefinition = TestHelpers.SimpleUnitDefinition("rod-leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Rod,
            LeaderAbilities = LeaderAbility.Rod,
            Leadership = 1,
            MovementPoints = 20
        };

        WorldPlayer computer = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(rodLeaderDefinition)
            .Build();

        WorldStack first = TestHelpers.SimpleStack(
            new WorldStackId("First"),
            computer.Id,
            new WorldPosition(2, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("rodLeader"), rodLeaderDefinition.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 20);

        WorldStack second = TestHelpers.SimpleStack(
            new WorldStackId("Second"),
            computer.Id,
            new WorldPosition(2, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("rodLeader2"), rodLeaderDefinition.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(rodLeaderDefinition)
            .WithTurnInfo(new WorldTurnInfo(1, computer.Id))
            .WithDefinition(TestHelpers.SimpleLord(computer.LordId, computer.Race, LordCategory.Warrior))
            .WithPlayer(computer)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithStack(first)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(second)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldCreateRodCommand(first.Id, new WorldPosition(3, 1)));
        await gameModel.World.DispatchCommandAsync(new WorldCreateRodCommand(second.Id, new WorldPosition(3, 4)));

        Assert.That(world.RenderRequest.Animation, Is.InstanceOf<WorldAnimationState.Pause>());

        WorldRenderComposer composer = new(gameModel.Definitions, GameScenarioProvider.Empty, new TestMetadataProviderBuilder().Build());
        AnimationPlayback<WorldRenderState.WorldAnimation> playback = new();
        TimeSpan now = TimeSpan.Zero;

        for (int frame = 0; frame < 100; frame++)
        {
            WorldRenderState state = composer.Compose(world.RenderRequest);

            playback.Register(state.Animation, now);

            if (playback.TryComplete(now))
            {
                world.CompleteAnimation();
            }

            now += TimeSpan.FromSeconds(1);
        }

        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.RenderRequest.State, Is.SameAs(gameModel.Snapshot.WorldState));
    }

    [Test]
    public async Task AnimationAcrossRefreshesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6, 'U');

        UnitDefinition rodLeaderDefinition = TestHelpers.SimpleUnitDefinition("rod-leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Rod,
            LeaderAbilities = LeaderAbility.Rod,
            Leadership = 1,
            MovementPoints = 20
        };

        WorldPlayer computer = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(300, 0, 0, 0, 0, 0)
        };
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Human, map);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(rodLeaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("First"),
            computer.Id,
            new WorldPosition(2, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("rodLeader"), rodLeaderDefinition.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(rodLeaderDefinition)
            .WithTurnInfo(new WorldTurnInfo(1, computer.Id))
            .WithDefinition(TestHelpers.SimpleLord(computer.LordId, computer.Race, LordCategory.Warrior))
            .WithPlayer(computer)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldCreateRodCommand(stack.Id, new WorldPosition(3, 1)));

        WorldAnimationState? animation = world.RenderRequest.Animation;

        Assert.That(animation, Is.InstanceOf<WorldAnimationState.Pause>());

        gameViewModel.DevTools.IsFogEnabled = false;

        Assert.That(world.RenderRequest.Animation, Is.SameAs(animation));
    }

    [Test]
    public async Task PickUpBagTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        ItemDefinition potion = new(
            new ItemDefinitionId("Potion"),
            new GlobalTextId("Healing potion"),
            new GlobalTextId("Heals 50 hit points"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);
        ItemDefinition elixir = new(
            new ItemDefinitionId("Elixir"),
            new GlobalTextId("Elixir of life"),
            new GlobalTextId("Heals 50 hit points"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldInventory items = new(
        [
            new WorldItem(new WorldItemId("Potion"), potion.Id, Charges: null),
            new WorldItem(new WorldItemId("Elixir"), elixir.Id, Charges: null),
            new WorldItem(new WorldItemId("SecondPotion"), potion.Id, Charges: null)
        ]);

        WorldBag bag = new(
            new WorldBagId("Bag1"),
            new WorldPosition(2, 0),
            new WorldObjectVariant(0),
            items,
            AiPriority: 3);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(potion)
            .WithDefinition(elixir)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithBag(bag)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(2, 0), null);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(2, 0), 1344, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(1, 0)));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Inventory, Is.EqualTo(items));
        Assert.That(gameModel.Snapshot.WorldState.Bags, Is.Empty);
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        world.CompleteAnimation();

        LootScreenViewModel loot = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(loot.Title, Is.EqualTo(new TextSpans([new TextSpan("Treasure", TextStyle.None)])));
        Assert.That(loot.Text, Is.EqualTo("You received 3 items."));
        Assert.That(
            loot.Items,
            Is.EqualTo(new LootItem[]
            {
                new("2 × Healing potion", "Heals 50 hit points", new IconViewModel.Item(new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(potion.Id)) { ModId = null })),
                new("Elixir of life", "Heals 50 hit points", new IconViewModel.Item(new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(elixir.Id)) { ModId = null }))
            }));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);
    }

    [Test]
    public async Task BagCursorTypeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldBag bag = new(
            new WorldBagId("Bag1"),
            new WorldPosition(2, 0),
            new WorldObjectVariant(0),
            new WorldInventory([new WorldItem(new WorldItemId("BagItem"), new ItemDefinitionId("Item1"), Charges: null)]),
            AiPriority: 3);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithBag(bag)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.UpdateHover(new WorldPosition(2, 0), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(2, 0), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.TakeBag));

        world.UpdateHover(new WorldPosition(1, 0), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Move));
    }

    [Test]
    public async Task PickUpAdjacentBagTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        ItemDefinition potion = new(
            new ItemDefinitionId("Potion"),
            new GlobalTextId("Healing potion"),
            new GlobalTextId("Heals 50 hit points"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);

        WorldItem potionItem = new(new WorldItemId("Potion"), potion.Id, Charges: null);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldBag bag = new(
            new WorldBagId("Bag1"),
            new WorldPosition(1, 0),
            new WorldObjectVariant(0),
            new WorldInventory([potionItem]),
            AiPriority: 3);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(potion)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithBag(bag)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 0)));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].MovementPoints, Is.EqualTo(6));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Inventory, Is.EqualTo(new WorldInventory([potionItem])));
        Assert.That(gameModel.Snapshot.WorldState.Bags, Is.Empty);

        LootScreenViewModel loot = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(loot.Title, Is.EqualTo(new TextSpans([new TextSpan("Treasure", TextStyle.None)])));
        Assert.That(loot.Text, Is.EqualTo("You received an item."));
        Assert.That(
            loot.Items,
            Is.EqualTo(new LootItem[]
            {
                new("Healing potion", "Heals 50 hit points", new IconViewModel.Item(new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(potion.Id)) { ModId = null }))
            }));
    }

    [Test]
    public async Task ScenarioLostInBattlePopupTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition escort = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("escort", maxHitpoints: 10, initiative: 10, damage: 1),
            movementPoints: 6, leadership: 6);
        UnitDefinition slayer = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("slayer", maxHitpoints: 100, initiative: 100, damage: 100),
            movementPoints: 6, leadership: 6);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(escort)
            .AddUnit(slayer)
            .Build();

        WorldStack escortStack = TestHelpers.SimpleStack(
            new WorldStackId("escort"),
            human.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("escort"), escort.Id, 10, 0, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);
        WorldStack slayerStack = TestHelpers.SimpleStack(
            new WorldStackId("slayer"),
            enemy.Id,
            new WorldPosition(2, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("slayer"), slayer.Id, 100, 0, 1, [], null, false), new GridPosition(0, 0))]),
            movementPoints: 6);

        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Heretic],
            [WorldRace.Heretic],
            [new ScenarioEventDestroyingStackCondition(new ScenarioStackReference.Stack(escortStack.Id))],
            [
                new ScenarioEventPopupEffect(
                    new ScenarioTextId("Bethrezen is dead!"),
                    ScenarioEventPopupAudience.AllPlayers,
                    null,
                    IsPortraitLeft: true,
                    IsPortraitTriggerer: true),
                new ScenarioEventWinEffect(WinnerId: null)
            ],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(escort)
            .WithDefinition(slayer)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(escortStack)
            .WithStack(slayerStack)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite unitSprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation unitAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [unitSprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => unitSprite, long.MaxValue)
            .ResolveAnimation(_ => unitAnimation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        HotseatTurnScreenViewModel hotseatTurn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        hotseatTurn.Close();
        CloseTurnIncome(gameViewModel);

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        BattleScreenViewModel battle = Assert.IsOfType<BattleScreenViewModel>(gameViewModel.TopScreen);

        battle.StartTransition();

        await battle.CompleteTransitionAsync();
        battle.AutoResolveCommand.Execute(null);

        ConfirmPromptViewModel autoResolvePrompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await autoResolvePrompt.ConfirmCommand.ExecuteAsync(null);
        battle.Close();
        CloseTurnIncome(gameViewModel);
        await battle.CompleteTransitionAsync();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);
        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.Pause(TimeSpan.FromSeconds(0.25))));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);
        Assert.That(popup.Messages, Is.EqualTo([
            new ScenarioEventPopupMessageViewModel(new ScenarioEventPopupMessage(
                [new ScenarioTextSpan("Bethrezen is dead!", ScenarioTextSpanType.Text)],
                Emote: null,
                "name",
                new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("slayer")) { ModId = null },
                IsPortraitLeft: true,
                Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("Bethrezen is dead!")) { ModId = null }))
        ]));

        popup.CloseCommand.Execute(null);

        GameEndedScreenViewModel gameEnded = Assert.IsOfType<GameEndedScreenViewModel>(gameViewModel.TopScreen);
        Assert.That(gameEnded.IsVictory, Is.False);
        Assert.That(gameEnded.Title, Is.EqualTo("Defeat"));
        Assert.That(gameEnded.Debriefing, Is.EqualTo([new ScenarioTextSpan("test-scenario:DEBUNKL:0", ScenarioTextSpanType.Text)]));
    }

    [Test]
    public async Task TurnStartSoundTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer computer = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map) with { IsAi = true };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, human.Id))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(computer.LordId, computer.Race, LordCategory.Warrior))
            .WithPlayer(computer)
            .BuildSession();

        TestAudioPlayer audioPlayer = new();
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        audioPlayer.Actions.Clear();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:turn-start"]));

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());
        CloseTurnIncome(gameViewModel);

        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:turn-start"]));

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());
        CloseTurnIncome(gameViewModel);

        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:turn-start", "Sound:turn-start"]));
    }

    [Test]
    public async Task CityRiotEndSoundTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 1),
            WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
                new WorldFortificationId("City1"),
                cityDefinition,
                human.Id,
                new WorldPosition(3, 3),
                UnitGrid<WorldUnit>.Empty) with
            {
                RiotTurns = 1
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, human.Id))
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithCity(city)
            .BuildSession();

        TestAudioPlayer audioPlayer = new();
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        audioPlayer.Actions.Clear();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:turn-start"]));
    }

    [Test]
    public async Task InspectOnSiteSoundTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldMerchantSite site = new(
            Id: new WorldSiteId("merchant"),
            Footprint: new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            Items: [],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        TestAudioPlayer audioPlayer = new();
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        audioPlayer.Actions.Clear();

        world.InspectStackCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ManagementScreenViewModel>());
        Assert.That(audioPlayer.Actions, Is.Empty);
    }

    [Test]
    public async Task EscapeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectAction(new WorldCursorAction.CastSpell(new WorldSpellDefinitionId("restore")));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(world.ActionPromptText, Is.Null);

        gameViewModel.EscapeCommand.Execute(null);

        GameMenuViewModel menu = Assert.IsOfType<GameMenuViewModel>(gameViewModel.TopScreen);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, menu }));
            Assert.That(menu.SaveTip, Is.Null);
            Assert.That(menu.SaveGameCommand.CanExecute(null), Is.True);
        }

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));

        gameViewModel.EscapeCommand.Execute(null);

        GameMenuViewModel reopenedMenu = Assert.IsOfType<GameMenuViewModel>(gameViewModel.TopScreen);
        reopenedMenu.Game.OpenSettingsCommand.Execute(null);

        SettingsScreenViewModel settings = Assert.IsOfType<SettingsScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, reopenedMenu, settings }));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, reopenedMenu }));

        await reopenedMenu.Game.ExitGameCommand.ExecuteAsync(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([gameViewModel.RootScreen]));
        Assert.That(gameViewModel.RootScreen, Is.InstanceOf<MainMenuScreenViewModel>());
    }

    [Test]
    public void CancelSelectedActionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectAction(new WorldCursorAction.CastSpell(new WorldSpellDefinitionId("restore")));

        Assert.That(world.ActionPromptText, Is.EqualTo("Select a target for the spell on the map."));

        world.CancelSelectedActionCommand.Execute(null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
            Assert.That(world.ActionPromptText, Is.Null);
            Assert.That(gameViewModel.Alert.Current, Is.Null);
        }
    }

    [Test]
    public void CityPartiallyVisibleInfoTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["?????", "?????", "?????", "???.?"])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Dwarf, 1), WorldResourceSet.Empty))
            .WithCity(new WorldCity(
                Id: new WorldFortificationId("city"),
                NameTextId: new ScenarioTextId("Hemwyk Court"),
                DefinitionId: new WorldCityDefinitionId(WorldRace.Dwarf, 1),
                OwnerId: player.Id,
                SubraceId: TestHelpers.NeutralSubrace.Id,
                Footprint: new WorldFootprint(new WorldPosition(0, 0), 4, 4),
                Garrison: UnitGrid<WorldUnit>.Empty,
                Inventory: WorldInventory.Empty,
                AiPriority: 1,
                RiotTurns: 0,
                GrowthTurn: 0))
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.HandleMapRightClick(new WorldPosition(0, 0), null);

        WorldFortificationInfoViewModel info = Assert.IsOfType<WorldFortificationInfoViewModel>(world.PositionInfo);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Title, Is.EqualTo("Hemwyk Court"));
            Assert.That(FormatLines(info.Lines), Is.EqualTo(["City level: 1", "Owner: Mountain Clans", "Hit point regeneration per turn: 10%"]));
            Assert.That(info.Note, Is.Null);
            Assert.That(info.StackTitle, Is.Null);
            Assert.That(info.Stack.Units, Is.Empty);
            Assert.That(info.Garrison.Units, Is.Empty);
        }
    }

    [Test]
    public void UnexploredCityInfoTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["?????", "?????", "?????", "?????"])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Dwarf, 1), WorldResourceSet.Empty))
            .WithCity(new WorldCity(
                Id: new WorldFortificationId("city"),
                NameTextId: new ScenarioTextId("Hemwyk Court"),
                DefinitionId: new WorldCityDefinitionId(WorldRace.Dwarf, 1),
                OwnerId: player.Id,
                SubraceId: TestHelpers.NeutralSubrace.Id,
                Footprint: new WorldFootprint(new WorldPosition(0, 0), 4, 4),
                Garrison: UnitGrid<WorldUnit>.Empty,
                Inventory: WorldInventory.Empty,
                AiPriority: 1,
                RiotTurns: 0,
                GrowthTurn: 0))
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.HandleMapRightClick(new WorldPosition(0, 0), null);

        Assert.That(world.PositionInfo, Is.Null);
    }

    [Test]
    public void RuinInfoTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar([".....", ".....", ".....", "....."])
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithRuin(new WorldRuin(
                Id: new WorldFortificationId("ruin"),
                NameTextId: new ScenarioTextId("Abandoned Farm"),
                Footprint: new WorldFootprint(new WorldPosition(0, 0), 3, 3),
                Variant: new WorldObjectVariant(0),
                Garrison: UnitGrid<WorldUnit>.Empty,
                Resources: WorldResourceSet.Empty,
                Item: null,
                LooterId: null,
                AiPriority: 1))
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.HandleMapRightClick(new WorldPosition(0, 1), null);

        WorldTileInfoViewModel info = Assert.IsOfType<WorldTileInfoViewModel>(world.PositionInfo);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Title, Is.EqualTo("Abandoned Farm"));
            Assert.That(FormatLines(info.Lines), Is.EqualTo(["Unexplored"]));
        }
    }

    [Test]
    public void CityStackInfoTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitDefinition guard = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 50, initiative: 40, damage: 5);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(3, 3),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(guard)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithDefinition(TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Dwarf, 2), WorldResourceSet.Empty))
            .WithCity(new WorldCity(
                Id: new WorldFortificationId("city"),
                NameTextId: new ScenarioTextId("Hemwyk Court"),
                DefinitionId: new WorldCityDefinitionId(WorldRace.Dwarf, 2),
                OwnerId: player.Id,
                SubraceId: TestHelpers.NeutralSubrace.Id,
                Footprint: new WorldFootprint(new WorldPosition(0, 0), 4, 4),
                Garrison: TestHelpers.SingleUnitGrid(new WorldUnitId("guard"), guard),
                Inventory: WorldInventory.Empty,
                AiPriority: 1,
                RiotTurns: 0,
                GrowthTurn: 0))
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.HandleMapRightClick(new WorldPosition(3, 3), null);

        WorldFortificationInfoViewModel info = Assert.IsOfType<WorldFortificationInfoViewModel>(world.PositionInfo);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(info.Title, Is.EqualTo("Hemwyk Court"));
            Assert.That(FormatLines(info.Lines), Is.EqualTo(["City level: 2", "Owner: Mountain Clans", "Hit point regeneration per turn: 15%"]));
            Assert.That(info.Note, Is.Null);
            Assert.That(info.StackTitle, Is.EqualTo("name's party"));
            Assert.That(info.Stack.Units, Is.EqualTo(new WorldUnitGroupInfoUnitViewModel[]
            {
                new(new AssetSpriteKey.UnitFace(leader.Id) { ModId = null }, "name", 100, 100, IsAlive: true, HighLevelRank: 0, Row: 2, Column: 1, ColumnSpan: 1, Statuses: [])
            }));
            Assert.That(info.Stack.IsFacingLeft, Is.False);
            Assert.That(info.Garrison.Units, Is.EqualTo(new WorldUnitGroupInfoUnitViewModel[]
            {
                new(new AssetSpriteKey.UnitFace(guard.Id) { ModId = null }, "name", 50, 50, IsAlive: true, HighLevelRank: 0, Row: 2, Column: 0, ColumnSpan: 1, Statuses: [])
            }));
            Assert.That(info.Garrison.IsFacingLeft, Is.True);
        }
    }

    [Test]
    public async Task ThiefActionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();
        UnitDefinition enemyLeader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("enemy-leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        WorldStack enemyStack = TestHelpers.SimpleStack(
            new WorldStackId("enemy"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("enemyLeader"), enemyLeader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(thief)
            .WithDefinition(enemyLeader)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.PoisonStack, 90))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Spy, 100))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealItem, 80))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Assassinate, 50))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.CounterfeitOrders, 60))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Duel, 100))
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(thiefStack)
            .WithStack(enemyStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(thiefStack.Position, null, 1);
        world.UpdateHover(enemyStack.Position, null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Negotiate));

        await world.HandleMapClickAsync(enemyStack.Position, null, 1);
        await world.HandleMapClickAsync(enemyStack.Position, null, 1);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        world.CompleteAnimation();

        ThiefActionScreenViewModel thiefScreen = Assert.IsOfType<ThiefActionScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(FormatThiefActions(thiefScreen), Is.EqualTo([
            WorldThiefActionType.PoisonStack,
            WorldThiefActionType.Spy,
            WorldThiefActionType.Duel,
            WorldThiefActionType.StealItem,
            WorldThiefActionType.Assassinate,
            WorldThiefActionType.CounterfeitOrders
        ]));
        Assert.That(gameModel.Snapshot.BattleState, Is.Null);
        Assert.That(gameModel.Snapshot.WorldState.Stacks[thiefStack.Id], Is.EqualTo(thiefStack with
        {
            Position = new WorldPosition(1, 0),
            Direction = WorldStackDirection.SouthEast,
            MovementPoints = 18
        }));

        gameViewModel.CloseScreen(thiefScreen);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);

        await world.HandleMapClickAsync(enemyStack.Position, null, 1);
        await world.HandleMapClickAsync(enemyStack.Position, null, 1);

        thiefScreen = Assert.IsOfType<ThiefActionScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(FormatThiefActions(thiefScreen), Is.EqualTo([
            WorldThiefActionType.PoisonStack,
            WorldThiefActionType.Spy,
            WorldThiefActionType.Duel,
            WorldThiefActionType.StealItem,
            WorldThiefActionType.Assassinate,
            WorldThiefActionType.CounterfeitOrders
        ]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[thiefStack.Id], Is.EqualTo(thiefStack with
        {
            Position = new WorldPosition(1, 0),
            Direction = WorldStackDirection.SouthEast,
            MovementPoints = 18
        }));

        gameViewModel.CloseScreen(thiefScreen);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task EnterSiteTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldMerchantSite site = new(
            Id: new WorldSiteId("merchant"),
            Footprint: new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            Items: [],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(7, 4),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leaderDefinition),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        TestAudioPlayer audioPlayer = new();
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(stack.Position, null, 1);
        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        audioPlayer.Actions.Clear();

        world.CompleteAnimation();

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));

        world.CompleteAnimation();

        ManagementScreenViewModel siteScreen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, siteScreen }));
        Assert.That(siteScreen.Tab, Is.InstanceOf<MerchantTabViewModel>());
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(5, 4)));
        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:site-enter"]));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);

        siteScreen.Close();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task EnterSiteAdjacentTileTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldMerchantSite site = new(
            Id: new WorldSiteId("merchant"),
            Footprint: new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            Items: [],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leaderDefinition),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        TestAudioPlayer audioPlayer = new();
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(stack.Position, null, 1);
        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        audioPlayer.Actions.Clear();
        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);

        ManagementScreenViewModel siteScreen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, siteScreen }));
        Assert.That(siteScreen.Tab, Is.InstanceOf<MerchantTabViewModel>());
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(5, 4)));
        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:site-enter"]));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);

        siteScreen.Close();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task EnterSiteOutOfReachTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldMerchantSite site = new(
            Id: new WorldSiteId("merchant"),
            Footprint: new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            Items: [],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(6, 4),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leaderDefinition),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        TestAudioPlayer audioPlayer = new();
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(stack.Position, null, 1);
        audioPlayer.Actions.Clear();

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);

        Assert.That(audioPlayer.Actions, Is.Empty);
        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(6, 4)));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task ThiefActionSiteTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();
        ItemDefinition potion = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.PotionHeal,
            new WorldResourceSet(50, 0, 0, 0, 0, 0),
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);

        WorldMerchantSite site = new(
            Id: new WorldSiteId("merchant"),
            Footprint: new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            Items: [new WorldMerchantItem(potion.Id, 1)],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player.Id,
            new WorldPosition(6, 4),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(thief)
            .WithDefinition(potion)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMerchant, 60))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .WithStack(thiefStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(thiefStack.Position, null, 1);
        world.UpdateHover(new WorldPosition(3, 3), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Negotiate));

        await world.HandleMapClickAsync(new WorldPosition(3, 3), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 3), null, 1);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        world.CompleteAnimation();

        ThiefActionScreenViewModel thiefScreen = Assert.IsOfType<ThiefActionScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(FormatThiefActions(thiefScreen), Is.EqualTo([WorldThiefActionType.StealMerchant]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[thiefStack.Id], Is.EqualTo(thiefStack with
        {
            Position = new WorldPosition(5, 4),
            Direction = WorldStackDirection.NorthWest,
            MovementPoints = 18
        }));

        gameViewModel.CloseScreen(thiefScreen);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task ThiefActionUngarrisonedCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();
        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Heretic, 1), WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDefinition,
            player2.Id,
            new WorldPosition(3, 3),
            UnitGrid<WorldUnit>.Empty);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player1.Id,
            new WorldPosition(5, 3),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(thief)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Spy, 100))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.PoisonCity, 90))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealGold, 80))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealSpell, 70))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Assassinate, 50))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.CounterfeitOrders, 60))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Bribe, 60))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.RiotCity, 50))
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithCity(city)
            .WithStack(thiefStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(thiefStack.Position, null, 1);
        world.UpdateHover(new WorldPosition(2, 2), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Negotiate));

        await world.HandleMapClickAsync(new WorldPosition(2, 2), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 2), null, 1);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        world.CompleteAnimation();

        ThiefActionScreenViewModel thiefScreen = Assert.IsOfType<ThiefActionScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(FormatThiefActions(thiefScreen), Is.EqualTo([
            WorldThiefActionType.Spy,
            WorldThiefActionType.PoisonCity,
            WorldThiefActionType.StealGold,
            WorldThiefActionType.StealSpell,
            WorldThiefActionType.Assassinate,
            WorldThiefActionType.CounterfeitOrders,
            WorldThiefActionType.Bribe,
            WorldThiefActionType.RiotCity
        ]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[thiefStack.Id], Is.EqualTo(thiefStack with
        {
            Position = new WorldPosition(4, 3),
            Direction = WorldStackDirection.NorthWest,
            MovementPoints = 18
        }));

        gameViewModel.CloseScreen(thiefScreen);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task RuinLootTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 5);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 100),
            movementPoints: 10, leadership: 6);
        UnitDefinition guard = TestHelpers.SimpleUnitDefinition("Guard", maxHitpoints: 10, initiative: 1, damage: 1);
        ItemDefinition potion = new(
            new ItemDefinitionId("Potion"),
            new GlobalTextId("Healing potion"),
            new GlobalTextId("Heals 50 hit points"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);

        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 10);

        WorldRuin ruin = new(
            Id: new WorldFortificationId("Ruin1"),
            NameTextId: new ScenarioTextId("Ruin"),
            Footprint: FortificationCalculator.CreateFootprint(new WorldPosition(2, 2), FortificationCalculator.RuinFootprint),
            Variant: new WorldObjectVariant(0),
            Garrison: new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("guard"), guard), GridPosition.FrontBottom, guard.IsLarge)
                .Build(),
            Resources: new WorldResourceSet(200, 0, 0, 0, 0, 0),
            Item: potion.Id,
            LooterId: null,
            AiPriority: 3);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(guard)
            .WithDefinition(potion)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithRuin(ruin)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite unitSprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation unitAnimation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [unitSprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => unitSprite, long.MaxValue)
            .ResolveAnimation(_ => unitAnimation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 2), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 2), null, 1);

        world.CompleteAnimation();

        BattleScreenViewModel battle = Assert.IsOfType<BattleScreenViewModel>(gameViewModel.TopScreen);

        battle.StartTransition();

        await battle.CompleteTransitionAsync();
        battle.AutoResolveCommand.Execute(null);

        ConfirmPromptViewModel autoResolvePrompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await autoResolvePrompt.ConfirmCommand.ExecuteAsync(null);
        battle.Close();
        await battle.CompleteTransitionAsync();
        world.CompleteAnimation();

        LootScreenViewModel loot = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(loot.Title, Is.EqualTo(new TextSpans([new TextSpan("You are victorious!", TextStyle.None)])));
        Assert.That(loot.Text, Is.EqualTo("You found treasure."));
        Assert.That(loot.Resources, Is.EqualTo(new ResourceSetViewModel(new WorldResourceSet(200, 0, 0, 0, 0, 0), ResourceSetProjection.All)));
        Assert.That(
            loot.Items,
            Is.EqualTo(new LootItem[]
            {
                new("Healing potion", "Heals 50 hit points", new IconViewModel.Item(new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(potion.Id)) { ModId = null }))
            }));

        loot.Close();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);
    }

    [Test]
    public void InfoTilePriorityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 3);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map);
        UnitDefinition knight = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                NameTextId = new GlobalTextId("Knight")
            };
        UnitDefinition archer = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                NameTextId = new GlobalTextId("Archer")
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(knight)
            .WithDefinition(archer)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(TestHelpers.SimpleStack(new WorldStackId("Knight"), player.Id, new WorldPosition(1, 1), TestHelpers.SingleUnitGrid(new WorldUnitId("knight"), knight), movementPoints: 6))
            .WithStack(TestHelpers.SimpleStack(new WorldStackId("Archer"), player.Id, new WorldPosition(3, 1), TestHelpers.SingleUnitGrid(new WorldUnitId("archer"), archer), movementPoints: 6))
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.HandleMapRightClick(new WorldPosition(1, 1), new WorldPosition(3, 1));

        WorldStackInfoViewModel info = Assert.IsOfType<WorldStackInfoViewModel>(world.PositionInfo);

        Assert.That(info.LeaderName, Is.EqualTo("Knight"));
    }

    [Test]
    public void InfoEmptyTileHitObjectTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 3);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map);
        UnitDefinition knight = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                NameTextId = new GlobalTextId("Knight")
            };
        UnitDefinition archer = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                NameTextId = new GlobalTextId("Archer")
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(knight)
            .WithDefinition(archer)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(TestHelpers.SimpleStack(new WorldStackId("Knight"), player.Id, new WorldPosition(1, 1), TestHelpers.SingleUnitGrid(new WorldUnitId("knight"), knight), movementPoints: 6))
            .WithStack(TestHelpers.SimpleStack(new WorldStackId("Archer"), player.Id, new WorldPosition(3, 1), TestHelpers.SingleUnitGrid(new WorldUnitId("archer"), archer), movementPoints: 6))
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.HandleMapRightClick(new WorldPosition(2, 1), new WorldPosition(3, 1));

        WorldStackInfoViewModel info = Assert.IsOfType<WorldStackInfoViewModel>(world.PositionInfo);

        Assert.That(info.LeaderName, Is.EqualTo("Archer"));
    }

    [Test]
    public async Task ThiefActionMineResultTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();
        UnitDefinition enemyLeader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("enemy-leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player1.Id,
            new WorldPosition(1, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        WorldStack enemyStack = TestHelpers.SimpleStack(
            new WorldStackId("enemy"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("enemyLeader"), enemyLeader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(0, 0))
            .WithDefinition(thief)
            .WithDefinition(enemyLeader)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.PoisonStack, 90))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Spy, 100))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealItem, 80))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Assassinate, 50))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.CounterfeitOrders, 60))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Duel, 100))
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(thiefStack)
            .WithStack(enemyStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(thiefStack.Position, null, 1);
        await world.HandleMapClickAsync(enemyStack.Position, null, 1);
        await world.HandleMapClickAsync(enemyStack.Position, null, 1);

        ThiefActionScreenViewModel thiefScreen = Assert.IsOfType<ThiefActionScreenViewModel>(gameViewModel.TopScreen);

        await thiefScreen.Actions[1].SelectCommand.ExecuteAsync(null);

        ThiefActionResultScreenViewModel result = Assert.IsOfType<ThiefActionResultScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(result.Title, Is.EqualTo(new TextSpans([new TextSpan("Success!", TextStyle.None)])));
        Assert.That(result.Text, Is.EqualTo("Your spy has infiltrated the enemy ranks. Right-click enemy parties and cities to reveal information about them!"));
        Assert.That(result.ActionName, Is.EqualTo("Spy-name"));
        Assert.That(result.ActionIcon, Is.EqualTo(IconMoniker.ThiefActionSpy));
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.ImageKey, Is.EqualTo(new AssetSpriteKey.ThiefActionImage(WorldThiefActionType.Spy, IsLarge: true) { ModId = null }));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);
    }

    [Test]
    public async Task ThiefActionMineFailedResultTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();
        UnitDefinition enemyLeader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("enemy-leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player1.Id,
            new WorldPosition(1, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        WorldStack enemyStack = TestHelpers.SimpleStack(
            new WorldStackId("enemy"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("enemyLeader"), enemyLeader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(99, 99))
            .WithDefinition(thief)
            .WithDefinition(enemyLeader)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.PoisonStack, 90))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Spy, 100))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealItem, 80))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Assassinate, 50))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.CounterfeitOrders, 60))
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Duel, 100))
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(thiefStack)
            .WithStack(enemyStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(thiefStack.Position, null, 1);
        await world.HandleMapClickAsync(enemyStack.Position, null, 1);
        await world.HandleMapClickAsync(enemyStack.Position, null, 1);

        ThiefActionScreenViewModel thiefScreen = Assert.IsOfType<ThiefActionScreenViewModel>(gameViewModel.TopScreen);

        await thiefScreen.Actions[0].SelectCommand.ExecuteAsync(null);

        ThiefActionResultScreenViewModel result = Assert.IsOfType<ThiefActionResultScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(result.Title, Is.EqualTo(new TextSpans([new TextSpan("Failure!", TextStyle.None)])));
        Assert.That(result.Text, Is.EqualTo("Your thief has been captured and executed!"));
        Assert.That(result.ActionName, Is.EqualTo("PoisonStack-name"));
        Assert.That(result.ActionIcon, Is.EqualTo(IconMoniker.ThiefActionPoisonStack));
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.ImageKey, Is.EqualTo(new AssetSpriteKey.ThiefActionImage(WorldThiefActionType.PoisonStack, IsLarge: true) { ModId = null }));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);
    }

    [Test]
    public async Task ThiefActionTheirResultTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            ai.Id,
            new WorldPosition(1, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("human"),
            human.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, ai.Id))
            .WithRandom(new TestSequenceRandomProvider(0, 0))
            .WithDefinition(thief)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.PoisonStack, 90))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(thiefStack)
            .WithStack(humanStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldThiefActionCommand(thiefStack.Id, new WorldThiefPoisonAction(humanStack.Position)));

        ThiefActionResultScreenViewModel result = Assert.IsOfType<ThiefActionResultScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(result.Title, Is.EqualTo(new TextSpans([new TextSpan("Thief actions", TextStyle.None)])));
        Assert.That(result.Text, Is.EqualTo("Player2 has poisoned your party."));
        Assert.That(result.ActionName, Is.EqualTo("PoisonStack-name"));
        Assert.That(result.ActionIcon, Is.EqualTo(IconMoniker.ThiefActionPoisonStack));
        Assert.That(result.ImageKey, Is.EqualTo(new AssetSpriteKey.ThiefActionImage(WorldThiefActionType.PoisonStack, IsLarge: true) { ModId = null }));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task SpyDiscoveryMineTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with { SpiedPlayers = [new WorldPlayerId(2)] };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("human"),
            human.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("human"), leader),
            movementPoints: 6);

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("ai"),
            ai.Id,
            new WorldPosition(2, 2),
            TestHelpers.SingleUnitGrid(new WorldUnitId("ai"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, ai.Id))
            .WithRandom(new TestSequenceRandomProvider(0))
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Spy, 90))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());
        CloseTurnIncome(gameViewModel);

        ThiefActionResultScreenViewModel result = Assert.IsOfType<ThiefActionResultScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(result.Title, Is.EqualTo(new TextSpans([new TextSpan("Thief actions", TextStyle.None)])));
        Assert.That(result.Text, Is.EqualTo("Player2, Lord of the Legions of the Damned, has discovered the spy you infiltrated in their army. The spy has been captured and executed!"));
        Assert.That(result.ActionName, Is.EqualTo("Spy-name"));
        Assert.That(result.ActionIcon, Is.EqualTo(IconMoniker.ThiefActionSpy));
        Assert.That(result.IsSuccess, Is.False);

        gameViewModel.EscapeCommand.Execute(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task SpyDiscoveryTheirTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true, SpiedPlayers = [new WorldPlayerId(1)] };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldStack humanStack = TestHelpers.SimpleStack(
            new WorldStackId("human"),
            human.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("human"), leader),
            movementPoints: 6);

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("ai"),
            ai.Id,
            new WorldPosition(2, 2),
            TestHelpers.SingleUnitGrid(new WorldUnitId("ai"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithTurnInfo(new WorldTurnInfo(1, human.Id))
            .WithRandom(new TestSequenceRandomProvider(0))
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.Spy, 90))
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(humanStack)
            .WithStack(aiStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());

        ThiefActionResultScreenViewModel result = Assert.IsOfType<ThiefActionResultScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(result.Title, Is.EqualTo(new TextSpans([new TextSpan("Thief actions", TextStyle.None)])));
        Assert.That(result.Text, Is.EqualTo("Player2, Lord of the Legions of the Damned, had infiltrated a spy in your army. The spy has been captured and executed!"));
        Assert.That(result.ActionName, Is.EqualTo("Spy-name"));
        Assert.That(result.ActionIcon, Is.EqualTo(IconMoniker.ThiefActionSpy));
        Assert.That(result.IsSuccess, Is.False);

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task StackActionsTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.Rod
            };
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 1),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City"),
            cityDefinition,
            player.Id,
            new WorldPosition(5, 5),
            UnitGrid<WorldUnit>.Empty);

        WorldUnit leader = new(new WorldUnitId("leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false);
        WorldUnit soldier = new(new WorldUnitId("soldier"), soldierDefinition.Id, 30, 0, soldierDefinition.Level, [], null, false);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack"),
                player.Id,
                new WorldPosition(5, 5),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [
                        (leader, GridPosition.FrontBottom),
                        (soldier, GridPosition.FrontCenter)
                    ]),
                movementPoints: 20) with
            {
                PendingLeaderUpgrades = 1
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(world.StackActions, Is.Null);

        await world.HandleMapClickAsync(new WorldPosition(5, 5), null, 1);

        Assert.That(world.StackActions, Is.EqualTo(new WorldStackActionsViewModel(
            [
                new WorldStackActionItemViewModel("Learn a new ability (1)", IconMoniker.LearnAbility, "L", IsAvailable: true, IsHighlighted: true, new WorldStackAction.LearnAbility(stack.Id)),
                new WorldStackActionItemViewModel("Plant rod", IconMoniker.PlantRod, "R", IsAvailable: true, IsHighlighted: false, new WorldStackAction.CreateRod(stack.Id)),
                new WorldStackActionItemViewModel("Destroy rod", IconMoniker.DestroyRod, "Shift+R", IsAvailable: false, IsHighlighted: false, new WorldStackAction.DestroyRod(stack.Id))
            ])));
        Assert.That(world.InspectStackCommand.CanExecute(null), Is.True);

        await world.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.CreateRod(stack.Id));

        Assert.That(world.ActionPromptText, Is.EqualTo("Select a tile to plant a rod on."));
        Assert.That(world.ActionPromptCost, Is.EqualTo(new ResourceSetViewModel(new WorldResourceSet(150, 0, 0, 0, 0, 0), ResourceSetProjection.All)));

        await world.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.DestroyRod(stack.Id));

        Assert.That(world.ActionPromptText, Is.EqualTo("Select a rod to destroy."));

        world.CancelSelectedActionCommand.Execute(null);

        Assert.That(world.ActionPromptText, Is.Null);

        await world.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.LearnAbility(stack.Id));

        LeaderUpgradeViewModel upgradeScreen = Assert.IsOfType<LeaderUpgradeViewModel>(gameViewModel.TopScreen);

        gameViewModel.CloseScreen(upgradeScreen);

        world.InspectStackCommand.Execute(null);

        ManagementScreenViewModel partyScreen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        Assert.IsOfType<StackTabViewModel>(partyScreen.Tab);
        partyScreen.Close();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task StackActionsRodTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 20, leadership: 3) with
            {
                LeaderAbilities = LeaderAbility.Rod
            };
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 1),
            WorldResourceSet.Empty);

        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City"),
            cityDefinition,
            player.Id,
            new WorldPosition(5, 5),
            UnitGrid<WorldUnit>.Empty);

        WorldStack outside = TestHelpers.SimpleStack(
            new WorldStackId("Outside"),
            player.Id,
            new WorldPosition(1, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("outside-leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 20);
        WorldStack nearRod = TestHelpers.SimpleStack(
            new WorldStackId("NearRod"),
            player.Id,
            new WorldPosition(6, 2),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("rod-leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 20);
        WorldStack inCity = TestHelpers.SimpleStack(
            new WorldStackId("InCity"),
            player.Id,
            new WorldPosition(5, 5),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("city-leader"), leaderDefinition.Id, 100, 0, leaderDefinition.Level, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithPlayer(enemy)
            .WithCity(city)
            .WithRod(new WorldRod(new WorldRodId("rod"), enemy.Id, new WorldPosition(6, 1)))
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(outside)
            .WithStack(nearRod)
            .WithStack(inCity)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(1, 1), null, 1);

        Assert.That(world.StackActions, Is.EqualTo(new WorldStackActionsViewModel(
            [
                new WorldStackActionItemViewModel("Plant rod", IconMoniker.PlantRod, "R", IsAvailable: true, IsHighlighted: false, new WorldStackAction.CreateRod(outside.Id)),
                new WorldStackActionItemViewModel("Destroy rod", IconMoniker.DestroyRod, "Shift+R", IsAvailable: false, IsHighlighted: false, new WorldStackAction.DestroyRod(outside.Id))
            ])));
        Assert.That(world.ActivateStackActionCommand.CanExecute(new WorldStackAction.CreateRod(outside.Id)), Is.True);
        Assert.That(world.ActivateStackActionCommand.CanExecute(new WorldStackAction.DestroyRod(outside.Id)), Is.False);
        Assert.That(world.ActivateStackActionCommand.CanExecute(new WorldStackAction.Exchange(outside.Id)), Is.False);

        await world.HandleMapClickAsync(new WorldPosition(6, 2), null, 1);

        Assert.That(world.StackActions, Is.EqualTo(new WorldStackActionsViewModel(
            [
                new WorldStackActionItemViewModel("Plant rod", IconMoniker.PlantRod, "R", IsAvailable: true, IsHighlighted: false, new WorldStackAction.CreateRod(nearRod.Id)),
                new WorldStackActionItemViewModel("Destroy rod", IconMoniker.DestroyRod, "Shift+R", IsAvailable: true, IsHighlighted: true, new WorldStackAction.DestroyRod(nearRod.Id))
            ])));

        await world.HandleMapClickAsync(new WorldPosition(5, 5), null, 1);

        Assert.That(world.StackActions, Is.EqualTo(new WorldStackActionsViewModel(
            [
                new WorldStackActionItemViewModel("Plant rod", IconMoniker.PlantRod, "R", IsAvailable: true, IsHighlighted: false, new WorldStackAction.CreateRod(inCity.Id)),
                new WorldStackActionItemViewModel("Destroy rod", IconMoniker.DestroyRod, "Shift+R", IsAvailable: false, IsHighlighted: false, new WorldStackAction.DestroyRod(inCity.Id))
            ])));
    }

    [Test]
    public async Task StackActionsThiefTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(thiefStack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(thiefStack.Position, null, 1);

        Assert.That(world.StackActions, Is.EqualTo(new WorldStackActionsViewModel([])));
        Assert.That(world.InspectStackCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task StackItemMovementTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldSubrace subrace = new(new WorldSubraceId("undead"), player.Id, WorldSubraceType.Undead, new WorldObjectVariant(1));

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 2, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack ready = TestHelpers.SimpleStack(
                new WorldStackId("Ready"),
                player.Id,
                new WorldPosition(0, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 2) with
            {
                SubraceId = subrace.Id
            };

        WorldStack exhausted = TestHelpers.SimpleStack(
                new WorldStackId("Exhausted"),
                player.Id,
                new WorldPosition(2, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader2"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 0) with
            {
                SubraceId = subrace.Id
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(ready)
            .WithStack(exhausted)
            .WithSubrace(subrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Exhausted | unit-event-portrait/leader | name | level 1 | 0 / 2 | - | - | -",
            "Ready | unit-event-portrait/leader | name | level 1 | 2 / 2 | - | - | -"
        ]));
        Assert.That(world.IsViewPlayerTurn, Is.True);
        Assert.That(world.IsEndTurnHighlighted, Is.False);

        IReadOnlyList<WorldStackItemViewModel> items = [.. world.StackItems];

        world.SelectStackItemCommand.Execute(ready.Id);

        Assert.That(world.StackActions, Is.EqualTo(new WorldStackActionsViewModel([])));

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Exhausted | unit-event-portrait/leader | name | level 1 | 0 / 2 | - | - | -",
            "Ready | unit-event-portrait/leader | name | level 1 | 0 / 2 | selected | - | -"
        ]));
        Assert.That(world.StackActions, Is.EqualTo(new WorldStackActionsViewModel(
            [
                new WorldStackActionItemViewModel("Exchange", IconMoniker.Exchange, "X", IsAvailable: true, IsHighlighted: true, new WorldStackAction.Exchange(ready.Id))
            ])));
        Assert.That(world.ActivateStackActionCommand.CanExecute(new WorldStackAction.Exchange(ready.Id)), Is.False);
        Assert.That(world.StackItems, Is.EqualTo(items).Using<WorldStackItemViewModel>(ReferenceEquals));
        Assert.That(world.IsEndTurnHighlighted, Is.False);

        world.CompleteAnimation();

        Assert.That(world.IsEndTurnHighlighted, Is.True);
        Assert.That(world.ActivateStackActionCommand.CanExecute(new WorldStackAction.Exchange(ready.Id)), Is.True);
    }

    [Test]
    public async Task UnreachableTileTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".^.",
            ".^.",
            ".^."
        ]);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 1), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 1), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [],
            SelectedPath = null
        }));
        Assert.That(gameViewModel.Alert.Current, Is.EqualTo(new Alert(AlertType.Error, IconMoniker.Warning, "The party cannot reach that location", Details: null)));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 1)));
    }

    [Test]
    public async Task MountainTileTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".^.",
            ".^.",
            ".^."
        ]);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 1), null, 1);
        world.UpdateHover(new WorldPosition(1, 1), null);
        await world.HandleMapClickAsync(new WorldPosition(1, 1), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [],
            SelectedPath = null
        }));
        Assert.That(gameViewModel.Alert.Current, Is.Null);
        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 1)));
    }

    [Test]
    public async Task LandmarkTileTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithDefinition(new WorldLandmarkDefinition(
                new WorldLandmarkDefinitionId("landmark"),
                new GlobalTextId("Ancient Obelisk"),
                new GlobalTextId("desc"),
                WorldLandmarkType.Structure,
                false,
                1,
                1))
            .WithLandmark(new WorldLandmark(
                Id: new WorldLandmarkId("landmark1"),
                DefinitionId: new WorldLandmarkDefinitionId("landmark"),
                Footprint: new WorldFootprint(new WorldPosition(1, 1), 1, 1)))
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 1), null, 1);
        world.UpdateHover(new WorldPosition(1, 1), null);
        await world.HandleMapClickAsync(new WorldPosition(1, 1), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [],
            SelectedPath = null
        }));
        Assert.That(gameViewModel.Alert.Current, Is.Null);
        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 1)));
    }

    [Test]
    public async Task ResourceNodeTileTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithResourceNode(new WorldResourceNode(
                Id: new WorldResourceNodeId("crystal"),
                Position: new WorldPosition(1, 1),
                ResourceType: WorldResourceType.LifeMana,
                AiPriority: 1))
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 1), null, 1);
        world.UpdateHover(new WorldPosition(1, 1), null);
        await world.HandleMapClickAsync(new WorldPosition(1, 1), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [],
            SelectedPath = null
        }));
        Assert.That(gameViewModel.Alert.Current, Is.Null);
        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 1)));
    }

    [Test]
    public async Task InspectOnSiteTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);

        WorldMerchantSite site = new(
            Id: new WorldSiteId("merchant"),
            Footprint: new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            Items: [],
            VisitorIds: [],
            AiPriority: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leaderDefinition),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectStackItemCommand.Execute(stack.Id);

        Assert.That(world.StackActions, Is.EqualTo(new WorldStackActionsViewModel([])));

        world.InspectStackCommand.Execute(null);

        ManagementScreenViewModel partyScreen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, partyScreen }));
        Assert.IsOfType<StackTabViewModel>(partyScreen.Tab);
    }

    [Test]
    public async Task ClickSelectedStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(1, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.UpdateHover(new WorldPosition(1, 0), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.SelectUnit));

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        world.UpdateHover(new WorldPosition(1, 0), null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Stack | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -"
        ]));
        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Stack | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -"
        ]));

        world.InspectStackCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, screen }));
        Assert.IsOfType<StackTabViewModel>(screen.Tab);
    }

    [Test]
    public async Task ClickCityShieldTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Human, 1),
            WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City"),
            cityDefinition,
            player.Id,
            new WorldPosition(5, 5),
            UnitGrid<WorldUnit>.Empty);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(5, 5),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCity(city)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(5, 5), null, 1);
        world.UpdateHover(new WorldPosition(5, 5), null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.ViewCity));

        await world.HandleMapClickAsync(new WorldPosition(5, 5), null, 1);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(gameViewModel.Screens, Is.EqualTo(new AbstractScreenViewModel[] { world, screen }));
        Assert.IsOfType<CityTabViewModel>(screen.Tab);
    }

    [Test]
    public async Task ClickStackFigureTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldStack first = TestHelpers.SimpleStack(
            new WorldStackId("First"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);
        WorldStack second = TestHelpers.SimpleStack(
            new WorldStackId("Second"),
            player.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(first)
            .WithStack(second)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.UpdateHover(new WorldPosition(1, 0), new WorldPosition(2, 0));

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.SelectUnit));

        await world.HandleMapClickAsync(new WorldPosition(1, 0), new WorldPosition(2, 0), 1);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "First | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -",
            "Second | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -"
        ]));

        world.UpdateHover(new WorldPosition(1, 0), new WorldPosition(0, 0));

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.SelectUnit));

        world.UpdateHover(new WorldPosition(1, 0), new WorldPosition(2, 0));

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Move));

        await world.HandleMapClickAsync(new WorldPosition(1, 0), new WorldPosition(0, 0), 1);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "First | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -",
            "Second | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[second.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));
    }

    [Test]
    public async Task HoverStackMarkerOutOfReachTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldStack first = TestHelpers.SimpleStack(
            new WorldStackId("First"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 2);
        WorldStack second = TestHelpers.SimpleStack(
            new WorldStackId("Second"),
            player.Id,
            new WorldPosition(4, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(first)
            .WithStack(second)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(3, 0), new WorldPosition(4, 0));

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors =
            [
                new WorldRenderState.Cursor(new WorldPosition(4, 0), 2078, Theme.World.HoverCursorInnerColor, Theme.World.HoverCursorOuterColor, 1.0)
            ],
            Reach = new WorldRenderState.ReachOverlay([new WorldPosition(0, 0), new WorldPosition(1, 0)])
        }));
    }

    [Test]
    public async Task AdjacentEnemyStacksTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 10, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(1, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);
        WorldStack left = TestHelpers.SimpleStack(
            new WorldStackId("Left"),
            player2.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 10);
        WorldStack right = TestHelpers.SimpleStack(
            new WorldStackId("Right"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader3"), leader),
            movementPoints: 10);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithStack(left)
            .WithStack(right)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        world.UpdateHover(new WorldPosition(0, 0), new WorldPosition(2, 0));

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors =
            [
                new WorldRenderState.Cursor(new WorldPosition(2, 0), 1054, Theme.World.HoverCursorInnerColor, Theme.World.HoverCursorOuterColor, 1.0)
            ]
        }));

        await world.HandleMapClickAsync(new WorldPosition(0, 0), new WorldPosition(2, 0), 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors =
            [
                new WorldRenderState.Cursor(new WorldPosition(2, 0), 1054, Theme.World.Path.AttackInnerColor, Theme.World.Path.AttackOuterColor, 1.0)
            ],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(1, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.AttackInnerColor, Theme.World.Path.AttackOuterColor, "5")
            ])
        }));
    }

    [Test]
    public async Task AttackPromptTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 10, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);
        WorldStack enemy = TestHelpers.SimpleStack(
            new WorldStackId("Enemy"),
            player2.Id,
            new WorldPosition(3, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 10);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithStack(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        AttackPromptViewModel prompt = Assert.IsOfType<AttackPromptViewModel>(gameViewModel.TopScreen);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(prompt.PortraitKey, Is.EqualTo(new AssetSpriteKey.UnitEventPortrait(ScenarioEventPortraitId.Unit(leader.Id)) { ModId = null }));
            Assert.That(prompt.Message.Text, Is.EqualTo("The path to the destination leads into battle with name."));
            Assert.That(prompt.IsTargetKnown, Is.True);
        }

        prompt.CloseCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 0)));

        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        AttackPromptViewModel reopenedPrompt = Assert.IsOfType<AttackPromptViewModel>(gameViewModel.TopScreen);

        await reopenedPrompt.ConfirmCommand.ExecuteAsync(null);
        world.CompleteAnimation();

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));
        Assert.That(gameModel.ActiveBattle, Is.Not.Null);
    }

    [Test]
    public async Task AttackPromptFoggedEnemyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["...??"])
        };
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 10, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);
        WorldStack enemy = TestHelpers.SimpleStack(
            new WorldStackId("Enemy"),
            player2.Id,
            new WorldPosition(3, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 10);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithStack(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        AttackPromptViewModel prompt = Assert.IsOfType<AttackPromptViewModel>(gameViewModel.TopScreen);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(prompt.PortraitKey, Is.Null);
            Assert.That(prompt.Message.Text, Is.EqualTo("The path to the destination leads into battle with an unknown enemy."));
            Assert.That(prompt.IsTargetKnown, Is.False);
        }
    }

    [Test]
    public async Task AttackPromptConcealedEnemyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 10, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);
        WorldStack enemy = TestHelpers.SimpleStack(
                new WorldStackId("Enemy"),
                player2.Id,
                new WorldPosition(3, 0),
                TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
                movementPoints: 10) with
            {
                Concealed = true
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithStack(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        AttackPromptViewModel prompt = Assert.IsOfType<AttackPromptViewModel>(gameViewModel.TopScreen);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(prompt.PortraitKey, Is.Null);
            Assert.That(prompt.Message.Text, Is.EqualTo("The path to the destination leads into battle with an unknown enemy."));
            Assert.That(prompt.IsTargetKnown, Is.False);
        }
    }

    [Test]
    public async Task AttackClickedEnemyTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 10, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);
        WorldStack enemy = TestHelpers.SimpleStack(
            new WorldStackId("Enemy"),
            player2.Id,
            new WorldPosition(3, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 10);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithStack(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        world.CompleteAnimation();

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));
        Assert.That(gameModel.ActiveBattle, Is.Not.Null);
    }

    [Test]
    public async Task EscapeDeselectsStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(1, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Stack | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));

        gameViewModel.EscapeCommand.Execute(null);

        GameMenuViewModel menu = Assert.IsOfType<GameMenuViewModel>(gameViewModel.TopScreen);
        gameViewModel.CloseScreen(menu);

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        world.SelectAction(new WorldCursorAction.CastSpell(new WorldSpellDefinitionId("restore")));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(world.ActionPromptText, Is.Null);
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Stack | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -"
        ]));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Stack | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));
    }

    [Test]
    public void TabSelectsStacksTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldStack alpha = TestHelpers.SimpleStack(
            new WorldStackId("Alpha"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);
        WorldStack bravo = TestHelpers.SimpleStack(
            new WorldStackId("Bravo"),
            player.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 6);
        WorldStack charlie = TestHelpers.SimpleStack(
            new WorldStackId("Charlie"),
            player.Id,
            new WorldPosition(4, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader3"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(alpha)
            .WithStack(bravo)
            .WithStack(charlie)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        List<WorldPosition> cameraFocusRequests = [];
        world.CameraFocusRequested += (position, _) => cameraFocusRequests.Add(position);

        world.SelectNextStackCommand.Execute(null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -",
            "Charlie | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));

        world.SelectNextStackCommand.Execute(null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -",
            "Charlie | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));

        world.SelectPreviousStackCommand.Execute(null);
        world.SelectPreviousStackCommand.Execute(null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -",
            "Charlie | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -"
        ]));

        world.SelectNextStackCommand.Execute(null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -",
            "Charlie | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));
        Assert.That(cameraFocusRequests, Is.EqualTo([
            new WorldPosition(0, 0),
            new WorldPosition(2, 0),
            new WorldPosition(0, 0),
            new WorldPosition(4, 0),
            new WorldPosition(0, 0)
        ]));
    }

    [Test]
    public async Task FinishStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldSubrace subrace = new(new WorldSubraceId("undead"), player.Id, WorldSubraceType.Undead, new WorldObjectVariant(1));

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldStack alpha = TestHelpers.SimpleStack(
                new WorldStackId("Alpha"),
                player.Id,
                new WorldPosition(0, 0),
                TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
                movementPoints: 6) with
            {
                SubraceId = subrace.Id
            };
        WorldStack bravo = TestHelpers.SimpleStack(
                new WorldStackId("Bravo"),
                player.Id,
                new WorldPosition(2, 0),
                TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
                movementPoints: 0) with
            {
                SubraceId = subrace.Id
            };
        WorldStack charlie = TestHelpers.SimpleStack(
                new WorldStackId("Charlie"),
                player.Id,
                new WorldPosition(4, 0),
                TestHelpers.SingleUnitGrid(new WorldUnitId("leader3"), leader),
                movementPoints: 6) with
            {
                SubraceId = subrace.Id
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(alpha)
            .WithStack(bravo)
            .WithStack(charlie)
            .WithSubrace(subrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        List<WorldPosition> cameraFocusRequests = [];
        world.CameraFocusRequested += (position, _) => cameraFocusRequests.Add(position);

        Assert.That(world.FinishStackCommand.CanExecute(null), Is.False);

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);

        Assert.That(world.FinishStackCommand.CanExecute(null), Is.True);

        world.FinishStackCommand.Execute(null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | finished | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 0 / 6 | - | - | -",
            "Charlie | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -"
        ]));
        Assert.That(cameraFocusRequests, Is.EqualTo([new WorldPosition(4, 0)]));
        Assert.That(world.IsEndTurnHighlighted, Is.False);

        world.FinishStackCommand.Execute(null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | finished | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 0 / 6 | - | - | -",
            "Charlie | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | finished | -"
        ]));
        Assert.That(cameraFocusRequests, Is.EqualTo([new WorldPosition(4, 0)]));
        Assert.That(world.IsEndTurnHighlighted, Is.True);
        Assert.That(world.FinishStackCommand.CanExecute(null), Is.False);

        world.SelectStackItemCommand.Execute(alpha.Id);

        Assert.That(world.FinishStackCommand.CanExecute(null), Is.False);

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        world.CompleteAnimation();

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 4 / 6 | selected | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 0 / 6 | - | - | -",
            "Charlie | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | finished | -"
        ]));
        Assert.That(world.IsEndTurnHighlighted, Is.False);
        Assert.That(world.FinishStackCommand.CanExecute(null), Is.True);

        await world.EndTurnCommand.ExecuteAsync(null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -",
            "Charlie | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));
    }

    [Test]
    public async Task ExhaustedStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldStack alpha = TestHelpers.SimpleStack(
            new WorldStackId("Alpha"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 2);
        WorldStack bravo = TestHelpers.SimpleStack(
            new WorldStackId("Bravo"),
            player.Id,
            new WorldPosition(4, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(alpha)
            .WithStack(bravo)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        List<WorldPosition> cameraFocusRequests = [];
        world.CameraFocusRequested += (position, _) => cameraFocusRequests.Add(position);

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        world.CompleteAnimation();

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 0 / 6 | selected | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));
        Assert.That(cameraFocusRequests, Is.EqualTo([new WorldPosition(1, 0)]));
        Assert.That(world.FinishStackCommand.CanExecute(null), Is.False);

        world.SelectNextStackCommand.Execute(null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 0 / 6 | - | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 6 / 6 | selected | - | -"
        ]));
        Assert.That(cameraFocusRequests, Is.EqualTo([new WorldPosition(1, 0), new WorldPosition(4, 0)]));
    }

    [Test]
    public async Task HotseatTurnTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer first = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer second = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(first.LordId, first.Race, LordCategory.Warrior))
            .WithPlayer(first)
            .WithDefinition(TestHelpers.SimpleLord(second.LordId, second.Race, LordCategory.Warrior))
            .WithPlayer(second)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        HotseatTurnScreenViewModel firstTurn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(firstTurn.Title, Is.EqualTo(new TextSpans([new TextSpan("Player1", TextStyle.None)])));
        Assert.That(firstTurn.RaceTitle, Is.EqualTo("Lord of the Empire"));
        Assert.That(firstTurn.PortraitKey, Is.EqualTo(new AssetSpriteKey.LordFace(WorldRace.Human, 0, IsLarge: true) { ModId = null }));

        gameViewModel.EscapeCommand.Execute(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        await gameModel.World.DispatchCommandAsync(new WorldEndTurnCommand());
        CloseTurnIncome(gameViewModel);

        HotseatTurnScreenViewModel secondTurn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(secondTurn.Title, Is.EqualTo(new TextSpans([new TextSpan("Player2", TextStyle.None)])));
        Assert.That(secondTurn.RaceTitle, Is.EqualTo("Lord of the Undead Hordes"));
        Assert.That(secondTurn.PortraitKey, Is.EqualTo(new AssetSpriteKey.LordFace(WorldRace.Undead, 0, IsLarge: true) { ModId = null }));

        gameViewModel.EscapeCommand.Execute(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task HotseatTurnSoundTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldCapital capital1 = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital1"),
            player1.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldCapital capital2 = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital2"),
            player2.Id,
            new WorldPosition(9, 9),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithCapital(capital1)
            .WithCapital(capital2)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        TestAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        audioPlayer.Actions.Clear();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<HotseatTurnScreenViewModel>());
        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:interface-open"]));
    }

    [Test]
    public async Task StackNavigationResponseSoundTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack first = TestHelpers.SimpleStack(
            new WorldStackId("First"),
            player.Id,
            new WorldPosition(1, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("first"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);
        WorldStack second = TestHelpers.SimpleStack(
            new WorldStackId("Second"),
            player.Id,
            new WorldPosition(3, 3),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("second"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(first)
            .WithStack(second)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        TestAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        audioPlayer.Actions.Clear();

        world.SelectNextStackCommand.Execute(null);
        world.SelectNextStackCommand.Execute(null);
        world.SelectPreviousStackCommand.Execute(null);

        Assert.That(audioPlayer.Actions, Is.Empty);

        world.SelectStackItemCommand.Execute(second.Id);
        await world.HandleMapClickAsync(new WorldPosition(1, 1), null, 1);

        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:stack-unit-response/leader/2", "Sound:stack-unit-response/leader/2"]));
    }

    [Test]
    public async Task DoubleClickInspectTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 2);

        Assert.That(gameViewModel.TopScreen, Is.InstanceOf<ManagementScreenViewModel>());
    }

    [Test]
    public async Task DoubleClickInspectInCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .WithCapital(capital)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 2);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        Assert.IsOfType<CityTabViewModel>(screen.Tab);
    }

    [Test]
    public async Task ScenarioGiveItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 5);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);
        ItemDefinition potion = new(
            new ItemDefinitionId("Potion"),
            new GlobalTextId("Healing potion"),
            new GlobalTextId("Heals 50 hit points"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects: [new ScenarioEventGiveItemEffect(potion.Id, ScenarioEventGiveItemTarget.TriggererCapital)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(potion)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithCapital(capital)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        LootScreenViewModel loot = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(loot.Title, Is.EqualTo(new TextSpans([new TextSpan("Treasure", TextStyle.None)])));
        Assert.That(loot.Text, Is.EqualTo("You received an item."));
        Assert.That(loot.Resources, Is.Null);
        Assert.That(
            loot.Items,
            Is.EqualTo(new LootItem[]
            {
                new("Healing potion", "Heals 50 hit points", new IconViewModel.Item(new AssetSpriteKey.ItemIcon(new AssetSpriteKey.ItemIconSource.Item(potion.Id)) { ModId = null }))
            }));

        loot.Close();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);
    }

    [Test]
    public async Task ScenarioGiveSpellTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldSpellDefinition spell = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("Spell"), new WorldRestoreMovementSpellEffect(50)) with
        {
            NameTextId = new GlobalTextId("Haste"),
            DescriptionTextId = new GlobalTextId("Restores movement")
        };

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects: [new ScenarioEventGiveSpellEffect(spell.Id)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(spell)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        LootScreenViewModel loot = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(loot.Title, Is.EqualTo(new TextSpans([new TextSpan("New spells", TextStyle.None)])));
        Assert.That(loot.Text, Is.EqualTo("You received a spell."));
        Assert.That(loot.Resources, Is.Null);
        Assert.That(
            loot.Items,
            Is.EqualTo(new LootItem[]
            {
                new("Haste", "Restores movement", new IconViewModel.Spell(new AssetSpriteKey.SpellIcon(spell.Id) { ModId = null }, IconViewModel.Spell.BackgroundType.Light))
            }));

        loot.Close();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);
    }

    [Test]
    public async Task InspectStackInCapturedCapitalTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer enemy = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
                new WorldFortificationId("EnemyCapital"),
                enemy.Id,
                new WorldPosition(4, 4),
                UnitGrid<WorldUnit>.Empty) with
            {
                CapturedById = player.Id
            };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(enemy.LordId, enemy.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithPlayer(enemy)
            .WithCapital(capital)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        world.InspectStackCommand.Execute(null);

        ManagementScreenViewModel screen = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        Assert.IsOfType<StackTabViewModel>(screen.Tab);
    }

    [Test]
    public async Task MoveAnimationExtendTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.StackMove(
            stack.Id,
            [
                new WorldAnimationState.StackMoveStep(new WorldPosition(0, 0), WorldStackDirection.SouthEast, TimeSpan.Zero),
                new WorldAnimationState.StackMoveStep(new WorldPosition(1, 0), WorldStackDirection.SouthEast, TimeSpan.FromMilliseconds(200))
            ])));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Position = new WorldPosition(1, 0),
            Direction = WorldStackDirection.SouthEast,
            MovementPoints = 4
        }));

        world.Update(TimeSpan.Zero, TimeSpan.FromMilliseconds(99));

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(1, 0)));

        world.Update(TimeSpan.Zero, TimeSpan.FromMilliseconds(100));

        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.StackMove(
            stack.Id,
            [
                new WorldAnimationState.StackMoveStep(new WorldPosition(0, 0), WorldStackDirection.SouthEast, TimeSpan.Zero),
                new WorldAnimationState.StackMoveStep(new WorldPosition(1, 0), WorldStackDirection.SouthEast, TimeSpan.FromMilliseconds(200)),
                new WorldAnimationState.StackMoveStep(new WorldPosition(2, 0), WorldStackDirection.SouthEast, TimeSpan.FromMilliseconds(400))
            ])));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Position = new WorldPosition(2, 0),
            Direction = WorldStackDirection.SouthEast,
            MovementPoints = 2
        }));

        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        world.Update(TimeSpan.Zero, TimeSpan.FromMilliseconds(400));
        world.CompleteAnimation();

        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Position = new WorldPosition(2, 0),
            Direction = WorldStackDirection.SouthEast,
            MovementPoints = 2
        }));
    }

    [Test]
    public async Task MoveScenarioEventTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);
        ScenarioLocationDefinition zone = new(
            new ScenarioLocationId("Zone1"),
            new ScenarioTextId("Greeting"),
            new WorldPosition(1, 0),
            0);
        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventEnteringZoneCondition(zone.Id)],
            Effects: [new ScenarioEventPopupEffect(new ScenarioTextId("Welcome."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: false, IsPortraitTriggerer: true)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithScenarioLocation(zone)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);
        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);
        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);

        popup.CloseCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id], Is.EqualTo(stack with
        {
            Position = new WorldPosition(1, 0),
            Direction = WorldStackDirection.SouthEast,
            MovementPoints = 4
        }));
    }

    [Test]
    public async Task CaptureCapitalResourcesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 5);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer defender = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(300, 0, 0, 0, 50, 0)
        };
        WorldPlayer otherPlayer = TestHelpers.SimplePlayer(new WorldPlayerId(3), WorldRace.Human, map) with { IsAi = true };
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 2, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 2);
        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("capital"),
            defender.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(defender.LordId, defender.Race, LordCategory.Warrior))
            .WithPlayer(defender)
            .WithDefinition(TestHelpers.SimpleLord(otherPlayer.LordId, otherPlayer.Race, LordCategory.Warrior))
            .WithPlayer(otherPlayer)
            .WithStack(stack)
            .WithCapital(capital)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);
        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(stack.Id, capital.Entrance, AvoidBattles: false));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        LootScreenViewModel loot = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(loot.Title, Is.EqualTo(new TextSpans([new TextSpan("Treasure", TextStyle.None)])));
        Assert.That(loot.Text, Is.EqualTo("You have captured resources."));
        Assert.That(loot.Resources, Is.EqualTo(new ResourceSetViewModel(new WorldResourceSet(300, 0, 0, 0, 50, 0), ResourceSetProjection.All)));
        Assert.That(loot.Items, Is.Empty);

        loot.Close();
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);
    }

    [Test]
    public async Task MissingRodStackTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 6);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.CreateRod(new WorldStackId("missing")));

        Assert.That(gameViewModel.Alert.Current, Is.EqualTo(new Alert(
            AlertType.Error,
            IconMoniker.Warning,
            "This party is no longer available",
            Details: null)));
        Assert.That(world.ActionPromptText, Is.Null);
    }

    [Test]
    public async Task CurrentPlayerPortraitTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with
        {
            IsAi = true,
            FaceVariant = new WorldObjectVariant(2)
        };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack mover = TestHelpers.SimpleStack(
                new WorldStackId("Mover"),
                ai.Id,
                new WorldPosition(0, 0),
                TestHelpers.StackUnitGrid(
                    stackDefinitions,
                    [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
                movementPoints: 6) with
            {
                Order = new WorldStackOrder.MoveToLocation(new ScenarioLocationId("Target"), new WorldPosition(2, 0), Radius: 0)
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(mover)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        Assert.That(world.IsViewPlayerTurn, Is.True);
        Assert.That(world.CurrentPlayerPortraitKey, Is.EqualTo(new AssetSpriteKey.LordFace(WorldRace.Undead, 0, IsLarge: true) { ModId = null }));

        await world.EndTurnCommand.ExecuteAsync(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(gameModel.Snapshot.WorldState.TurnInfo.CurrentPlayerId, Is.EqualTo(human.Id));
        Assert.That(world.RenderRequest.Animation, Is.EqualTo(new WorldAnimationState.StackMove(
            mover.Id,
            [
                new WorldAnimationState.StackMoveStep(new WorldPosition(0, 0), WorldStackDirection.SouthEast, TimeSpan.Zero),
                new WorldAnimationState.StackMoveStep(new WorldPosition(1, 0), WorldStackDirection.SouthEast, TimeSpan.FromMilliseconds(200)),
                new WorldAnimationState.StackMoveStep(new WorldPosition(2, 0), WorldStackDirection.SouthEast, TimeSpan.FromMilliseconds(400))
            ])));
        Assert.That(world.IsViewPlayerTurn, Is.False);
        Assert.That(world.CurrentPlayerPortraitKey, Is.EqualTo(new AssetSpriteKey.LordFace(WorldRace.Heretic, 2, IsLarge: true) { ModId = null }));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.IsViewPlayerTurn, Is.True);
        Assert.That(world.CurrentPlayerPortraitKey, Is.EqualTo(new AssetSpriteKey.LordFace(WorldRace.Undead, 0, IsLarge: true) { ModId = null }));
    }

    [Test]
    public async Task CaptureTerrainExpansionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Heretic, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map) with { IsAi = true };
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(
            new WorldCityDefinitionId(WorldRace.Undead, 1),
            WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City"),
            cityDefinition,
            ai.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            human.Id,
            new WorldPosition(1, 5),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithCity(city)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldMoveStackCommand(stack.Id, city.Entrance, AvoidBattles: false));

        world.CompleteAnimation();

        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
        Assert.That(TestHelpers.SerializeMap(world.RenderRequest.State.Map), Is.EqualTo([
            "...R......",
            ".RRRR.....",
            ".RRRRR....",
            "RRRRRRR...",
            ".RRRRR....",
            ".RRRRR....",
            "..RRR.....",
            "...R......",
            "..........",
            ".........."
        ]));
    }

    [Test]
    public async Task MultiTurnPathTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 4);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.UnreachedInnerColor, Theme.World.Path.UnreachedOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.UnreachedInnerColor, Theme.World.Path.UnreachedOuterColor, "6")
            ])
        }));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 0)));

        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.UnreachedInnerColor, Theme.World.Path.UnreachedOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(2, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.UnreachedInnerColor, Theme.World.Path.UnreachedOuterColor, "2")
            ]),
            Animation = null
        }));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));
    }

    [Test]
    public async Task RememberStackPathTest()
    {
        WorldMap map = TestHelpers.SimpleMap(6, 2);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 24, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        WorldStack other = TestHelpers.SimpleStack(
            new WorldStackId("Other"),
            player.Id,
            new WorldPosition(5, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("other"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 24);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithStack(other)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(5, 1), null, 1);

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [],
            SelectedPath = null
        }));

        await world.HandleMapClickAsync(new WorldPosition(2, 1), null, 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(2, 1), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(5, 1),
            [
                new WorldRenderState.PathStep(new WorldPosition(4, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(3, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(2, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(0, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(1, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(2, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));

        await world.HandleMapClickAsync(new WorldPosition(5, 1), null, 1);

        renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(2, 1), 1856, Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(5, 1),
            [
                new WorldRenderState.PathStep(new WorldPosition(4, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "2"),
                new WorldRenderState.PathStep(new WorldPosition(3, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "4"),
                new WorldRenderState.PathStep(new WorldPosition(2, 1), Theme.World.Path.ValidInnerColor, Theme.World.Path.ValidOuterColor, "6")
            ])
        }));
    }

    [Test]
    public async Task ContinuePathTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 4, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 4);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(world.ContinuePathCommand.CanExecute(null), Is.False);

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);

        Assert.That(world.ContinuePathCommand.CanExecute(null), Is.False);

        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        Assert.That(world.ContinuePathCommand.CanExecute(null), Is.True);

        world.ContinuePathCommand.Execute(null);
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();

        WorldRenderState renderState = BuildWorldState(world);

        Assert.That(renderState, Is.EqualTo(renderState with
        {
            Cursors = [new WorldRenderState.Cursor(new WorldPosition(3, 0), 1856, Theme.World.Path.UnreachedInnerColor, Theme.World.Path.UnreachedOuterColor, 1.0)],
            SelectedPath = new WorldRenderState.PathOverlay(new WorldPosition(2, 0),
            [
                new WorldRenderState.PathStep(new WorldPosition(3, 0), Theme.World.Path.UnreachedInnerColor, Theme.World.Path.UnreachedOuterColor, "2")
            ]),
            Animation = null
        }));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));
        Assert.That(world.ContinuePathCommand.CanExecute(null), Is.False);
    }

    [Test]
    public async Task InspectStackChangeOwnerLeaveCityTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 5);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer newOwner = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map) with { IsAi = true };
        WorldSubrace newSubrace = new(
            new WorldSubraceId("undead"),
            newOwner.Id,
            WorldSubraceType.Undead,
            new WorldObjectVariant(5));
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Human, 1), WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("city"),
            cityDefinition,
            player.Id,
            new WorldPosition(3, 3),
            UnitGrid<WorldUnit>.Empty);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            city.Entrance,
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);
        ScenarioEventDefinition scenarioEvent = new(
            new ScenarioEventId("Event1"),
            [WorldRace.Human],
            [WorldRace.Human],
            [new ScenarioEventFrequencyCondition(1)],
            [new ScenarioEventChangeOwnerEffect(new ScenarioStackReference.Stack(stack.Id), new ScenarioEventStackOwner.Subrace(newSubrace.Id), FirstOnly: true, PlayAnimation: true)],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(newOwner.LordId, newOwner.Race, LordCategory.Warrior))
            .WithPlayer(newOwner)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithSubrace(newSubrace)
            .WithCity(city)
            .WithStack(stack)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);
        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id], Is.EqualTo(stack with
        {
            OwnerId = newOwner.Id,
            SubraceId = newSubrace.Id,
            Position = new WorldPosition(4, 4),
            Direction = WorldStackDirection.South
        }));
        Assert.That(world.InspectStackCommand.CanExecute(null), Is.False);

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 2);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task CityExitSoundFogTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 5);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(
            [
                "????????",
                "????????",
                "????????",
                "????????",
                "????????"
            ])
        };
        WorldPlayer other = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Undead, map) with { IsAi = true };
        WorldPlayer newOwner = TestHelpers.SimplePlayer(new WorldPlayerId(3), WorldRace.Heretic, map) with { IsAi = true };
        WorldSubrace newSubrace = new(
            new WorldSubraceId("heretic"),
            newOwner.Id,
            WorldSubraceType.Heretic,
            new WorldObjectVariant(5));
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                VisionRadius = 1
            };
        WorldCityDefinition cityDefinition = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Undead, 1), WorldResourceSet.Empty);
        WorldCity city = TestHelpers.SimpleCity(
            new WorldFortificationId("City1"),
            cityDefinition,
            other.Id,
            new WorldPosition(3, 3),
            UnitGrid<WorldUnit>.Empty);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(7, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 6);
        WorldStack otherStack = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            other.Id,
            city.Entrance,
            TestHelpers.SingleUnitGrid(new WorldUnitId("other-leader"), leader),
            movementPoints: 6);
        ScenarioLocationDefinition gate = new(
            new ScenarioLocationId("Gate"),
            new ScenarioTextId("Gate"),
            city.Entrance,
            0);
        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects:
            [
                new ScenarioEventChangeOwnerEffect(new ScenarioStackReference.Stack(otherStack.Id), new ScenarioEventStackOwner.Subrace(newSubrace.Id), FirstOnly: true, PlayAnimation: false),
                new ScenarioEventUnfogEffect(gate.Id, Reveal: true, Radius: null, [player.Id])
            ],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(cityDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(other.LordId, other.Race, LordCategory.Warrior))
            .WithPlayer(other)
            .WithDefinition(TestHelpers.SimpleLord(newOwner.LordId, newOwner.Race, LordCategory.Warrior))
            .WithPlayer(newOwner)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithSubrace(newSubrace)
            .WithCity(city)
            .WithStack(stack)
            .WithStack(otherStack)
            .WithScenarioLocation(gate)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        TestAudioPlayer audioPlayer = new();
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        audioPlayer.Actions.Clear();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
        Assert.That(gameModel.Snapshot.WorldState.Stacks[otherStack.Id], Is.EqualTo(otherStack with
        {
            OwnerId = newOwner.Id,
            SubraceId = newSubrace.Id,
            Position = new WorldPosition(4, 4),
            Direction = WorldStackDirection.South
        }));
        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:turn-start"]));
    }

    [Test]
    public async Task SpellInvalidTargetTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectAction(new WorldCursorAction.CastSpell(new WorldSpellDefinitionId("restore")));

        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(world.ActionPromptText, Is.EqualTo("Select a target for the spell on the map."));
            Assert.That(gameViewModel.Alert.Current, Is.EqualTo(new Alert(AlertType.Error, IconMoniker.Warning, "You do not know this spell", Details: null)));
        }
    }

    [Test]
    public void StackItemInFortificationTest()
    {
        WorldMap map = TestHelpers.SimpleMap(10, 10);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldStack resting = TestHelpers.SimpleStack(
            new WorldStackId("Resting"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 2, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldStack roaming = TestHelpers.SimpleStack(
            new WorldStackId("Roaming"),
            player.Id,
            new WorldPosition(7, 7),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader2"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithUnitDynamicUpgrade(new UnitDynamicUpgradeDefinition(
                leader.Id,
                UpgradeChangeLevel: 10,
                UnitDynamicUpgrade.Empty,
                UnitDynamicUpgrade.Empty))
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(resting)
            .WithStack(roaming)
            .WithCapital(capital)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Resting | unit-event-portrait/leader | name | level 2 | 6 / 6 | - | - | fortification",
            "Roaming | unit-event-portrait/leader | name | level 1 | 6 / 6 | - | - | -"
        ]));
    }

    [Test]
    public async Task SelectStackDuringSpellCastTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldSpellDefinitionId restoreId = new("restore");

        WorldSpellDefinition restore = new(
            restoreId,
            new GlobalTextId("Restoration"),
            new GlobalTextId("description"),
            new GlobalTextId("effect"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [restoreId])
        };

        WorldStack alpha = TestHelpers.SimpleStack(
            new WorldStackId("Alpha"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leaderDefinition),
            movementPoints: 2);
        WorldStack bravo = TestHelpers.SimpleStack(
            new WorldStackId("Bravo"),
            player.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leaderDefinition),
            movementPoints: 10);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(restore)
            .WithStack(alpha)
            .WithStack(bravo)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectAction(new WorldCursorAction.CastSpell(restoreId));
        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);

        Assert.That(world.SelectStackItemCommand.CanExecute(bravo.Id), Is.True);
        Assert.That(world.SelectPreviousStackCommand.CanExecute(null), Is.True);
        Assert.That(world.SelectNextStackCommand.CanExecute(null), Is.True);
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.False);

        world.SelectStackItemCommand.Execute(bravo.Id);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 10 / 10 | - | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 10 / 10 | selected | - | -"
        ]));

        world.SelectPreviousStackCommand.Execute(null);

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 10 / 10 | selected | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 10 / 10 | - | - | -"
        ]));

        world.CompleteAnimation();

        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 10 / 10 | selected | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 10 / 10 | - | - | -"
        ]));
    }

    [Test]
    public void CastSpellOnStackItemTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldSpellDefinitionId restoreId = new("restore");

        WorldSpellDefinition restore = new(
            restoreId,
            new GlobalTextId("Restoration"),
            new GlobalTextId("description"),
            new GlobalTextId("effect"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [restoreId])
        };

        WorldStack alpha = TestHelpers.SimpleStack(
            new WorldStackId("Alpha"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leaderDefinition),
            movementPoints: 2);
        WorldStack bravo = TestHelpers.SimpleStack(
            new WorldStackId("Bravo"),
            player.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leaderDefinition),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(restore)
            .WithStack(alpha)
            .WithStack(bravo)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectAction(new WorldCursorAction.CastSpell(restoreId));
        world.SelectStackItemCommand.Execute(bravo.Id);

        Assert.That(world.CameraFocus, Is.EqualTo(new WorldPosition(2, 0)));
        Assert.That(world.HasSelectedAction, Is.False);
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 2 / 10 | - | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 3 / 10 | - | - | -"
        ]));
    }

    [Test]
    public void ReachHighlightSettingTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectStackItemCommand.Execute(stack.Id);

        WorldRenderState highlighted = BuildWorldState(world);

        Assert.That(highlighted.Reach, Is.EqualTo(new WorldRenderState.ReachOverlay([new WorldPosition(0, 0), new WorldPosition(1, 0), new WorldPosition(2, 0)])));
        Assert.That(FormatHighlights(highlighted.Highlights), Is.EqualTo(["Stack 0,0 | #ff74b0ff"]));

        gameViewModel.UpdateSettings(GameSettings.Create(70, 70, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, false, true, false, true));

        Assert.That(BuildWorldState(world), Is.EqualTo(highlighted with { Reach = null }));

        gameViewModel.UpdateSettings(GameSettings.Create(70, 70, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true));

        Assert.That(BuildWorldState(world), Is.EqualTo(highlighted));
    }

    [Test]
    public async Task MoveAvoidBattlesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 20, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 20);
        WorldStack enemy = TestHelpers.SimpleStack(
            new WorldStackId("Enemy"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithStack(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(4, 0), null, 1);
        world.UpdateAlternatePathing(true);
        await world.HandleMapClickAsync(new WorldPosition(4, 0), null, 1);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 0)));

        world.UpdateAlternatePathing(false);
        await world.HandleMapClickAsync(new WorldPosition(4, 0), null, 1);
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(4, 0)));
        Assert.That(gameModel.ActiveBattle, Is.Null);
    }

    [Test]
    public async Task AllowPathBattlesSettingTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 4);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 20, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 20);
        WorldStack enemy = TestHelpers.SimpleStack(
            new WorldStackId("Enemy"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithStack(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        gameViewModel.UpdateSettings(GameSettings.Create(70, 70, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, false, false, true));

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(4, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(4, 0), null, 1);
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();
        world.CompleteAnimation();

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(4, 0)));
        Assert.That(gameModel.ActiveBattle, Is.Null);
    }

    [Test]
    public void ReachAvoidBattlesTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 2);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 20, leadership: 6);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 20);
        WorldStack enemy = TestHelpers.SimpleStack(
            new WorldStackId("Enemy"),
            player2.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leader),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithStack(enemy)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectStackItemCommand.Execute(stack.Id);

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo(["*****", "*****"]));

        world.UpdateAlternatePathing(true);

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo(["***..", "**..."]));

        world.UpdateAlternatePathing(false);

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo(["*****", "*****"]));

        gameViewModel.UpdateSettings(GameSettings.Create(70, 70, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, false, false, true));

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo(["***..", "**..."]));

        world.UpdateAlternatePathing(true);

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo(["*****", "*****"]));
    }

    [Test]
    public void SpellAreaTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 3);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldSpellDefinition fog = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("fog"), new WorldFogSpellEffect()) with
        {
            AreaRadius = 1
        };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(fog)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.UpdateHover(new WorldPosition(2, 1), null);

        Assert.That(BuildWorldState(world).Reach, Is.Null);

        world.SelectAction(new WorldCursorAction.CastSpell(fog.Id));

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo([
            ".***.",
            ".***.",
            ".***."
        ]));

        world.UpdateHover(new WorldPosition(0, 0), null);

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo([
            "**...",
            "**...",
            "....."
        ]));

        world.ClearHover();

        Assert.That(BuildWorldState(world).Reach, Is.Null);

        world.UpdateHover(new WorldPosition(4, 2), null);

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo([
            ".....",
            "...**",
            "...**"
        ]));

        world.CancelSelectedActionCommand.Execute(null);

        Assert.That(BuildWorldState(world).Reach, Is.Null);
    }

    [Test]
    public void SpellItemAreaTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 3);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        WorldSpellDefinition fog = TestHelpers.SimpleSpellDefinition(new WorldSpellDefinitionId("fog"), new WorldFogSpellEffect()) with
        {
            AreaRadius = 1
        };
        ItemDefinition scroll = TestHelpers.SimpleItemDefinition(new ItemDefinitionId("scroll"), ItemCategory.Scroll) with
        {
            Effect = new SpellItemEffect(fog.Id, WorldResourceSet.Empty)
        };
        WorldItem scrollItem = new(new WorldItemId("Scroll"), scroll.Id, Charges: null);

        WorldStack stack = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player.Id,
                new WorldPosition(0, 0),
                TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
                movementPoints: 6) with
            {
                Inventory = new WorldInventory([scrollItem])
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(fog)
            .WithDefinition(scroll)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectAction(new WorldCursorAction.UseItem(stack.Id, scrollItem.Id));
        world.UpdateHover(new WorldPosition(3, 1), null);

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo([
            "..***",
            "..***",
            "..***"
        ]));
    }

    [Test]
    public async Task PickUpEmptyBagTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leader)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("leader"), leader.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 6);

        WorldBag bag = new(
            new WorldBagId("Bag1"),
            new WorldPosition(1, 0),
            new WorldObjectVariant(0),
            WorldInventory.Empty,
            AiPriority: 3);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithBag(bag)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(1, 0), null, 1);

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Inventory, Is.EqualTo(WorldInventory.Empty));
        Assert.That(gameModel.Snapshot.WorldState.Bags, Is.Empty);

        LootScreenViewModel loot = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(loot.Title, Is.EqualTo(new TextSpans([new TextSpan("Treasure", TextStyle.None)])));
        Assert.That(loot.Text, Is.EqualTo("You found nothing."));
        Assert.That(loot.Items, Is.Empty);
    }

    [Test]
    public async Task HotseatAiBattleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 50) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 60, damage: 5) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6
        };
        GlobalVariables globals = new() { BattleInitiativeVariance = 0, BattleDamageVariance = 0 };

        WorldPlayer first = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer second = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(3), WorldRace.Undead, map) with { IsAi = true };

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("AiStack"),
            ai.Id,
            new WorldPosition(1, 0),
            new UnitGrid<WorldUnit>.Builder().Place(TestHelpers.SimpleUnit(new WorldUnitId("attacker"), attackerDefinition), GridPosition.FrontBottom, false).Build(),
            movementPoints: 6);

        WorldStack firstStack = TestHelpers.SimpleStack(
            new WorldStackId("FirstStack"),
            first.Id,
            new WorldPosition(2, 0),
            new UnitGrid<WorldUnit>.Builder().Place(TestHelpers.SimpleUnit(new WorldUnitId("defender"), defenderDefinition), GridPosition.FrontBottom, false).Build(),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(globals)
            .WithTurnInfo(new WorldTurnInfo(1, second.Id))
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(first.LordId, first.Race, LordCategory.Warrior))
            .WithPlayer(first)
            .WithDefinition(TestHelpers.SimpleLord(second.LordId, second.Race, LordCategory.Warrior))
            .WithPlayer(second)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(aiStack)
            .WithStack(firstStack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite sprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [sprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => sprite, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(second.Id));

        Task endTurn = world.EndTurnCommand.ExecuteAsync(null);

        HotseatTurnScreenViewModel defenderTurn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(defenderTurn.Title, Is.EqualTo(new TextSpans([new TextSpan("Player1", TextStyle.None)])));
        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(second.Id));

        defenderTurn.Close();

        BattleScreenViewModel battleScreen = Assert.IsOfType<BattleScreenViewModel>(gameViewModel.TopScreen);

        battleScreen.StartTransition();

        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(first.Id));

        await battleScreen.CompleteTransitionAsync();
        battleScreen.AutoResolveCommand.Execute(null);

        ConfirmPromptViewModel autoResolvePrompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await autoResolvePrompt.ConfirmCommand.ExecuteAsync(null);

        battleScreen.ExitBattleCommand.Execute(null);
        await battleScreen.CompleteTransitionAsync();
        world.CompleteAnimation();
        world.CompleteAnimation();

        HotseatTurnScreenViewModel turn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(turn.Title, Is.EqualTo(new TextSpans([new TextSpan("Player1", TextStyle.None)])));
        Assert.That(endTurn.IsCompleted, Is.True);
        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(first.Id));
    }

    [Test]
    public async Task HotseatAiBattleSeatedTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 50) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 60, damage: 5) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 6,
            MovementPoints = 6
        };
        GlobalVariables globals = new() { BattleInitiativeVariance = 0, BattleDamageVariance = 0 };

        WorldPlayer first = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        WorldPlayer second = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(3), WorldRace.Undead, map) with { IsAi = true };

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("AiStack"),
            ai.Id,
            new WorldPosition(1, 0),
            new UnitGrid<WorldUnit>.Builder().Place(TestHelpers.SimpleUnit(new WorldUnitId("attacker"), attackerDefinition), GridPosition.FrontBottom, false).Build(),
            movementPoints: 6);

        WorldStack secondStack = TestHelpers.SimpleStack(
            new WorldStackId("SecondStack"),
            second.Id,
            new WorldPosition(2, 0),
            new UnitGrid<WorldUnit>.Builder().Place(TestHelpers.SimpleUnit(new WorldUnitId("defender"), defenderDefinition), GridPosition.FrontBottom, false).Build(),
            movementPoints: 6);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(globals)
            .WithTurnInfo(new WorldTurnInfo(1, second.Id))
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(first.LordId, first.Race, LordCategory.Warrior))
            .WithPlayer(first)
            .WithDefinition(TestHelpers.SimpleLord(second.LordId, second.Race, LordCategory.Warrior))
            .WithPlayer(second)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(aiStack)
            .WithStack(secondStack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);

        TestAssetProviderBuilder assetBuilder = new();
        Sprite sprite = assetBuilder.CreateSprite(SKColors.Transparent, 80, 120);
        Animation animation = assetBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 80, Height: 120, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [sprite]);
        using TestAssetProvider assets = assetBuilder
            .ResolveSprite(_ => sprite, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .Build();

        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAssets(assets).Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(second.Id));

        Task endTurn = world.EndTurnCommand.ExecuteAsync(null);

        BattleScreenViewModel battleScreen = Assert.IsOfType<BattleScreenViewModel>(gameViewModel.TopScreen);

        battleScreen.StartTransition();

        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(second.Id));

        await battleScreen.CompleteTransitionAsync();
        battleScreen.AutoResolveCommand.Execute(null);

        ConfirmPromptViewModel autoResolvePrompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);
        await autoResolvePrompt.ConfirmCommand.ExecuteAsync(null);

        battleScreen.ExitBattleCommand.Execute(null);
        await battleScreen.CompleteTransitionAsync();
        world.CompleteAnimation();
        world.CompleteAnimation();

        HotseatTurnScreenViewModel turn = Assert.IsOfType<HotseatTurnScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(turn.Title, Is.EqualTo(new TextSpans([new TextSpan("Player1", TextStyle.None)])));
        Assert.That(endTurn.IsCompleted, Is.True);
        Assert.That(gameModel.Snapshot.ViewPlayerId, Is.EqualTo(first.Id));
    }

    [Test]
    public async Task CapturedCapitalCursorTypeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(16, 10);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);
        WorldPlayer player3 = TestHelpers.SimplePlayer(new WorldPlayerId(3), WorldRace.Human, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20,
            leadership: 3);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(8, 8),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 20);

        WorldCapital capturedCapital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Captured"),
            player2.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty) with { CapturedById = player1.Id };

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("Capital"),
            player3.Id,
            new WorldPosition(12, 4),
            UnitGrid<WorldUnit>.Empty);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithDefinition(TestHelpers.SimpleLord(player3.LordId, player3.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithPlayer(player2)
            .WithPlayer(player3)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithCapital(capturedCapital)
            .WithCapital(capital)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(stack.Position, null, 1);
        world.UpdateHover(new WorldPosition(4, 4), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));

        world.UpdateHover(new WorldPosition(12, 4), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.CastSpell));
    }

    [Test]
    public async Task DestroyRodPromptTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
                movementPoints: 10, leadership: 6) with
            {
                LeaderAbilities = LeaderAbility.Rod
            };
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);
        WorldRod rod = new(new WorldRodId("Rod"), player2.Id, new WorldPosition(3, 0));

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack)
            .WithRod(rod)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);
        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        ConfirmPromptViewModel prompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        Assert.That(prompt.Message.Text, Is.EqualTo("Do you want to destroy this rod?"));

        prompt.CloseCommand.Execute(null);

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 0)));

        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        ConfirmPromptViewModel reopenedPrompt = Assert.IsOfType<ConfirmPromptViewModel>(gameViewModel.TopScreen);

        await reopenedPrompt.ConfirmCommand.ExecuteAsync(null);
        world.CompleteAnimation();
        world.CompleteAnimation();

        Assert.That(gameViewModel.Screens, Is.EqualTo([world]));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));
        Assert.That(gameModel.Snapshot.WorldState.Rods, Is.Empty);
    }

    [Test]
    public async Task CreateRodDistantTileTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
                movementPoints: 10, leadership: 6) with
            {
                LeaderAbilities = LeaderAbility.Rod
            };
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.CreateRod(stack.Id));

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo([".****"]));

        world.UpdateHover(new WorldPosition(3, 0), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.CreateRod));

        await world.HandleMapClickAsync(new WorldPosition(3, 0), null, 1);

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(1, 0)));
        Assert.That(gameModel.Snapshot.WorldState.Rods, Is.Empty);

        world.CompleteAnimation();

        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(2, 0)));
        Assert.That(gameModel.Snapshot.WorldState.Rods.Values, Is.EqualTo([new WorldRod(new WorldRodId("Rod0001"), player.Id, new WorldPosition(3, 0))]));
    }

    [Test]
    public async Task CreateRodInvalidTileTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = new WorldResourceSet(150, 0, 0, 0, 0, 0)
        };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
                movementPoints: 10, leadership: 6) with
            {
                LeaderAbilities = LeaderAbility.Rod
            };
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);
        WorldRod rod = new(new WorldRodId("Rod"), player.Id, new WorldPosition(6, 0));

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithRod(rod)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        await world.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.CreateRod(stack.Id));

        Assert.That(FormatReach(map, Assert.NotNull(BuildWorldState(world).Reach)), Is.EqualTo([".***..."]));

        world.UpdateHover(new WorldPosition(5, 0), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.CreateRodInvalid));

        await world.HandleMapClickAsync(new WorldPosition(5, 0), null, 1);

        Assert.That(gameViewModel.Alert.Current, Is.EqualTo(new Alert(
            AlertType.Error,
            IconMoniker.Warning,
            "A rod cannot be planted there",
            Details: null)));
        Assert.That(gameModel.Snapshot.WorldState.Stacks[stack.Id].Position, Is.EqualTo(new WorldPosition(0, 0)));
        Assert.That(gameModel.Snapshot.WorldState.Rods.Values, Is.EqualTo([rod]));
    }

    [Test]
    public async Task RodCursorTypeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 3);
        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition rodLeader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("RodLeader", maxHitpoints: 10, initiative: 50, damage: 5),
                movementPoints: 10, leadership: 6) with
            {
                LeaderAbilities = LeaderAbility.Rod
            };
        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 10, leadership: 6);
        WorldStack rodStack = TestHelpers.SimpleStack(
            new WorldStackId("RodStack"),
            player1.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("rodLeader"), rodLeader),
            movementPoints: 10);
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player1.Id,
            new WorldPosition(0, 2),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);
        WorldRod rod = new(new WorldRodId("Rod"), player2.Id, new WorldPosition(3, 1));

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(rodLeader)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(rodStack)
            .WithStack(stack)
            .WithRod(rod)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);
        world.UpdateHover(new WorldPosition(3, 1), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.DestroyRod));

        await world.HandleMapClickAsync(new WorldPosition(0, 2), null, 1);
        world.UpdateHover(new WorldPosition(3, 1), null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));
    }

    [Test]
    public async Task StackIdleResetTest()
    {
        WorldMap map = TestHelpers.SimpleMap(4, 4);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(1, 1),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(stack)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        TestAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder().WithAudioPlayer(audioPlayer).Build();

        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();
        await world.HandleMapClickAsync(new WorldPosition(1, 1), null, 1);
        world.SelectStackItemCommand.Execute(stack.Id);
        audioPlayer.Actions.Clear();
        world.Update(TimeSpan.FromSeconds(19.0), TimeSpan.Zero);
        world.UpdateHover(new WorldPosition(2, 0), null);
        world.Update(TimeSpan.FromSeconds(19.0), TimeSpan.Zero);
        world.UpdateHover(new WorldPosition(0, 2), null);
        world.Update(TimeSpan.FromSeconds(19.0), TimeSpan.Zero);
        world.UpdateHover(new WorldPosition(2, 2), null);
        world.Update(TimeSpan.FromSeconds(19.0), TimeSpan.Zero);

        Assert.That(audioPlayer.Actions, Is.Empty);

        world.Update(TimeSpan.FromSeconds(60.0), TimeSpan.Zero);

        Assert.That(audioPlayer.Actions, Is.EqualTo(["Sound:stack-unit-idle/leader/1"]));
    }

    [Test]
    public async Task ThiefActionMarketTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player1.Id,
            new WorldPosition(5, 4),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        WorldMarketSite site = new(
            new WorldSiteId("site"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            Resources: new WorldResourceSet(500, 0, 0, 100, 0, 0),
            InfiniteResources: [],
            VisitorIds: [],
            AiPriority: 3);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithRandom(new TestSequenceRandomProvider(1, 41, 0, 0))
            .WithGlobals(new GlobalVariables { StealMarketResourceLimit = 700 })
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleThiefActionDefinition(WorldThiefActionType.StealMarket, 70))
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithStack(thiefStack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(thiefStack.Position, null, 1);
        world.UpdateHover(site.Entrance, null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Negotiate));

        await world.HandleMapClickAsync(site.Entrance, null, 1);
        await world.HandleMapClickAsync(site.Entrance, null, 1);

        ThiefActionScreenViewModel thiefScreen = Assert.IsOfType<ThiefActionScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(FormatThiefActions(thiefScreen), Is.EqualTo([WorldThiefActionType.StealMarket]));

        await thiefScreen.Actions[0].SelectCommand.ExecuteAsync(null);

        ThiefActionResultScreenViewModel result = Assert.IsOfType<ThiefActionResultScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(result.Title, Is.EqualTo(new TextSpans([new TextSpan("Success!", TextStyle.None)])));
        Assert.That(result.Text, Is.EqualTo("Resources have been stolen from the market!"));
        Assert.That(result.ActionName, Is.EqualTo("StealMarket-name"));
        Assert.That(result.ActionIcon, Is.EqualTo(IconMoniker.ThiefActionStealMarket));
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.ImageKey, Is.EqualTo(new AssetSpriteKey.ThiefActionImage(WorldThiefActionType.StealGold, IsLarge: true) { ModId = null }));
        Assert.That(gameModel.Snapshot.WorldState.Players[player1.Id].Resources, Is.EqualTo(new WorldResourceSet(0, 0, 0, 42, 0, 0)));
        Assert.That(gameModel.Snapshot.WorldState.Sites[site.Id], Is.EqualTo(site with { Resources = new WorldResourceSet(500, 0, 0, 58, 0, 0) }));

        gameViewModel.EscapeCommand.Execute(null);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.IsActive, Is.True);
    }

    [Test]
    public async Task ThiefMarketWithoutActionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(7, 7);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        WorldStack thiefStack = TestHelpers.SimpleStack(
            new WorldStackId("thief"),
            player1.Id,
            new WorldPosition(5, 4),
            TestHelpers.SingleUnitGrid(new WorldUnitId("thief"), thief),
            movementPoints: 20);

        WorldMarketSite site = new(
            new WorldSiteId("site"),
            new WorldFootprint(new WorldPosition(2, 2), 3, 3),
            Variant: new WorldObjectVariant(0),
            TitleTextId: new ScenarioTextId("Title"),
            GreetingTextId: new ScenarioTextId("Greeting"),
            Resources: new WorldResourceSet(500, 0, 0, 100, 0, 0),
            InfiniteResources: [],
            VisitorIds: [],
            AiPriority: 3);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(thief)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithStack(thiefStack)
            .WithSite(site)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(thiefStack.Position, null, 1);
        world.UpdateHover(site.Entrance, null);

        Assert.That(world.CursorType, Is.EqualTo(AssetAnimationKey.CursorType.Default));
    }

    [Test]
    public void MapGridSettingTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        WorldRenderState plain = BuildWorldState(world);

        Assert.That(plain.MapGrid, Is.Null);

        gameViewModel.UpdateSettings(GameSettings.Create(70, 70, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, true, true));

        Assert.That(BuildWorldState(world), Is.EqualTo(plain with { MapGrid = new WorldRenderState.MapGridOverlay([new WorldRenderState.MapGridArea(Theme.World.MapGrid.LightLineColor, [new WorldPosition(0, 0), new WorldPosition(1, 0), new WorldPosition(2, 0)])]) }));

        gameViewModel.UpdateSettings(GameSettings.Create(70, 70, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true));

        Assert.That(BuildWorldState(world), Is.EqualTo(plain));
    }

    [Test]
    public void InfoUnitHoverTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 3);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Dwarf, map);
        UnitDefinition knight = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                NameTextId = new GlobalTextId("Knight")
            };

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(knight)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(TestHelpers.SimpleStack(new WorldStackId("Knight"), player.Id, new WorldPosition(1, 1), TestHelpers.SingleUnitGrid(new WorldUnitId("knight"), knight), movementPoints: 6))
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.HandleMapRightClick(new WorldPosition(1, 1), null);

        WorldStackInfoViewModel info = Assert.IsOfType<WorldStackInfoViewModel>(world.PositionInfo);
        WorldUnitGroupInfoUnitViewModel unit = info.Grid.Units[0];

        Assert.That(world.PositionInfoDetails, Is.Null);

        world.UpdatePositionInfoHover(unit);

        UnitDetailsViewModel details = Assert.IsOfType<UnitDetailsViewModel>(world.PositionInfoDetails);

        Assert.That(details.Name, Is.EqualTo("Knight"));

        world.UpdatePositionInfoHover(null);

        Assert.That(world.PositionInfoDetails, Is.Null);

        world.UpdatePositionInfoHover(unit);
        world.HidePositionInfo();

        Assert.That(world.PositionInfoDetails, Is.Null);

        world.UpdatePositionInfoHover(unit);

        Assert.That(world.PositionInfoDetails, Is.Null);
    }

    [Test]
    public async Task ExchangeTargetMultipleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack hero = TestHelpers.SimpleStack(
            new WorldStackId("Hero"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("heroLeader"), leaderDefinition.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 20);

        WorldStack escort = TestHelpers.SimpleStack(
            new WorldStackId("Escort"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (new WorldUnit(new WorldUnitId("escortLeader"), leaderDefinition.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom),
                    (new WorldUnit(new WorldUnitId("escortSoldier"), soldierDefinition.Id, 35, 0, 1, [], null, false), GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        WorldStack scout = TestHelpers.SimpleStack(
            new WorldStackId("Scout"),
            player.Id,
            new WorldPosition(3, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("scoutLeader"), leaderDefinition.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(hero)
            .WithStack(escort)
            .WithStack(scout)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        await world.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.Exchange(hero.Id));

        ExchangeTargetScreenViewModel picker = Assert.IsOfType<ExchangeTargetScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(FormatExchangeTargets(picker.Targets), Is.EqualTo([
            "Escort | unit-portrait/leader | name | Lv. 1 | unit-portrait/soldier",
            "Scout | unit-portrait/leader | name | Lv. 1 | "
        ]));

        await picker.Targets[1].SelectCommand.ExecuteAsync(null);

        ManagementScreenViewModel exchange = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        ExchangeTabViewModel tab = Assert.IsOfType<ExchangeTabViewModel>(exchange.Tab);
        StackLeaderViewModel otherLeader = Assert.NotNull(tab.OtherLeader);

        Assert.That(otherLeader.StackId, Is.EqualTo(new WorldStackId("Scout")));

        exchange.Close();

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task ExchangeTargetSingleTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 8);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 3);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 35, initiative: 50, damage: 10);
        IGameDefinitionProvider stackDefinitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack hero = TestHelpers.SimpleStack(
            new WorldStackId("Hero"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [(new WorldUnit(new WorldUnitId("heroLeader"), leaderDefinition.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom)]),
            movementPoints: 20);

        WorldStack escort = TestHelpers.SimpleStack(
            new WorldStackId("Escort"),
            player.Id,
            new WorldPosition(5, 4),
            TestHelpers.StackUnitGrid(
                stackDefinitions,
                [
                    (new WorldUnit(new WorldUnitId("escortLeader"), leaderDefinition.Id, 100, 0, 1, [], null, false), GridPosition.FrontBottom),
                    (new WorldUnit(new WorldUnitId("escortSoldier"), soldierDefinition.Id, 35, 0, 1, [], null, false), GridPosition.FrontCenter)
                ]),
            movementPoints: 20);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leaderDefinition)
            .WithDefinition(soldierDefinition)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithStack(hero)
            .WithStack(escort)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(4, 4), null, 1);
        await world.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.Exchange(hero.Id));

        ManagementScreenViewModel exchange = Assert.IsOfType<ManagementScreenViewModel>(gameViewModel.TopScreen);
        ExchangeTabViewModel tab = Assert.IsOfType<ExchangeTabViewModel>(exchange.Tab);
        StackLeaderViewModel otherLeader = Assert.NotNull(tab.OtherLeader);

        Assert.That(otherLeader.StackId, Is.EqualTo(new WorldStackId("Escort")));
    }

    [Test]
    public async Task ObjectiveChangeTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Human],
            VerifiedRaces: [WorldRace.Human],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects:
            [
                new ScenarioEventChangeObjectiveEffect(new ScenarioTextId("Capture the city.")),
                new ScenarioEventPopupEffect(new ScenarioTextId("The city has fallen."), ScenarioEventPopupAudience.Triggerer, null, IsPortraitLeft: true, IsPortraitTriggerer: false)
            ],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithScenarioEvent(scenarioEvent)
            .WithScenarioState(WorldScenarioState.Empty with { ObjectiveTextId = new ScenarioTextId("Hold the pass.") })
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        ObjectiveChangeScreenViewModel objectiveChange = Assert.IsOfType<ObjectiveChangeScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(objectiveChange.Objective, Is.EqualTo("Capture the city."));

        gameViewModel.EscapeCommand.Execute(null);
        CloseTurnIncome(gameViewModel);

        ScenarioEventPopupViewModel popup = Assert.IsOfType<ScenarioEventPopupViewModel>(gameViewModel.TopScreen);

        Assert.That(
            popup.Messages,
            Is.EqualTo(new ScenarioEventPopupMessageViewModel[]
            {
                new(new ScenarioEventPopupMessage([new ScenarioTextSpan("The city has fallen.", ScenarioTextSpanType.Text)], Emote: null, "", PortraitKey: null, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("The city has fallen.")) { ModId = null }))
            }));

        gameViewModel.EscapeCommand.Execute(null);
        CloseTurnIncome(gameViewModel);

        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
    }

    [Test]
    public async Task CastSpellSelectionTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldSpellDefinitionId restoreId = new("restore");

        WorldSpellDefinition restore = new(
            restoreId,
            new GlobalTextId("Restoration"),
            new GlobalTextId("description"),
            new GlobalTextId("effect"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [restoreId])
        };

        WorldStack alpha = TestHelpers.SimpleStack(
            new WorldStackId("Alpha"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leaderDefinition),
            movementPoints: 2);
        WorldStack bravo = TestHelpers.SimpleStack(
            new WorldStackId("Bravo"),
            player.Id,
            new WorldPosition(2, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader2"), leaderDefinition),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(restore)
            .WithStack(alpha)
            .WithStack(bravo)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectStack(alpha.Id);
        world.SelectAction(new WorldCursorAction.CastSpell(restoreId));

        Assert.That(world.HasSelectedAction, Is.True);
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 2 / 10 | selected | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 2 / 10 | - | - | -"
        ]));

        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        Assert.That(world.HasSelectedAction, Is.False);
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 2 / 10 | selected | - | -",
            "Bravo | unit-event-portrait/leader | name | level 1 | 3 / 10 | - | - | -"
        ]));
    }

    [Test]
    public async Task RepeatedScenarioSpellTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);
        WorldSpellDefinitionId restoreId = new("restore");

        WorldSpellDefinition restore = new(
            restoreId,
            new GlobalTextId("Restoration"),
            new GlobalTextId("description"),
            new GlobalTextId("effect"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldRestoreMovementSpellEffect(10),
            AiType: WorldAiSpellType.All);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);

        ScenarioLocationDefinition altar = new(
            new ScenarioLocationId("Altar"),
            new ScenarioTextId("Altar"),
            new WorldPosition(1, 0),
            0);

        ScenarioEventDefinition scenarioEvent = new(
            Id: new ScenarioEventId("Event1"),
            AffectedRaces: [WorldRace.Undead],
            VerifiedRaces: [WorldRace.Undead],
            Conditions: [new ScenarioEventFrequencyCondition(1)],
            Effects:
            [
                new ScenarioEventCastSpellMapEffect(restoreId, altar.Id, CasterId: null),
                new ScenarioEventCastSpellMapEffect(restoreId, altar.Id, CasterId: null)
            ],
            Enabled: true,
            OccurOnce: true,
            Chance: 100,
            Order: 0);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(restore)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .WithScenarioLocation(altar)
            .WithScenarioEvent(scenarioEvent)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());
        CloseTurnIncome(gameViewModel);

        WorldAnimationState? first = world.RenderRequest.Animation;

        Assert.That(first, Is.EqualTo(new WorldAnimationState.SpellCast(restoreId, new WorldPosition(1, 0), SummonedStackId: null, AnimationRate.Sprites)));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        WorldAnimationState? second = world.RenderRequest.Animation;

        Assert.That(second, Is.EqualTo(new WorldAnimationState.SpellCast(restoreId, new WorldPosition(1, 0), SummonedStackId: null, AnimationRate.Sprites)));
        Assert.That(second, Is.Not.SameAs(first));

        world.CompleteAnimation();
        CloseTurnIncome(gameViewModel);

        Assert.That(world.RenderRequest.Animation, Is.Null);
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
    }

    [Test]
    public async Task CastSummonSpellTest()
    {
        WorldMap map = TestHelpers.SimpleMap(3, 1);

        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 10, leadership: 3);

        UnitDefinition summonDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("summon", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 8, leadership: 1) with
            {
                Category = UnitCategory.Summon
            };

        WorldSpellDefinition summon = new(
            new WorldSpellDefinitionId("summon"),
            new GlobalTextId("Summon"),
            new GlobalTextId("description"),
            new GlobalTextId("effect"),
            WorldRace.Undead,
            Level: 1,
            WorldResourceSet.Empty,
            PurchaseCost: WorldResourceSet.Empty,
            AreaRadius: 0,
            new WorldSummonStackSpellEffect(summonDefinition.Id),
            AiType: WorldAiSpellType.All);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Spellbook = new WorldPlayerSpellbook([], [summon.Id])
        };

        WorldStack alpha = TestHelpers.SimpleStack(
            new WorldStackId("Alpha"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leaderDefinition),
            movementPoints: 2);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(leaderDefinition)
            .WithDefinition(summonDefinition)
            .WithDefinition(summon)
            .WithStack(alpha)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        session.World.DispatchCommand(new WorldStartGameCommand());

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        world.SelectStack(alpha.Id);
        world.SelectAction(new WorldCursorAction.CastSpell(summon.Id));
        await world.HandleMapClickAsync(new WorldPosition(2, 0), null, 1);

        Assert.That(world.HasSelectedAction, Is.False);
        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 10 / 10 | - | - | -",
            "Stack0001 | unit-event-portrait/summon | name | level 1 | 8 / 8 | selected | - | -"
        ]));

        world.CompleteAnimation();

        Assert.That(FormatStackItems(world.StackItems), Is.EqualTo([
            "Alpha | unit-event-portrait/leader | name | level 1 | 10 / 10 | - | - | -",
            "Stack0001 | unit-event-portrait/summon | name | level 1 | 8 / 8 | selected | - | -"
        ]));
    }

    [Test]
    public async Task CreateRodUnaffordableTest()
    {
        WorldMap map = TestHelpers.SimpleMap(5, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            Resources = WorldResourceSet.Empty
        };

        UnitDefinition leader = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("Leader", maxHitpoints: 10, initiative: 50, damage: 5),
                movementPoints: 10, leadership: 6) with
            {
                LeaderAbilities = LeaderAbility.Rod
            };
        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack"),
            player.Id,
            new WorldPosition(0, 0),
            TestHelpers.SingleUnitGrid(new WorldUnitId("leader"), leader),
            movementPoints: 10);

        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(leader)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithStack(stack)
            .WithSubrace(TestHelpers.NeutralSubrace)
            .BuildSession();

        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await world.HandleMapClickAsync(new WorldPosition(0, 0), null, 1);

        Assert.That(world.StackActions, Is.EqualTo(new WorldStackActionsViewModel(
            [
                new WorldStackActionItemViewModel("Plant rod", IconMoniker.PlantRod, "R", IsAvailable: true, IsHighlighted: false, new WorldStackAction.CreateRod(stack.Id)),
                new WorldStackActionItemViewModel("Destroy rod", IconMoniker.DestroyRod, "Shift+R", IsAvailable: false, IsHighlighted: false, new WorldStackAction.DestroyRod(stack.Id))
            ])));

        await world.ActivateStackActionCommand.ExecuteAsync(new WorldStackAction.CreateRod(stack.Id));

        Assert.That(gameViewModel.Alert.Current, Is.EqualTo(new Alert(
            AlertType.Error,
            IconMoniker.Warning,
            "Not enough resources",
            Details: null)));
        Assert.That(world.HasSelectedAction, Is.False);
    }
    [Test]
    public async Task TurnIncomeSummaryTest()
    {
        WorldMap map = TestHelpers.SimpleMap(2, 1);
        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map);
        (GameSession session, _) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .BuildSession();
        GameModel gameModel = new(session, TestGameTextProvider.Instance, NullLog.Instance, SynchronousTaskScheduler.Instance);
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();
        WorldScreenViewModel world = new(gameModel, gameViewModel, new RandomProvider(0));
        gameViewModel.ShowScreen(world);
        world.CompleteGameStart();

        await gameModel.World.DispatchCommandAsync(new WorldStartGameCommand());

        LootScreenViewModel first = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);
        Assert.That(first.Title.Text, Is.EqualTo("Income per turn"));
        Assert.That(first.Resources?.Resources, Is.EqualTo(new WorldResourceSet(100, 0, 0, 25, 0, 0)));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.False);
        first.Close();
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);

        await world.EndTurnCommand.ExecuteAsync(null);

        LootScreenViewModel second = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);
        Assert.That(second.Title.Text, Is.EqualTo("Income per turn"));
        Assert.That(second, Is.Not.SameAs(first));
        second.Close();
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));

        using SettingsScreenViewModel settings = new(gameViewModel);
        settings.ShowTurnIncomeSummary = false;
        await world.EndTurnCommand.ExecuteAsync(null);
        Assert.That(gameViewModel.TopScreen, Is.SameAs(world));
        Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);

        settings.ShowTurnIncomeSummary = true;
        await world.EndTurnCommand.ExecuteAsync(null);
        LootScreenViewModel enabled = Assert.IsOfType<LootScreenViewModel>(gameViewModel.TopScreen);
        Assert.That(enabled.Title.Text, Is.EqualTo("Income per turn"));
        enabled.Close();
    }

    private static void CloseTurnIncome(GameViewModel gameViewModel)
    {
        if (gameViewModel.TopScreen is LootScreenViewModel { Title.Text: "Income per turn" } income)
        {
            income.Close();
        }
    }
}
