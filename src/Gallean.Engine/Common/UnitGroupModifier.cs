using System.Collections.Immutable;

namespace Gallean.Engine;

public sealed record UnitGroupModifier(
    UnitGroupModifierType Type,
    UnitModifierDefinitionId ModifierId,
    ImmutableArray<UnitModifierCondition> Conditions);
