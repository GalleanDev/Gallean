using Gallean.Common;

namespace Gallean.Engine;

internal sealed class MinRandomProvider : IRandomProvider
{
    public int Next()
    {
        return 0;
    }

    public int Next(int maxValue)
    {
        return 0;
    }

    public int Next(int minValue, int maxValue)
    {
        return minValue;
    }

    public double NextDouble()
    {
        return 0.0;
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
