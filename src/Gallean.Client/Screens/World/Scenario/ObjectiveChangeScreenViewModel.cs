namespace Gallean.Client;

internal sealed class ObjectiveChangeScreenViewModel(string objective, ModId? modId) : AbstractLiveBackgroundScreenViewModel
{
    public string Objective { get; } = objective;

    public override TimeSpan RevealDuration => TimeSpan.FromMilliseconds(250);
    public override AssetSoundKey OpenSound => new AssetSoundKey.InterfaceOpen { ModId = modId };
    public override bool CanContinue => true;

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }
}
