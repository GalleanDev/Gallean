using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class UnitStatModifierCalculatorTests
{
    [Test]
    public void ApplyStatTest()
    {
        ImmutableArray<UnitStatModifier> modifiers = [new(20, 0, 0), new(0, 50, 0)];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 100, 0, 1000, UnitModifierStackingType.Chain), Is.EqualTo(180));
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 100, 0, 1000, UnitModifierStackingType.Sum), Is.EqualTo(170));
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 100, 0, 1000, UnitModifierStackingType.Max), Is.EqualTo(150));
        }
    }

    [Test]
    public void ApplyRateTest()
    {
        ImmutableArray<int> modifiers = [10, 15];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(UnitStatModifierCalculator.ApplyRate(modifiers, 5, UnitModifierStackingType.Chain), Is.EqualTo(30));
            Assert.That(UnitStatModifierCalculator.ApplyRate(modifiers, 5, UnitModifierStackingType.Sum), Is.EqualTo(30));
            Assert.That(UnitStatModifierCalculator.ApplyRate(modifiers, 5, UnitModifierStackingType.Max), Is.EqualTo(15));
        }
    }

    [Test]
    public void ApplyCompoundStatTest()
    {
        ImmutableArray<UnitStatModifier> modifiers = [new(10, 0, 0), new(0, 50, 0), new(0, 0, 20), new(0, 0, 20)];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 100, 0, 1000, UnitModifierStackingType.Chain), Is.EqualTo(237));
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 100, 0, 1000, UnitModifierStackingType.Sum), Is.EqualTo(230));
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 100, 0, 1000, UnitModifierStackingType.Max), Is.EqualTo(150));
        }
    }

    [Test]
    public void ApplyRepeatedCompoundStatTest()
    {
        ImmutableArray<UnitStatModifier> modifiers = [.. Enumerable.Repeat(new UnitStatModifier(0, 0, 10), 10)];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 25, 0, 1000, UnitModifierStackingType.Chain), Is.EqualTo(57));
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 25, 0, 1000, UnitModifierStackingType.Sum), Is.EqualTo(64));
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 25, 0, 1000, UnitModifierStackingType.Max), Is.EqualTo(27));
        }
    }

    [Test]
    public void ApplyCompoundStatCapTest()
    {
        ImmutableArray<UnitStatModifier> modifiers = [.. Enumerable.Repeat(new UnitStatModifier(0, 0, 100), 40)];

        Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 100, 0, 1000, UnitModifierStackingType.Sum), Is.EqualTo(1000));
    }

    [Test]
    public void ApplyFractionalPercentStatTest()
    {
        ImmutableArray<UnitStatModifier> modifiers = [new(0, 7.5m, 0), new(0, 2.5m, 0)];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 130, 0, 1000, UnitModifierStackingType.Chain), Is.EqualTo(142));
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 130, 0, 1000, UnitModifierStackingType.Sum), Is.EqualTo(143));
            Assert.That(UnitStatModifierCalculator.ApplyStat(modifiers, 130, 0, 1000, UnitModifierStackingType.Max), Is.EqualTo(139));
        }
    }
}
