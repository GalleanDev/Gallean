namespace Gallean.Client;

internal closed record UnitPermanentModifierEntryViewModel
{
    private const int Limit = 10;

    public static IReadOnlyList<UnitPermanentModifierEntryViewModel> CreateAll(IReadOnlyList<UnitPermanentModifierViewModel> modifiers)
    {
        if (modifiers.Count > Limit)
        {
            return [.. modifiers.Take(Limit - 1), new UnitPermanentModifierOverflowViewModel([.. modifiers.Skip(Limit - 1)])];
        }
        else
        {
            return [.. modifiers];
        }
    }
}
