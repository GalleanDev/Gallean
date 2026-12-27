namespace Packer;

internal sealed class MergeCommandHandler(PackerOutput output)
{
    public int Run(MergeCommandOptions commandOptions)
    {
        IReadOnlyList<string> packPaths = [commandOptions.FirstPackPath, commandOptions.SecondPackPath];
        string outputPath = Path.GetFullPath(commandOptions.OutputPath);

        foreach (string packPath in packPaths)
        {
            if (!File.Exists(packPath))
            {
                output.WriteError($"Asset pack '{packPath}' was not found.");

                return 1;
            }

            if (string.Equals(Path.GetFullPath(packPath), outputPath, StringComparison.OrdinalIgnoreCase))
            {
                output.WriteError($"The output '{commandOptions.OutputPath}' is one of the packs to merge.");

                return 1;
            }
        }

        using AssetPack? first = TryReadPack(commandOptions.FirstPackPath);

        if (first is null)
        {
            return 1;
        }

        using AssetPack? second = TryReadPack(commandOptions.SecondPackPath);

        if (second is null)
        {
            return 1;
        }

        PackMergerOptions mergerOptions = new(commandOptions.OutputPath, PackerVersion.Get());

        try
        {
            PackMerger merger = new(first, second, output.ReportProgress);
            PackMergerResult result = merger.Merge(mergerOptions);

            return Report(result);
        }
        catch (Exception ex)
        {
            output.WriteError(ex.Message);

            return 1;
        }
    }

    private AssetPack? TryReadPack(string path)
    {
        try
        {
            return AssetPack.Read(path);
        }
        catch (Exception ex)
        {
            output.WriteError($"Asset pack '{path}' could not be read. {ex.Message}");

            return null;
        }
    }

    private int Report(PackMergerResult result)
    {
        return result switch
        {
            PackMergerResult.Merged merged => ReportMerged(merged),
            PackMergerResult.MultipleBasePacks => ReportMultipleBasePacks()
        };
    }

    private int ReportMerged(PackMergerResult.Merged result)
    {
        output.WriteLine($"Merged {result.EntryCount} entries, dropped {result.OverriddenCount} overridden entries: {result.OutputPath}.");

        return 0;
    }

    private int ReportMultipleBasePacks()
    {
        output.WriteError("Two base packs cannot be merged.");

        return 1;
    }
}
