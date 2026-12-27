namespace Gallean.Client;

internal sealed record BattleUnitCardViewModel(
    BattleUnitId UnitId,
    BattleSide Side,
    AssetSpriteKey.UnitPortrait IconKey,
    string Name,
    WorldRace Race,
    int Level,
    int Hitpoints,
    int MaxHitpoints,
    int? PreviewHitpoints,
    AnimationRange HitpointsAnimation,
    IReadOnlyList<UnitStatusViewModel> Statuses)
{
    public string LevelText => Tr("Lv. {0}", Level);
}
