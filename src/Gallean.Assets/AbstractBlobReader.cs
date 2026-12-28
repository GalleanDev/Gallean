namespace Gallean.Assets;

internal abstract class AbstractBlobReader : IDisposable
{
    public abstract long Length { get; }

    public abstract int Read(Span<byte> buffer, long offset);

    public abstract void Dispose();
}
