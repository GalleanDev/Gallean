using System.Collections.Immutable;

namespace Gallean.Engine;

internal sealed record LeaderUpgradeLimit(ImmutableArray<UnitModifierDefinitionId> ModifierIds, ImmutableArray<int> MinLevels);
