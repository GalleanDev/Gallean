using Avalonia;

namespace Gallean.Client.MacOS;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        ClientApp
            .Configure(useDirectRendering: Environment.GetEnvironmentVariable("GALLEAN_DIRECT_RENDER") == "1")
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args);
    }
}
