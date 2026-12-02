using Gallean.Common;

namespace Gallean.Client;

internal sealed partial class WorldScreenSnapshotWorker
{
    private sealed class AssetLeases<TSource>(IAssetPreloader assetPreloader) : IDisposable
        where TSource : class
    {
        private IDisposable leases = new CleanupList();
        private TSource? source;

        public void Dispose()
        {
            leases.Dispose();
        }

        public async Task UpdateAsync(TSource? newSource, Func<TSource, AssetPreloadPlan> planFunc)
        {
            if (!ReferenceEquals(source, newSource))
            {
                IDisposable newLeases;

                if (newSource is not null)
                {
                    AssetPreloadPlan plan = planFunc(newSource);

                    newLeases = await assetPreloader.PreloadAsync([.. plan.InitialRequired, .. plan.InitialOptional]);
                }
                else
                {
                    newLeases = new CleanupList();
                }

                leases.Dispose();
                leases = newLeases;
                source = newSource;
            }
        }
    }
}
