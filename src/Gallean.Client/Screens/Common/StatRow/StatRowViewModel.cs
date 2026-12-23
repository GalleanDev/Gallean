namespace Gallean.Client;

internal sealed record StatRowViewModel(
    IconMoniker? Icon,
    string Label,
    StatValueViewModel Value,
    StatValueViewModel? SecondaryValue,
    string? Note,
    AttackReachViewModel? Reach);
