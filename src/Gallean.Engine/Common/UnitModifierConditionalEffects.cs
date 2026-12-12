using System.Collections.Immutable;

namespace Gallean.Engine;

public sealed record UnitModifierConditionalEffects(
    ImmutableArray<UnitModifierCondition> Conditions,
    UnitModifierEffects Effects,
    bool IsSecondaryAttack,
    bool IsWoundScaled);
