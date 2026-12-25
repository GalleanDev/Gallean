namespace Gallean.Client;

internal sealed record StatRowViewModel(
    IconMoniker? Icon,
    AssetIconKey? IconKey,
    string Label,
    StatValueViewModel Value,
    StatValueViewModel? SecondaryValue,
    string? Note,
    AttackReachViewModel? Reach);
