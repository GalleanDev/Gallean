using Gallean.Engine;

namespace Gallean.Client;

internal static class UnitWardFormatter
{
    public static string FormatName(UnitWard ward, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        return ward switch
        {
            UnitAttackClassWard classWard => UnitAttackFormatter.FormatType(classWard.AttackType),
            UnitAttackSourceWard sourceWard => UnitAttackFormatter.FormatSource(sourceWard.Source, definitions, texts)
        };
    }
}
