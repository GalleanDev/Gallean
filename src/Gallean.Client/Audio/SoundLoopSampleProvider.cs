using NAudio.Wave;

namespace Gallean.Client;

internal sealed class SoundLoopSampleProvider(SoundDecoder.Pool pool, AssetSoundKey key) : ISampleProvider, IDisposable
{
    private SoundDecoder.Pool.Entry? entry;
    private bool disposed;

    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SoundDecoder.MixerSampleRate, SoundDecoder.MixerChannels);

    public int Read(Span<float> buffer)
    {
        if (disposed)
        {
            return 0;
        }

        try
        {
            if (entry is null)
            {
                entry = pool.Rent(key);
            }

            if (entry is null)
            {
                return 0;
            }

            int totalRead = 0;
            bool isStart = false;

            while (totalRead < buffer.Length)
            {
                int read = entry.Read(buffer[totalRead..]);

                if (read > 0)
                {
                    totalRead += read;
                    isStart = false;
                }
                else if (isStart)
                {
                    throw new InvalidDataException("Sound contains no samples.");
                }
                else
                {
                    entry.SeekToStart();
                    isStart = true;
                }
            }

            return totalRead;
        }
        catch (Exception ex)
        {
            if (entry is not null)
            {
                entry.Dispose();
                entry = null;
            }

            disposed = true;

            throw new SoundDecodeException(key, ex);
        }
    }

    public void Dispose()
    {
        if (entry is not null)
        {
            pool.Return(entry);
            entry = null;
        }

        disposed = true;
    }
}
