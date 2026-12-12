namespace Gallean.Engine;

internal closed record SummonExperienceSource
{
    public sealed record Definition : SummonExperienceSource;

    public sealed record Summoner(int Percent, int MaxLevel) : SummonExperienceSource;
}
