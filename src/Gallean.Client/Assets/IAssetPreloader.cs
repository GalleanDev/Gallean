namespace Gallean.Client;

internal interface IAssetPreloader
{
    Task<IDisposable> PreloadAsync(IEnumerable<AssetPreloadItem> items);

    Task<IDisposable> PreloadDeferredAsync(IEnumerable<AssetPreloadItem> items, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        return PreloadAsync(items);
    }
}
