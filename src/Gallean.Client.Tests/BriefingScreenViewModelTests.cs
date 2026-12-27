using Gallean.Configuration;
using Gallean.Tests.Common;
using SkiaSharp;

namespace Gallean.Client.Tests;

public sealed class BriefingScreenViewModelTests
{
    private sealed class TestAudioPlayer : IAudioPlayer
    {
        public List<string> Actions { get; } = [];
        public float SoundVolume { get; set; }
        public float MusicVolume { get; set; }

        public IAudioPlayback? PlaySound(AssetSoundKey key)
        {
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

    [Test]
    public async Task StartGameTest()
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration("S108SC0000", Configuration: null, CustomScenarioId: null, ModId: null));

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(gameViewModel.RootScreen, Is.SameAs(briefing));
        Assert.That(briefing.Title, Is.EqualTo("The Alliance"));
        Assert.That(
            briefing.Briefing,
            Is.EqualTo(
            [
                new ScenarioTextSpan("During the harsh battles against Erhog, corrupted nobles, making sure nobility got their due, looted the ", ScenarioTextSpanType.Text),
                new ScenarioTextSpan("Empire", ScenarioTextSpanType.Faction),
                new ScenarioTextSpan("'s treasure. Many peasants had no food, and the fear of starvation forced them to follow petty agitators who claimed new leadership for the ", ScenarioTextSpanType.Text),
                new ScenarioTextSpan("Empire", ScenarioTextSpanType.Faction),
                new ScenarioTextSpan(".\n\nSoon, Nevendaar found itself on the brink of revolution. ", ScenarioTextSpanType.Text),
                new ScenarioTextSpan("Hubert de Lalye", ScenarioTextSpanType.Character),
                new ScenarioTextSpan(" proposed to replenish the ", ScenarioTextSpanType.Text),
                new ScenarioTextSpan("Empire", ScenarioTextSpanType.Faction),
                new ScenarioTextSpan("'s chests with his… personal belongings, in exchange for the royal crown of course. Evidently, many nobles accepted the offer, fearing the loss of their aristocratic privileges.\n\nThe ", ScenarioTextSpanType.Text),
                new ScenarioTextSpan("Empire", ScenarioTextSpanType.Faction),
                new ScenarioTextSpan(" was then divided. On one side of the schism were the virtuous nobles, who remained true to the Emperor Demosthene; opposing him, ", ScenarioTextSpanType.Text),
                new ScenarioTextSpan("Hubert de Lalye", ScenarioTextSpanType.Character),
                new ScenarioTextSpan(", the newly crowned prince of opportunism gathered his renegade forces. The only solution for the Emperor's followers was to seek the help of the ", ScenarioTextSpanType.Text),
                new ScenarioTextSpan("Mountain Clans", ScenarioTextSpanType.Faction),
                new ScenarioTextSpan(". ", ScenarioTextSpanType.Text),
                new ScenarioTextSpan("Empire", ScenarioTextSpanType.Faction),
                new ScenarioTextSpan(" emissaries were urged to seek Slookarijj Darkstone, member of the Clans counsel and friend of high king Morok Cloudkeeper.", ScenarioTextSpanType.Text)
            ]));
        Assert.That(briefing.Objective, Is.EqualTo("Find the Mountain Clans Diplomat Slookarijj"));
        Assert.That(briefing.Background?.SpriteKey, Is.EqualTo(new AssetSpriteKey.RaceSelectionBackground(WorldRace.Human) { ModId = null }));
        Assert.That(briefing.Video, Is.Null);
        Assert.That(briefing.HasVideo, Is.False);
        Assert.That(briefing.HasVoice, Is.False);
        Assert.That(briefing.Music.Queue?.Tracks, Is.EqualTo([new AssetSoundKey.BriefingMusic { ModId = null }]));
        Assert.That(briefing.Music.Queue?.IsLooping, Is.True);
    }

