using Gallean.Engine;

namespace Gallean.Client;

internal sealed record UnitAttackViewModel(
    string Text,
    UnitAttackSourceViewModel Source,
    bool AttacksTwice,
    StatValueViewModel? Drain,
    StatValueViewModel? CriticalHit)
{
    public static UnitAttackViewModel Create(UnitAttackDefinition attack, bool attacksTwice, StatValueViewModel? drain)
    {
        return new UnitAttackViewModel(UnitAttackFormatter.FormatType(attack.Type), UnitAttackSourceViewModel.Create(attack.Source), attacksTwice, drain, CriticalHit: null);
    }
}
