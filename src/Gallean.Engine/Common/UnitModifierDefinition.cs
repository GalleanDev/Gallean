using System.Collections.Immutable;

namespace Gallean.Engine;

public sealed record UnitModifierDefinition(
    UnitModifierDefinitionId Id,
    GlobalTextId DescriptionTextId,
    UnitModifierEffects Effects,
    ImmutableArray<UnitModifierConditionalEffects> ConditionalEffects,
    ImmutableArray<UnitModifierDefinitionId> GroupModifierIds,
    ImmutableArray<UnitWorldModifier> WorldModifiers);
