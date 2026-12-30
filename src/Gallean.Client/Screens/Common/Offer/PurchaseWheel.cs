using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

/// <summary>
/// Shows purchase offers as <see cref="RadialMenu"/> options instead of a modal screen.
/// Owns the pending purchase screen while the wheel is open and disposes it on release.
/// </summary>
internal sealed class PurchaseWheel(RadialMenu menu)
{
    private AbstractGameScreenViewModel? pendingPurchase;

    public void Show(AbstractGameScreenViewModel purchase, IReadOnlyList<IOfferItem> items)
    {
        Release();

        List<RadialOption> options = new(items.Count);
        foreach (IOfferItem item in items)
        {
            options.Add(CreateOption(purchase, item));
        }

        if (options.Count == 0)
        {
            purchase.Dispose();
            menu.IsVisible = false;
            return;
        }

        pendingPurchase = purchase;
        menu.Open(options);
    }

    public void Release()
    {
        pendingPurchase?.Dispose();
        pendingPurchase = null;
    }

    private RadialOption CreateOption(AbstractGameScreenViewModel owner, IOfferItem item)
    {
        string? note = item.Status.UnavailableReason;
        if (item.Status.Price?.IsUnaffordable == true)
        {
            string funds = TextKey.For("Not enough resources").Translation;
            note = string.IsNullOrEmpty(note) ? funds : note + "\n" + funds;
        }

        AsyncRelayCommand command = new(
            async () =>
            {
                await item.PurchaseCommand.ExecuteAsync(null);
                if (ReferenceEquals(pendingPurchase, owner))
                {
                    Release();
                }
            },
            () => item.PurchaseCommand.CanExecute(null));

        return new RadialOption(
            IconMoniker.Stack,
            item.Name,
            command,
            Sprite: item.PortraitKey,
            Description: item.Description,
            Price: item.Status.Price,
            Note: note);
    }
}
