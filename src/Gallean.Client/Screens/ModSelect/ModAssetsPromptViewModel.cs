using Gallean.Engine;

namespace Gallean.Client;

internal sealed class ModAssetsPromptViewModel(ModInfo mod) : AbstractScreenViewModel
{
    public string Message => Tr("Your current asset pack does not include the assets of the mod {0}.", mod.Name);

    public Uri GetPackUri { get; } = new("https://gallean.org/go/7");

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }
}
