using Gallean.Common;

namespace Gallean.Engine;

internal static class HitCalculator
{
    private const int AccuracyMax = 100;
    private const int PercentMax = 100;

    public static decimal GetHitPercent(int accuracy)
    {
        if (accuracy < 0)
        {
            return 0;
        }

        if (accuracy >= AccuracyMax - 1)
        {
            return PercentMax;
        }

        // Integer division in IsHit accepts sums through 2 * accuracy + 1.
        // Count pairs of rolls in the smaller triangle of the distribution.
        int lastSum = 2 * accuracy + 1;
        int pairs = AccuracyMax * AccuracyMax;
        int hits = lastSum < AccuracyMax
            ? Triangle(lastSum + 1)
            : pairs - Triangle(2 * (AccuracyMax - 1) - lastSum);

        return (decimal)hits * PercentMax / pairs;

        static int Triangle(int n) => n * (n + 1) / 2;
    }

    private static bool IsHit(int accuracy, int first, int second)
    {
        return (first + second) / 2 <= accuracy;
    }

    public static bool RollHit(int accuracy, IRandomProvider random)
    {
        int roll1 = random.Next(AccuracyMax);
        int roll2 = random.Next(AccuracyMax);
        return IsHit(accuracy, roll1, roll2);
    }

    public static bool RollInfinite(UnitAttackStats attackStats, IRandomProvider random)
    {
        return attackStats.IsInfinite ||
               (attackStats.InfiniteChancePercent > 0 && random.Next(PercentMax) < attackStats.InfiniteChancePercent);
    }
}
