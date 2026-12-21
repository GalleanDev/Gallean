using Gallean.Common;

namespace Gallean.Client;

// Owns the leases for one battle. A speculative batch in flight must never
// delay an attack or stand in for an already acquired lease.
internal sealed class BattleAssetPreloads(IAssetMetadataProvider assets, IAssetPreloader preloader) : IDisposable
{
    private readonly CancellationTokenSource lifetime = new();
    private readonly Lock gate = new();
    private readonly HashSet<AssetPreloadItem> completed = [];
    private CleanupList leases = new();
    private (int Images, Language? Audio) version;
    private bool disposed;

    private (int Images, Language? Audio) CurrentVersion => (assets.ImageRevision, assets.AudioLanguage);

    public async Task LoadAsync(IEnumerable<AssetPreloadItem> items, bool deferred = false)
    {
        CancellationToken token;
        (int Images, Language? Audio) current;
        List<AssetPreloadItem>? pending = null;

        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            token = lifetime.Token;
            current = CurrentVersion;

            if (version != current)
            {
                version = current;
                completed.Clear();
                leases.Dispose();
                leases = new CleanupList();
            }

            foreach (AssetPreloadItem item in items)
            {
                if (!completed.Contains(item))
                {
                    (pending ??= []).Add(item);
                }
            }
        }

        if (pending is null)
        {
            return;
        }

        IDisposable batch;
        try
        {
            batch = deferred
                ? await preloader.PreloadDeferredAsync(pending, token)
                : await preloader.PreloadAsync(pending);
        }
        catch (OperationCanceledException) when (deferred && token.IsCancellationRequested)
        {
            return;
        }

        lock (gate)
        {
            if (!disposed && version == current && CurrentVersion == current)
            {
                leases.Add(batch);
                completed.UnionWith(pending);
                return;
            }
        }

        batch.Dispose();
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            completed.Clear();
        }

        lifetime.Cancel();
        lifetime.Dispose();
        leases.Dispose();
    }
}
