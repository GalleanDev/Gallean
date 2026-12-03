namespace Gallean.Client;

internal sealed partial class DiagnosticsRecorder
{
    private sealed class TimingAccumulator
    {
        private TimeSpan last;
        private TimeSpan total;
        private TimeSpan max;
        private long count;

        public void Add(TimeSpan value)
        {
            last = value;
            total += value;
            count++;

            if (value > max)
            {
                max = value;
            }
        }

        public DiagnosticsReport.Timing Capture()
        {
            if (count > 0)
            {
                return new DiagnosticsReport.Timing(last, total / count, max);
            }
            else
            {
                return new DiagnosticsReport.Timing(last, TimeSpan.Zero, max);
            }
        }

        public void Reset()
        {
            total = TimeSpan.Zero;
            max = TimeSpan.Zero;
            count = 0;
        }
    }
}
