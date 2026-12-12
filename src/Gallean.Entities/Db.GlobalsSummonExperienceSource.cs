namespace Gallean.Entities;

public static partial class Db
{
    public record GlobalsSummonExperienceSource(
        int SummonerPercent,
        int SummonerMaxLevel
    );
}
