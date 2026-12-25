using System.Collections.Immutable;

namespace Gallean.Engine;

public sealed record UnitModifierDefinition(
    UnitModifierDefinitionId Id,
    GlobalTextId? NameTextId,
    GlobalTextId DescriptionTextId,
    UnitModifierEffects Effects,
    ImmutableArray<UnitModifierConditionalEffects> ConditionalEffects,
    ImmutableArray<UnitGroupModifier> GroupModifiers,
    ImmutableArray<UnitWorldModifier> WorldModifiers);
