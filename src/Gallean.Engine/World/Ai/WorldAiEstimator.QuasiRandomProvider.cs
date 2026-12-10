using Gallean.Common;

namespace Gallean.Engine;

internal sealed partial class WorldAiEstimator
{
    private sealed class QuasiRandomProvider : IRandomProvider
    {
        private const double GoldenRatio = 1.6180339887498949;

        private double value;

        public int Next()
        {
            return (int)(NextDouble() * int.MaxValue);
        }

        public int Next(int maxValue)
        {
            return (int)(NextDouble() * maxValue);
        }

        public int Next(int minValue, int maxValue)
        {
            return minValue + (int)(NextDouble() * (maxValue - minValue));
        }

        public double NextDouble()
        {
            value = (value + GoldenRatio) % 1.0;

            return value;
        }

        public void Shuffle<TItem>(TItem[] items)
        {
            Shuffle(items.AsSpan());
        }

        public void Shuffle<TItem>(Span<TItem> items)
        {
            for (int index = items.Length - 1; index > 0; index--)
            {
                int swapIndex = Next(index + 1);
                (items[index], items[swapIndex]) = (items[swapIndex], items[index]);
            }
        }
    }
}
