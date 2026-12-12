namespace Gallean.Client;

internal sealed class HotseatTurnScreenViewModel(
    GameModel gameModel,
    WorldPlayerId playerId,
    string lordName,
    string raceName,
    AssetSpriteKey.LordFace portraitKey) : AbstractScreenViewModel
{
    public TextSpans Title { get; } = TextSpans.FromText(lordName);
    public string RaceTitle { get; } = Tr("Lord of the {0}", raceName);
    public AssetSpriteKey.LordFace PortraitKey { get; } = portraitKey;

    public override AssetSoundKey OpenSound => new AssetSoundKey.InterfaceOpen { ModId = gameModel.ModId };
    public override bool CanContinue => true;

    protected override bool TryClose()
    {
        gameModel.SetViewPlayer(playerId);
        CloseSelf();

        return true;
    }
}
