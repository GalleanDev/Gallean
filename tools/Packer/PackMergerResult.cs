namespace Packer;

internal closed record PackMergerResult
{
    public sealed record Merged(string OutputPath, int EntryCount, int OverriddenCount) : PackMergerResult;

    public sealed record MultipleBasePacks : PackMergerResult;
}
