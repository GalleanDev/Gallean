namespace Gallean.Client;

internal sealed record WorldTerrainRowViewModel(
    AssetSpriteKey.CityShield ShieldKey,
    string Name,
    int Percentage,
    bool IsViewPlayer)
{
    public string PercentageText => $"{Percentage}%";
}
