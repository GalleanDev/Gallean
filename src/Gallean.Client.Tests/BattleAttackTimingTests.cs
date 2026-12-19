namespace Gallean.Client.Tests;

public sealed class BattleAttackTimingTests
{
    [TestCase(15)]
    [TestCase(18)]
    [TestCase(22.5)]
    [TestCase(36)]
    public void TriggerBoundaryTest(double framesPerSecond)
    {
        AnimationRate rate = new(framesPerSecond);
        const int frameCount = 19;
        TimeSpan duration = rate.GetDuration(frameCount);
        TimeSpan tick = TimeSpan.FromTicks(1);

        for (int frame = 1; frame < frameCount; frame++)
        {
            TimeSpan trigger = rate.GetDuration(frame);
            Assert.That(Index(trigger - tick), Is.EqualTo(frame - 1));
            Assert.That(Index(trigger), Is.EqualTo(frame));
            Assert.That(Index(trigger + tick), Is.EqualTo(frame));
        }

        int Index(TimeSpan elapsed) => (int)(BattleAttackTiming.GetProgress(elapsed, duration, rate) * frameCount);
    }
}
