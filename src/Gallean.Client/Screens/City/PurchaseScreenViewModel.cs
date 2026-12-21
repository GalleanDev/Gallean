using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal abstract class PurchaseScreenViewModel(GameModel gameModel, GameViewModel gameViewModel)
    : AbstractGameScreenViewModel(gameModel, gameViewModel)
{
    private bool purchasing;

    protected override bool RefreshOnActivityChange => false;

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }

    protected override void OnSnapshotChanged(GameSnapshot current)
    {
        if (!purchasing)
        {
            RefreshView();
        }
    }

    protected abstract void RefreshView();

    protected async Task PurchaseAsync(IWorldCommand<Empty> command)
    {
        if (purchasing || IsBusy)
        {
            return;
        }

        bool purchased = false;
        purchasing = true;

        try
        {
            purchased = await TryDispatchWorldActionAsync(command);
        }
        finally
        {
            purchasing = false;

            // Successful purchases close the dialog. Only a failed attempt
            // needs to reconcile updates received during dispatch.
            if (!purchased && IsOpen)
            {
                RefreshView();
            }
        }

        if (purchased)
        {
            CloseSelf();
        }
    }
}
