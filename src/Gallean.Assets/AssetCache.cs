using System.Diagnostics;

namespace Gallean.Assets;

public sealed partial class AssetCache<TContent>(
    long sizeLimit,
    AssetCache<TContent>.LoadFunc loadFunc,
    AssetCache<TContent>.MeasureFunc measureFunc,
    AssetCache<TContent>.DisposeFunc disposeFunc)
    : IDisposable
    where TContent : class
{
    internal sealed class Entry
    {
        public required AssetKey Key { get; init; }
        public required TContent? Content { get; init; }
        public required long Size { get; init; }
        public int ReferenceCount { get; set; }

#if DEBUG
        ~Entry()
        {
            Debug.Assert(ReferenceCount == 0, $"Asset '{Key.CanonicalId}' has {ReferenceCount} outstanding leases.");
        }
#endif
    }

    public delegate TContent? LoadFunc(AssetKey key);

    public delegate long MeasureFunc(TContent content);

    public delegate void DisposeFunc(TContent content);

    private readonly Dictionary<AssetKey, LinkedListNode<Entry>> entries = [];
    private readonly Lease.Pool leasePool = new();
    private readonly Lock locker = new();
    private readonly LinkedList<Entry> evictable = [];
    private long size;
    private long generation;
    private bool disposed;

    public int Count
    {
        get
        {
            lock (locker)
            {
                return entries.Count;
            }
        }
    }

    public void Clear()
    {
        lock (locker)
        {
            foreach (Entry entry in evictable)
            {
                DisposeContent(entry);
            }

            generation++;
            entries.Clear();
            evictable.Clear();
            size = 0;
        }
    }

    public void Dispose()
    {
        lock (locker)
        {
            disposed = true;
        }

        Clear();
    }

    public Lease? Acquire(AssetKey key)
    {
        while (true)
        {
            long startGeneration;

            lock (locker)
            {
                if (disposed)
                {
                    return null;
                }

                if (entries.TryGetValue(key, out LinkedListNode<Entry>? hit))
                {
                    return Pin(hit);
                }

                startGeneration = generation;
            }

            TContent? content = loadFunc(key);

            lock (locker)
            {
                if (!disposed && generation == startGeneration)
                {
                    return AddOrPin(key, content);
                }

                // Clear can change the pixel scale while a decoder is running.
                // Discard the old result and retry against the current cache.
                if (content is not null)
                {
                    disposeFunc(content);
                }
            }
        }
    }

    private Lease? AddOrPin(AssetKey key, TContent? content)
    {
        if (entries.TryGetValue(key, out LinkedListNode<Entry>? raced))
        {
            if (content is not null)
            {
                disposeFunc(content);
            }

            return Pin(raced);
        }

        long entrySize = 0;

        if (content is not null)
        {
            entrySize = measureFunc(content);
        }

        Entry entry = new() { Key = key, Content = content, Size = entrySize };
        LinkedListNode<Entry> node = new(entry);
        entries[key] = node;
        size += entrySize;

        Lease? pinned = Pin(node);
        Evict();

        return pinned;
    }

    private void Release(LinkedListNode<Entry> node, Lease lease)
    {
        lock (locker)
        {
            Entry entry = node.Value;

            entry.ReferenceCount--;

            Debug.Assert(entry.ReferenceCount >= 0);

            if (entry.ReferenceCount == 0)
            {
                LinkedListNode<Entry>? current = entries.GetValueOrDefault(entry.Key);

                if (ReferenceEquals(current, node))
                {
                    evictable.AddFirst(node);
                    Evict();
                }
                else
                {
                    DisposeContent(entry);
                }
            }

            leasePool.Return(lease);
        }
    }

    private Lease? Pin(LinkedListNode<Entry> node)
    {
        Entry entry = node.Value;

        if (entry.Content is null)
        {
            return null;
        }

        if (ReferenceEquals(node.List, evictable))
        {
            evictable.Remove(node);
        }

        entry.ReferenceCount++;

        return leasePool.Rent(this, node, entry.Content);
    }

    private void Evict()
    {
        while (size > sizeLimit && evictable.Last is not null)
        {
            Entry entry = evictable.Last.Value;

            evictable.RemoveLast();
            entries.Remove(entry.Key);
            size -= entry.Size;
            DisposeContent(entry);
        }
    }

    private void DisposeContent(Entry entry)
    {
        if (entry.Content is not null)
        {
            disposeFunc(entry.Content);
        }
    }
}
