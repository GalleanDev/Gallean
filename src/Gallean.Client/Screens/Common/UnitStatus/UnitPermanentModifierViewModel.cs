namespace Gallean.Client;

internal sealed record UnitPermanentModifierViewModel(
    IconMoniker Icon,
    AssetIconKey? IconKey,
    string Name,
    string? Description,
    string Source,
    string? Effects,
    int Count)
{
    public string CountText => $"×{Count}";
}
