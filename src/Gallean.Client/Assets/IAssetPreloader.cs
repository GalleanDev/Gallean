namespace Gallean.Client;

internal interface IAssetPreloader
{
    // Metadata-only and no-op loaders must not schedule background rendering.
    bool SupportsScenePreparation => false;

    Task<IDisposable> PreloadAsync(IEnumerable<AssetPreloadItem> items);

    Task<IDisposable> PreloadDeferredAsync(IEnumerable<AssetPreloadItem> items, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        return PreloadAsync(items);
    }
}
