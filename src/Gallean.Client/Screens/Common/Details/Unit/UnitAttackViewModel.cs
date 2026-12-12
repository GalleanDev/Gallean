using Gallean.Engine;

namespace Gallean.Client;

internal sealed record UnitAttackViewModel(
    string Text,
    UnitAttackSourceViewModel Source,
    bool AttacksTwice,
    StatValueViewModel? Drain,
    StatValueViewModel? CriticalHit)
{
    public static UnitAttackViewModel Create(
        UnitAttackDefinition attack,
        bool attacksTwice,
        StatValueViewModel? drain,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        UnitAttackSourceViewModel source = UnitAttackSourceViewModel.Create(attack.Source, definitions, texts);

        return new UnitAttackViewModel(UnitAttackFormatter.FormatType(attack.Type), source, attacksTwice, drain, null);
    }
}
