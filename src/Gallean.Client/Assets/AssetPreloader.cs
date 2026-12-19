using Gallean.Common;

namespace Gallean.Client;

internal sealed class AssetPreloader(IAssetProvider assets) : IAssetPreloader
{
    private const int MaxParallelLoads = 4;

    private readonly SemaphoreSlim deferred = new(1, 1);

    public bool SupportsScenePreparation => true;

    public Task<IDisposable> PreloadAsync(IEnumerable<AssetPreloadItem> items)
    {
        return LoadAsync(items, MaxParallelLoads, CancellationToken.None);
    }

    // One speculative decoder per preloader, even across overlapping screens.
    // Foreground requests never wait for the speculative queue.
    public async Task<IDisposable> PreloadDeferredAsync(IEnumerable<AssetPreloadItem> items, CancellationToken token)
    {
        await deferred.WaitAsync(token).ConfigureAwait(false);

        try
        {
            return await LoadAsync(items, 1, token).ConfigureAwait(false);
        }
        finally
        {
            deferred.Release();
        }
    }

    private async Task<IDisposable> LoadAsync(IEnumerable<AssetPreloadItem> items, int parallelism, CancellationToken token)
    {
        ParallelOptions options = new() { MaxDegreeOfParallelism = parallelism, CancellationToken = token };
        Lock locker = new();
        CleanupList leases = new();

        try
        {
            await Parallel.ForEachAsync(items.Distinct(), options, async (item, _) =>
            {
                IDisposable? lease = item.Preload(assets);

                if (lease is not null)
                {
                    lock (locker)
                    {
                        leases.Add(lease);
                    }
                }
            });
        }
        catch
        {
            leases.Dispose();

            throw;
        }

        return leases;
    }
}
