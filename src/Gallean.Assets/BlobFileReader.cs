using Microsoft.Win32.SafeHandles;

namespace Gallean.Assets;

internal sealed class BlobFileReader(SafeFileHandle handle) : AbstractBlobReader
{
    public override long Length => RandomAccess.GetLength(handle);

    public override int Read(Span<byte> buffer, long offset)
    {
        return RandomAccess.Read(handle, buffer, offset);
    }

    public override void Dispose()
    {
        handle.Dispose();
    }
}
