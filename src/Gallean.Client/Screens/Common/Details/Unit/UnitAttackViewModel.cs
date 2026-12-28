using Gallean.Engine;

namespace Gallean.Client;

internal sealed record UnitAttackViewModel(
    string Text,
    UnitAttackSourceViewModel Source,
    UnitAttackAmountViewModel? Amount,
    bool AttacksTwice,
    StatValueViewModel? Drain,
    StatValueViewModel? CriticalHit)
{
    public static UnitAttackViewModel Create(
        UnitAttackDefinition attack,
        bool attacksTwice,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        UnitAttackSourceViewModel source = UnitAttackSourceViewModel.Create(attack.Source, definitions, texts);

        return new UnitAttackViewModel(UnitAttackFormatter.FormatType(attack.Type), source, CreateAmount(attack), attacksTwice, null, null);
    }

    private static UnitAttackAmountViewModel? CreateAmount(UnitAttackDefinition attack)
    {
        if (attack.Heal > 0)
        {
            return new UnitAttackAmountViewModel(new StatValueViewModel(TextSpans.FromText(attack.Heal.ToString()), 0), false, null);
        }
        else if (attack.Damage > 0)
        {
            return new UnitAttackAmountViewModel(new StatValueViewModel(TextSpans.FromText(attack.Damage.ToString()), 0), false, null);
        }
        else
        {
            return null;
        }
    }
}
