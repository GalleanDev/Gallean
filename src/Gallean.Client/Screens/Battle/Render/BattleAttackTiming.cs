namespace Gallean.Client;

internal static class BattleAttackTiming
{
    // Trigger times and clip lengths are truncated independently to TimeSpan ticks.
    // During hit stop the clock can stay exactly on a trigger for several draws.
    public static double GetProgress(TimeSpan elapsed, TimeSpan duration, AnimationRate rate)
    {
        double progress = elapsed / duration;
        int count = (int)Math.Round(duration.TotalSeconds * rate.FramesPerSecond);
        int next = (int)(progress * count) + 1;

        if (next < count && elapsed == rate.GetDuration(next) && duration == rate.GetDuration(count))
        {
            // Keep the intended boundary when multiplying by the layer's frame count.
            return Math.BitIncrement((double)next / count);
        }

        return progress;
    }
}
