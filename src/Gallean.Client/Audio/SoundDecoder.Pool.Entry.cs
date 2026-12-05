namespace Gallean.Client;

internal static partial class SoundDecoder
{
    public sealed partial class Pool
    {
        public sealed class Entry(AssetSoundKey key, Stream stream, VorbisSampleProvider decoder, TimeSpan startTime) : IDisposable
        {
            public AssetSoundKey Key => key;

            public int Read(Span<float> buffer)
            {
                return decoder.Read(buffer);
            }

            public void SeekToStart()
            {
                decoder.Seek(startTime);
            }

            public void Dispose()
            {
                decoder.Dispose();
                stream.Dispose();
            }
        }
    }
}
