using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class UnitStatModifierCalculatorTests
{
    [Test]
    public void ApplyStatTest()
    {
        ImmutableArray<UnitStatModifier> modifiers = [new UnitStatModifier(20, 0), new UnitStatModifier(0, 50)];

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
}
