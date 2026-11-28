namespace Gallean.Client.Linux;

internal static class PlatformMmapThreshold
{
    private const int ThresholdBytes = 128 * 1024;

    public static void Install()
    {
        _ = Api.mallopt(Api.M_MMAP_THRESHOLD, ThresholdBytes);
    }
}
