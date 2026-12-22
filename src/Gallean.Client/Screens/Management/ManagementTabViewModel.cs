namespace Gallean.Client;

internal abstract class ManagementTabViewModel(GameModel gameModel, GameViewModel gameViewModel)
    : AbstractGameScreenViewModel(gameModel, gameViewModel)
{
    public abstract string TabHeader { get; }
    public virtual AssetSpriteKey.SiteImage? SiteImageKey => null;
    public virtual ResourceSetProjection ResourceProjection => ResourceSetProjection.All;
    public virtual bool HasPlayerResources => true;
    public virtual bool FillsWindow => false;
    public virtual bool HasOwnFrame => false;
    public virtual bool HasSidebar => false;
    public virtual bool HasNavGutter => false;

    public virtual bool TryCancel()
    {
        return false;
    }
}
