using System.Runtime.InteropServices;

namespace Gallean.Client.Linux;

internal static partial class Api
{
    public const int M_MMAP_THRESHOLD = -3;

    [LibraryImport("libc")]
    public static partial int mallopt(int param, int value);
}
