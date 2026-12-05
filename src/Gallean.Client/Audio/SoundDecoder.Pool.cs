namespace Gallean.Client;

internal static partial class SoundDecoder
{
    public sealed partial class Pool(IAssetProvider assets, int sizeLimit)
    {
        private readonly Lock locker = new();
        private readonly List<Entry> entries = [];

        public Entry? Rent(AssetSoundKey key)
        {
            Entry? entry = RemoveEntry(key);

            if (entry is null)
            {
                entry = OpenEntry(key);
            }

            if (entry is null)
            {
                return null;
            }

            try
            {
                entry.SeekToStart();
            }
            catch
            {
                entry.Dispose();
                throw;
            }

            return entry;
        }

        public void Return(Entry entry)
        {
            lock (locker)
            {
                entries.Add(entry);
                Evict();
            }
        }

        private Entry? RemoveEntry(AssetSoundKey key)
        {
            lock (locker)
            {
                for (int index = entries.Count - 1; index >= 0; index--)
                {
                    Entry entry = entries[index];

                    if (entry.Key == key)
                    {
                        entries.RemoveAt(index);

                        return entry;
                    }
                }

                return null;
            }
        }

        private Entry? OpenEntry(AssetSoundKey key)
        {
            AssetStream? data = assets.GetOptionalStream(key);
            AssetSoundMetadata? metadata = assets.GetOptionalSoundMetadata(key);

            if (data is null)
            {
                return null;
            }

            Stream stream = data.Open();

            try
            {
                VorbisSampleProvider decoder = OpenSamples(stream);
                TimeSpan startTime = TimeSpan.Zero;

                if (metadata is not null && metadata.Value.StartTime is { } time)
                {
                    startTime = time;
                }

                return new Entry(key, stream, decoder, startTime);
            }
            catch
            {
                stream.Dispose();
                throw;
            }
        }

        private void Evict()
        {
            while (entries.Count > sizeLimit)
            {
                Entry entry = entries[0];

                entries.RemoveAt(0);
                entry.Dispose();
            }
        }
    }
}
