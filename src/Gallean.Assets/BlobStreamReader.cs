namespace Gallean.Assets;

internal sealed class BlobStreamReader(Stream stream) : AbstractBlobReader
{
    private readonly Lock locker = new();

    public override long Length => stream.Length;

    public override int Read(Span<byte> buffer, long offset)
    {
        lock (locker)
        {
            stream.Position = offset;

            return stream.Read(buffer);
        }
    }

    public override void Dispose()
    {
        stream.Dispose();
    }
}
