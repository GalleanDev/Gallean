namespace Gallean.Client.Tests;

public sealed class DiagnosticsRecorderTests
{
    [Test]
    public void AlternatingRedrawsCountEveryRequestAndKeepDrawsSeparate()
    {
        Clock clock = new();
        DiagnosticsRecorder recorder = new(clock);
        recorder.Capture();

        TimeSpan tick = TimeSpan.FromSeconds(1.0 / 120);
        bool previous = false;

        for (int i = 0; i < 60; i++)
        {
            bool redraw = i % 2 == 0;
            recorder.AddFrame(tick, redraw, previous);
            previous = redraw;

            // Some invalidations are coalesced by the compositor.
            if (i % 4 == 0)
            {
                recorder.AddDraw(TimeSpan.FromMilliseconds(1));
            }
        }

        clock.Ticks = TimeSpan.TicksPerSecond / 2;
        DiagnosticsReport report = recorder.Capture();

        Assert.That(report.LoopFramesPerSecond, Is.EqualTo(120));
        Assert.That(report.RedrawRequestsPerSecond, Is.EqualTo(60));
        Assert.That(report.DrawsPerSecond, Is.EqualTo(30));
        Assert.That(report.Frame.Max, Is.EqualTo(TimeSpan.Zero));
        Assert.That(DiagnosticsPanel.FormatBadge(report).Text, Is.EqualTo("30 draws/s   60 requests/s"));

        clock.Ticks += TimeSpan.TicksPerSecond / 2;
        DiagnosticsReport idle = recorder.Capture();

        Assert.That(idle.RedrawRequestsPerSecond, Is.Zero);
        Assert.That(idle.DrawsPerSecond, Is.Zero);
        Assert.That(DiagnosticsPanel.FormatBadge(idle).Text, Is.EqualTo("IDLE"));
    }

    [TestCase(120)]
    [TestCase(240)]
    public void ContinuousRedrawsIncludeFirstRequestAndPreserveHighRefreshBudget(int rate)
    {
        Clock clock = new();
        DiagnosticsRecorder recorder = new(clock);
        recorder.Capture();

        TimeSpan tick = TimeSpan.FromSeconds(1.0 / rate);

        for (int i = 0; i < rate; i++)
        {
            recorder.AddFrame(tick, redrawRequested: true, previousRedrawRequested: i > 0);
            recorder.AddDraw(TimeSpan.FromMilliseconds(1));
        }

        clock.Ticks = TimeSpan.TicksPerSecond;
        DiagnosticsReport report = recorder.Capture();

        Assert.That(report.LoopFramesPerSecond, Is.EqualTo(rate));
        Assert.That(report.RedrawRequestsPerSecond, Is.EqualTo(rate));
        Assert.That(report.DrawsPerSecond, Is.EqualTo(rate));
        Assert.That(report.Frame.Average, Is.EqualTo(tick));
        Assert.That(report.Budget, Is.EqualTo(tick));

        DiagnosticsRecorder.Frame[] frames = new DiagnosticsRecorder.Frame[DiagnosticsRecorder.FrameCapacity];
        Assert.That(recorder.CopyFrames(frames), Is.EqualTo(rate));
        Assert.That(frames[0].Continuous, Is.False);
        Assert.That(frames[rate - 1].Continuous, Is.True);
    }

    private sealed class Clock : TimeProvider
    {
        public long Ticks { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Ticks;
    }
}
