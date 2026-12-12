using System.Collections.Immutable;

namespace Gallean.Entities;

public static partial class Db
{
    public record GlobalsLeaderUpgradeLimit(
        ImmutableArray<Id> Modifiers,
        ImmutableArray<int> MinLevels
    );
}
