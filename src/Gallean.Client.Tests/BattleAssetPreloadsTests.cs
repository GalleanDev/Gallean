namespace Gallean.Client.Tests;

public sealed class BattleAssetPreloadsTests
{
    private static readonly AssetPreloadItem Sound = new AssetPreloadItem.Sound(new AssetSoundKey.BattleEffect.Heal { ModId = null });

    private sealed class Lease : IDisposable
    {
        public int Releases { get; private set; }

        public void Dispose()
        {
            Releases++;
        }
    }

    private sealed class Loader : IAssetPreloader, IAssetMetadataProvider
    {
        public int ImageRevision { get; set; }
        public Language? AudioLanguage { get; set; }
        public List<Lease> Leases { get; } = [];
        public CancellationToken Cancellation { get; private set; }
        public TaskCompletionSource<IDisposable> Pending { get; } = new();

        public AssetSpriteMetadata? GetOptionalSpriteMetadata(AssetSpriteKey key) => null;
        public AssetAnimationMetadata? GetOptionalAnimationMetadata(AssetAnimationKey key) => null;
        public AssetSoundMetadata? GetOptionalSoundMetadata(AssetSoundKey key) => null;

        public Task<IDisposable> PreloadAsync(IEnumerable<AssetPreloadItem> items)
        {
            Lease lease = new();
            Leases.Add(lease);
            return Task.FromResult<IDisposable>(lease);
        }

        public Task<IDisposable> PreloadDeferredAsync(IEnumerable<AssetPreloadItem> items, CancellationToken token)
        {
            Cancellation = token;
            return Pending.Task;
        }
    }

    [Test]
    public async Task ReusesOnlyCompletedBatchesForCurrentScaleAndLanguage()
    {
        Loader loader = new();
        using BattleAssetPreloads preloads = new(loader, loader);

        await preloads.LoadAsync([Sound]);
        await preloads.LoadAsync([Sound]);
        Assert.That(loader.Leases, Has.Count.EqualTo(1));
        Assert.That(loader.Leases[0].Releases, Is.Zero);

        loader.ImageRevision = 1;
        await preloads.LoadAsync([Sound]);
        loader.AudioLanguage = Language.German;
        await preloads.LoadAsync([Sound]);

        Assert.That(loader.Leases, Has.Count.EqualTo(3));
        Assert.That(loader.Leases.Select(lease => lease.Releases), Is.EqualTo(new[] { 1, 1, 0 }));
        preloads.Dispose();
        Assert.That(loader.Leases.Select(lease => lease.Releases), Is.EqualTo(new[] { 1, 1, 1 }));
    }

    [Test]
    public async Task ForegroundDoesNotWaitForDeferredBatchAndCloseReleasesLateResult()
    {
        Loader loader = new();
        using BattleAssetPreloads preloads = new(loader, loader);
        Task loading = preloads.LoadAsync([Sound], deferred: true);

        await preloads.LoadAsync([Sound]);
        Assert.That(loader.Leases, Has.Count.EqualTo(1));
        Assert.That(loader.Cancellation.IsCancellationRequested, Is.False);

        preloads.Dispose();
        Assert.That(loader.Cancellation.IsCancellationRequested, Is.True);
        Assert.That(loader.Leases[0].Releases, Is.EqualTo(1));

        Lease late = new();
        loader.Pending.SetResult(late);
        await loading;
        Assert.That(late.Releases, Is.EqualTo(1));
    }

    [Test]
    public async Task StaleDeferredBatchCannotSatisfyNextRequest()
    {
        Loader loader = new();
        using BattleAssetPreloads preloads = new(loader, loader);
        Task loading = preloads.LoadAsync([Sound], deferred: true);

        loader.ImageRevision = 2;
        Lease stale = new();
        loader.Pending.SetResult(stale);
        await loading;
        await preloads.LoadAsync([Sound]);

        Assert.That(stale.Releases, Is.EqualTo(1));
        Assert.That(loader.Leases, Has.Count.EqualTo(1));
    }
}