    [Test]
    public async Task ContinueTest()
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration("S108SC0000", Configuration: null, CustomScenarioId: null, ModId: null));

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        await briefing.ContinueCommand.ExecuteAsync(null);

        Assert.IsOfType<WorldScreenViewModel>(gameViewModel.RootScreen);
        Assert.That(briefing.IsOpen, Is.False);
    }

    [Test]
    public async Task CloseTest()
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration("S108SC0000", Configuration: null, CustomScenarioId: null, ModId: null));

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        gameViewModel.EscapeCommand.Execute(null);

        Assert.IsOfType<WorldScreenViewModel>(gameViewModel.RootScreen);
        Assert.That(briefing.IsOpen, Is.False);
    }

    [Test]
    public async Task NoBriefingTest()
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration(GameLoader.TutorialScenarioId, Configuration: null, CustomScenarioId: null, ModId: null));

        Assert.IsOfType<WorldScreenViewModel>(gameViewModel.RootScreen);
    }

    [Test]
    public async Task VoiceTest()
    {
        TestAssetProviderBuilder assetsBuilder = new();
        using TestAssetProvider assets = assetsBuilder
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(key => key.CanonicalId == "briefing-voice/s108sc0000" ? assetsBuilder.CreateSound(1, 2, 3) : null, long.MaxValue)
            .Build();
        TestAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithAudioPlayer(audioPlayer)
            .Build();

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration("S108SC0000", Configuration: null, CustomScenarioId: null, ModId: null));

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(briefing.HasVoice, Is.True);
        Assert.That(audioPlayer.Actions, Is.EqualTo(["Voice:briefing-voice/s108sc0000"]));
    }

    [Test]
    public async Task VoiceOverOffTest()
    {
        TestAssetProviderBuilder assetsBuilder = new();
        using TestAssetProvider assets = assetsBuilder
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(key => key.CanonicalId == "briefing-voice/s108sc0000" ? assetsBuilder.CreateSound(1, 2, 3) : null, long.MaxValue)
            .Build();
        TestAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithAudioPlayer(audioPlayer)
            .WithSettings(GameSettings.Default with { VoiceOver = false })
            .Build();

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration("S108SC0000", Configuration: null, CustomScenarioId: null, ModId: null));

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(briefing.HasVoice, Is.True);
        Assert.That(audioPlayer.Actions, Is.EqualTo(["Voice:briefing-voice/s108sc0000"]));
    }

    [Test]
    public async Task VideoTest()
    {
        TestAssetProviderBuilder assetsBuilder = new();
        Animation video = assetsBuilder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 640, Height: 360, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [assetsBuilder.CreateSprite(SKColors.Black, 640, 360)]);
        AssetSound voice = assetsBuilder.CreateSound(1, 2, 3) with
        {
            Metadata = new AssetSoundMetadata(AnimationFrame: null, StartTime: TimeSpan.FromMilliseconds(12745.0))
        };
        using TestAssetProvider assets = assetsBuilder
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(key => key.CanonicalId == "briefing-video/s108sc0000" ? video : null, long.MaxValue)
            .ResolveSound(key => key.CanonicalId == "briefing-voice/s108sc0000" ? voice : null, long.MaxValue)
            .Build();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .Build();

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration("S108SC0000", Configuration: null, CustomScenarioId: null, ModId: null));

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(briefing.Video, Is.EqualTo(new AssetAnimationKey.BriefingVideo(new ScenarioId("S108SC0000")) { ModId = null }));
        Assert.That(briefing.HasVideo, Is.True);
        Assert.That(briefing.VideoStartTime, Is.EqualTo(TimeSpan.FromSeconds(13.5)));
        Assert.That(briefing.Background, Is.Null);
    }

    [Test]
    public async Task ToggleTextTest()
    {
        GameViewModel gameViewModel = new TestGameViewModelBuilder().Build();

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration("S108SC0000", Configuration: null, CustomScenarioId: null, ModId: null));

        BriefingScreenViewModel briefing = Assert.IsOfType<BriefingScreenViewModel>(gameViewModel.TopScreen);

        Assert.That(briefing.IsTextVisible, Is.True);
        Assert.That(briefing.ToggleTextLabel, Is.EqualTo("Hide text"));

        briefing.ToggleTextCommand.Execute(null);

        Assert.That(briefing.IsTextVisible, Is.False);
        Assert.That(briefing.ToggleTextLabel, Is.EqualTo("Show text"));

        briefing.ToggleTextCommand.Execute(null);

        Assert.That(briefing.IsTextVisible, Is.True);
        Assert.That(briefing.ToggleTextLabel, Is.EqualTo("Hide text"));
    }

    [Test]
    public async Task LeaveTest()
    {
        TestAssetProviderBuilder assetsBuilder = new();
        using TestAssetProvider assets = assetsBuilder
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(key => key.CanonicalId == "briefing-voice/s108sc0000" ? assetsBuilder.CreateSound(1, 2, 3) : null, long.MaxValue)
            .Build();
        TestAudioPlayer audioPlayer = new();
        GameViewModel gameViewModel = new TestGameViewModelBuilder()
            .WithAssets(assets)
            .WithAudioPlayer(audioPlayer)
            .Build();

        await gameViewModel.StartGameCommand.ExecuteAsync(new GameConfiguration("S108SC0000", Configuration: null, CustomScenarioId: null, ModId: null));

        await gameViewModel.ShowMainMenuCommand.ExecuteAsync(null);

        Assert.That(audioPlayer.Actions, Is.EqualTo(
        [
            "Voice:briefing-voice/s108sc0000",
            "Music:menu-music",
            "Stop:briefing-voice/s108sc0000"
        ]));
    }
}
