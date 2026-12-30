namespace Gallean.Client;

internal closed partial record WorldEventAction
{
    public sealed record TurnIncome(WorldResourceSet Resources) : Screen([], null);
}
