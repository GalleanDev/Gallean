using Gallean.Common;
using Gallean.Engine.Contracts;

namespace Gallean.Configuration;

public sealed class CustomScenarioStore(string directory)
{
    private readonly SemaphoreSlim operationLock = new(1, 1);

    public async Task<IReadOnlyList<CustomScenarioFile>> EnumerateAsync(ModId? modId, CustomScenarioType type, CancellationToken cancellationToken = default)
    {
        using IDisposable operation = await BeginOperationAsync(cancellationToken);

        List<(CustomScenarioId Id, DateTime SavedAt)> entries = [.. EnumerateEntries(modId, type)];
        List<CustomScenarioFile> files = [];

        entries.Sort(CompareEntries);

        foreach ((CustomScenarioId Id, DateTime SavedAt) entry in entries)
        {
            files.Add(await ReadAsync(modId, entry.Id, type, cancellationToken));
        }

        return files;
    }

    public async Task SaveAsync(CustomScenarioFile file, CancellationToken cancellationToken = default)
    {
        using IDisposable operation = await BeginOperationAsync(cancellationToken);

        Directory.CreateDirectory(directory);

        using AtomicFileWriter writer = new(GetPath(file.ModId, file.Id, file.Type), FileOptions.Asynchronous, flushToDisk: true);

        await writer.Stream.WriteAsync(file.Data, cancellationToken);
        await writer.CommitAsync();
    }

    public async Task<CustomScenarioFile?> TryLoadAsync(ModId? modId, CustomScenarioId id, CancellationToken cancellationToken = default)
    {
        using IDisposable operation = await BeginOperationAsync(cancellationToken);

        foreach (CustomScenarioType type in Enum.GetValues<CustomScenarioType>())
        {
            if (File.Exists(GetPath(modId, id, type)))
            {
                return await ReadAsync(modId, id, type, cancellationToken);
            }
        }

        return null;
    }

    public async Task DeleteAsync(ModId? modId, CustomScenarioId id, CancellationToken cancellationToken = default)
    {
        using IDisposable operation = await BeginOperationAsync(cancellationToken);

        foreach (CustomScenarioType type in Enum.GetValues<CustomScenarioType>())
        {
            File.Delete(GetPath(modId, id, type));
        }
    }

    private static int CompareEntries((CustomScenarioId Id, DateTime SavedAt) left, (CustomScenarioId Id, DateTime SavedAt) right)
    {
        int rv;

        rv = left.SavedAt.CompareTo(right.SavedAt);
        if (rv != 0)
        {
            return rv;
        }

        rv = string.CompareOrdinal(left.Id.Value, right.Id.Value);
        if (rv != 0)
        {
            return rv;
        }

        return 0;
    }

    private static string GetFileExtension(CustomScenarioType type)
    {
        return type switch
        {
            CustomScenarioType.Scenario => ".sg",
            CustomScenarioType.Campaign => ".csg"
        };
    }

    private static string GetFileName(ModId? modId, CustomScenarioId id, CustomScenarioType type)
    {
        if (modId is not null)
        {
            return $"{id.Value}#{modId}{GetFileExtension(type)}";
        }
        else
        {
            return $"{id.Value}{GetFileExtension(type)}";
        }
    }

    private static string GetFilePattern(CustomScenarioType type)
    {
        return $"*{GetFileExtension(type)}";
    }

    private static (string Name, ModId? ModId) ParseModId(string name)
    {
        int index = name.LastIndexOf('#');

        if (index >= 0)
        {
            return (name[..index], new ModId(name[(index + 1)..]));
        }
        else
        {
            return (name, null);
        }
    }

    private async Task<IDisposable> BeginOperationAsync(CancellationToken cancellationToken)
    {
        await operationLock.WaitAsync(cancellationToken);

        return new ActionDisposable(() => operationLock.Release());
    }

    private IEnumerable<(CustomScenarioId Id, DateTime SavedAt)> EnumerateEntries(ModId? modId, CustomScenarioType type)
    {
        if (!Directory.Exists(directory))
        {
            yield break;
        }

        foreach (string path in Directory.EnumerateFiles(directory, GetFilePattern(type)))
        {
            (string name, ModId? fileModId) = ParseModId(Path.GetFileNameWithoutExtension(path));

            if (fileModId == modId && CustomScenarioId.TryParse(name) is { } id)
            {
                yield return (id, File.GetLastWriteTimeUtc(path));
            }
        }
    }

    private string GetPath(ModId? modId, CustomScenarioId id, CustomScenarioType type)
    {
        return Path.Combine(directory, GetFileName(modId, id, type));
    }

    private async Task<CustomScenarioFile> ReadAsync(
        ModId? modId,
        CustomScenarioId id,
        CustomScenarioType type,
        CancellationToken cancellationToken)
    {
        byte[] data = await File.ReadAllBytesAsync(GetPath(modId, id, type), cancellationToken);

        return new CustomScenarioFile(modId, id, type, data);
    }
}
