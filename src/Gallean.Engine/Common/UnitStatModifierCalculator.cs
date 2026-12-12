using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitStatModifierCalculator
{
    public static int ApplyStat(ImmutableArray<UnitStatModifier> modifiers, int value, int min, int max, UnitModifierStackingType type)
    {
        return type switch
        {
            UnitModifierStackingType.Chain => ApplyChain(modifiers, value, min, max),
            UnitModifierStackingType.Sum => ApplySum(modifiers, value, min, max),
            UnitModifierStackingType.Max => ApplyMax(modifiers, value, min, max)
        };
    }

    public static int ApplyRate(ImmutableArray<int> modifiers, int rate, UnitModifierStackingType type)
    {
        int result = rate;

        foreach (int modifier in modifiers)
        {
            result = type switch
            {
                UnitModifierStackingType.Chain => result + modifier,
                UnitModifierStackingType.Sum => result + modifier,
                UnitModifierStackingType.Max => Math.Max(result, modifier)
            };
        }

        return result;
    }

    private static int ApplyChain(ImmutableArray<UnitStatModifier> modifiers, int value, int min, int max)
    {
        int result = value;

        foreach (UnitStatModifier modifier in modifiers)
        {
            result = ApplyModifier(modifier, result, min, max);
        }

        return result;
    }

    private static int ApplySum(ImmutableArray<UnitStatModifier> modifiers, int value, int min, int max)
    {
        int flat = 0;
        decimal percent = 0;
        decimal factor = 1;

        foreach (UnitStatModifier modifier in modifiers)
        {
            flat += modifier.Flat;
            percent += modifier.Percent;
            factor = factor * (100 + modifier.CompoundPercent) / 100;
        }

        decimal result = (value + flat + (int)(value * percent / 100)) * factor;

        return (int)Math.Clamp(result, min, max);
    }

    private static int ApplyMax(ImmutableArray<UnitStatModifier> modifiers, int value, int min, int max)
    {
        int result = value;

        foreach (UnitStatModifier modifier in modifiers)
        {
            result = Math.Max(result, ApplyModifier(modifier, value, min, max));
        }

        return result;
    }

    private static int ApplyModifier(UnitStatModifier modifier, int value, int min, int max)
    {
        int result = value + modifier.Flat + (int)(value * modifier.Percent / 100);

        return Math.Clamp(result * (100 + modifier.CompoundPercent) / 100, min, max);
    }
}
