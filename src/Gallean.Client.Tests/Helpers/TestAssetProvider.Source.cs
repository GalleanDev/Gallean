namespace Gallean.Client.Tests;

internal sealed partial class TestAssetProvider
{
    public sealed record Source<TContent>(Func<AssetKey, TContent?> Resolve, long CacheSizeLimit);
}
