namespace Packer;

internal sealed record MergeCommandOptions(string FirstPackPath, string SecondPackPath, string OutputPath);
