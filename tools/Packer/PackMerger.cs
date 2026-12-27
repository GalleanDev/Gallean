using System.Diagnostics;

namespace Packer;

internal sealed class PackMerger(AssetPack first, AssetPack second, Action<PackMergerProgress> reportProgress)
{
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromSeconds(5);

    public PackMergerResult Merge(PackMergerOptions options)
    {
        if (!first.Manifest.Sparse && !second.Manifest.Sparse)
        {
            return new PackMergerResult.MultipleBasePacks();
        }

        (AssetPack lower, AssetPack upper) = GetLoadOrder();
        List<PackEntry> upperEntries = [.. PackEntry.EnumerateAll(upper)];
        HashSet<string> upperIds = [];

        foreach (PackEntry entry in upperEntries)
        {
            upperIds.Add(entry.Id);
        }

        List<(AssetPack Pack, PackEntry Entry)> entries = [];
        int overriddenCount = 0;

        foreach (PackEntry entry in PackEntry.EnumerateAll(lower))
        {
            if (upperIds.Contains(entry.Id))
            {
                overriddenCount++;
            }
            else
            {
                entries.Add((lower, entry));
            }
        }

        foreach (PackEntry entry in upperEntries)
        {
            entries.Add((upper, entry));
        }

        WritePack(options, entries);

        return new PackMergerResult.Merged(options.OutputPath, entries.Count, overriddenCount);
    }

    private (AssetPack Lower, AssetPack Upper) GetLoadOrder()
    {
        bool secondIsUpper;

        if (first.Manifest.Sparse == second.Manifest.Sparse)
        {
            secondIsUpper = first.Manifest.CreatedAt <= second.Manifest.CreatedAt;
        }
        else
        {
            secondIsUpper = second.Manifest.Sparse;
        }

        if (secondIsUpper)
        {
            return (first, second);
        }
        else
        {
            return (second, first);
        }
    }

    private DateTimeOffset GetLatestCreatedAt()
    {
        if (first.Manifest.CreatedAt > second.Manifest.CreatedAt)
        {
            return first.Manifest.CreatedAt;
        }
        else
        {
            return second.Manifest.CreatedAt;
        }
    }

    private void WritePack(PackMergerOptions options, List<(AssetPack Pack, PackEntry Entry)> entries)
    {
        bool sparse = first.Manifest.Sparse && second.Manifest.Sparse;

        using AssetPack.Writer writer = AssetPack.Writer.Create(options.OutputPath, sparse, GetLatestCreatedAt(), options.CreatedBy);
        Stopwatch progressTimer = Stopwatch.StartNew();
        int processed = 0;

        foreach ((AssetPack pack, PackEntry entry) in entries)
        {
            entry.CopyTo(pack, writer);

            processed++;

            if (progressTimer.Elapsed >= ProgressInterval)
            {
                progressTimer.Restart();
                reportProgress(new PackMergerProgress(processed, entries.Count));
            }
        }

        reportProgress(new PackMergerProgress(processed, entries.Count));

        writer.Complete();
    }
}
