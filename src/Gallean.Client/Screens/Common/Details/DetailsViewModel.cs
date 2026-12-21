namespace Gallean.Client;

internal sealed class DetailsViewModel(object content) : AbstractLiveBackgroundScreenViewModel
{
    public object Content { get; } = content;

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }
}
