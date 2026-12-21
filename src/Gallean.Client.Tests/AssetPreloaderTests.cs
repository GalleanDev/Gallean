using Gallean.Tests.Common;
using SkiaSharp;

namespace Gallean.Client.Tests;

public sealed class AssetPreloaderTests
{
    private sealed class RequestLatch
    {
        private readonly ManualResetEventSlim release = new();
        private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int blocked;

        public int FirstThreadId { get; private set; }

        public Task WaitUntilStartedAsync()
        {
            return started.Task;
        }

        public void Release()
        {
            release.Set();
        }

        public void BlockOnFirstRequest(AssetKey key)
        {
            if (Interlocked.Exchange(ref blocked, 1) == 0)
            {
                FirstThreadId = Environment.CurrentManagedThreadId;
                started.SetResult();
                release.Wait();
            }
        }
    }

    [Test]
    public async Task CancelAfterOneDecodeReleasesTheLeaseAndSkipsTheRest()
    {
        using CancellationTokenSource stop = new();
        AssetSoundKey first = new AssetSoundKey.TurnStart { ModId = null };
        AssetSoundKey second = new AssetSoundKey.InterfaceOpen { ModId = null };
        TestAssetProviderBuilder builder = new();
        AssetSound data = builder.CreateSound(TestSounds.Create(SoundDecoder.MixerSampleRate, SoundDecoder.MixerChannels, 64));
        int decodes = 0;
        using TestAssetProvider assets = builder
            .ResolveSprite(_ => null, 0)
            .ResolveAnimation(_ => null, 0)
            .ResolveSound(_ =>
            {
                decodes++;
                stop.Cancel();

                return data;
            }, 0)
            .Build();
        AssetPreloader loader = new(assets);

        try
        {
            using IDisposable batch = await loader.PreloadDeferredAsync(
                [new AssetPreloadItem.Sound(first), new AssetPreloadItem.Sound(second)], stop.Token);
            Assert.Fail("Cancelled batch completed normally.");
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }

        Assert.That(assets.OptionalAssets, Is.EqualTo(new[] { first }));

        // A zero-size cache evicts immediately once the cancelled lease is gone.
        using IDisposable again = await loader.PreloadDeferredAsync([new AssetPreloadItem.Sound(first)], CancellationToken.None);
        Assert.That(decodes, Is.EqualTo(2));
    }

    [Test]
    public async Task ForegroundCanRunDuringDeferredLoadAndWaitingBatchCanBeCancelled()
    {
        RequestLatch latch = new();
        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => null, 0)
            .ResolveAnimation(_ => null, 0)
            .ResolveSound(_ => null, 0)
            .OnRequest(latch.BlockOnFirstRequest)
            .Build();
        AssetPreloader loader = new(assets);
        AssetPreloadItem first = new AssetPreloadItem.Sound(new AssetSoundKey.TurnStart { ModId = null });
        AssetPreloadItem foreground = new AssetPreloadItem.Sound(new AssetSoundKey.InterfaceOpen { ModId = null });
        using CancellationTokenSource stop = new();
        Task<IDisposable> started = loader.PreloadDeferredAsync([first], CancellationToken.None);

        try
        {
            await latch.WaitUntilStartedAsync().WaitAsync(TimeSpan.FromSeconds(10));
            Task<IDisposable> waiting = loader.PreloadDeferredAsync([first], stop.Token);
            stop.Cancel();

            try
            {
                using IDisposable cancelled = await waiting.WaitAsync(TimeSpan.FromSeconds(10));
                Assert.Fail("Queued batch completed normally.");
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
            }

            using IDisposable ready = await loader.PreloadAsync([foreground]).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That(assets.OptionalAssets, Has.Count.EqualTo(2));
        }
        finally
        {
            latch.Release();
            using IDisposable batch = await started;
        }
    }

    [Test]
    public async Task PreloadInitialTest()
    {
        UnitDefinitionId definitionId = new("ATK");
        AssetSpriteKey.BattleBackground background = new(new AssetSpriteKey.BattleLocation.Terrain(WorldMapTerrain.Human), 1) { ModId = null };
        AssetAnimationKey.BattleUnitAura aura = new(definitionId, AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = null };
        AssetPreloadPlan plan = new(
            [
                new AssetPreloadItem.Sprite(background),
                new AssetPreloadItem.Animation(new AssetAnimationKey.BattleUnitShadow(definitionId, AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = null }),
                new AssetPreloadItem.Animation(new AssetAnimationKey.BattleUnit(definitionId, AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = null }),
                new AssetPreloadItem.Animation(aura)
            ],
            [],
            []);

        TestAssetProviderBuilder builder = new();
        Sprite sprite = builder.CreateSprite(SKColors.White, 1, 1);
        Animation animation = builder.CreateAnimation(
            new AssetAnimationMetadata(FrameCount: 1, Width: 1, Height: 1, OffsetX: 0, OffsetY: 0, TriggerFrame: null, SecondTriggerFrame: null),
            [sprite]);
        RequestLatch latch = new();
        using TestAssetProvider assets = builder
            .ResolveSprite(_ => sprite, long.MaxValue)
            .ResolveAnimation(_ => animation, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .OnRequest(latch.BlockOnFirstRequest)
            .Build();
        AssetPreloader preloader = new(assets);

        Task<IDisposable> preloadTask = preloader.PreloadAsync(plan.InitialRequired);
        await latch.WaitUntilStartedAsync();

        Assert.That(preloadTask.IsCompleted, Is.False);
        Assert.That(latch.FirstThreadId, Is.Not.EqualTo(Environment.CurrentManagedThreadId));

        latch.Release();
        using IDisposable leases = await preloadTask;

        AssetKey[] preloadedAssets =
        [
            background,
            new AssetAnimationKey.BattleUnitShadow(definitionId, AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = null },
            new AssetAnimationKey.BattleUnit(definitionId, AssetAnimationKey.BattleUnitPose.Idle, BattleSide.Attacker) { ModId = null },
            aura
        ];

        Assert.That(assets.OptionalAssets, Is.EquivalentTo(preloadedAssets));
        Assert.That(assets.RequiredAssets, Is.Empty);
    }

    [Test]
    public async Task PreloadSoundTest()
    {
        AssetSoundKey key = new AssetSoundKey.BattleEffect.Heal { ModId = null };
        TestAssetProviderBuilder builder = new();
        AssetSound data = builder.CreateSound(TestSounds.Create(SoundDecoder.MixerSampleRate, SoundDecoder.MixerChannels, 64));
        int resolvedCount = 0;

        using TestAssetProvider assets = builder
            .ResolveSprite(_ => throw new KeyNotFoundException(), long.MaxValue)
            .ResolveAnimation(_ => throw new KeyNotFoundException(), long.MaxValue)
            .ResolveSound(_ =>
            {
                resolvedCount++;

                return data;
            }, long.MaxValue)
            .Build();
        AssetPreloader preloader = new(assets);

        using IDisposable leases = await preloader.PreloadAsync([new AssetPreloadItem.Sound(key)]);

        using AssetCache<Sound>.Lease lease = Assert.NotNull(assets.GetOptionalSound(key));
        Sound sound = lease.Value;

        Assert.That(assets.OptionalAssets, Is.EqualTo([key, key]));
        Assert.That(resolvedCount, Is.EqualTo(1));
        Assert.That(sound.Samples, Has.Length.EqualTo(128));
    }
}
