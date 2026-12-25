using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed partial class LeaderBlankslateViewModel(
    GameModel gameModel,
    GameViewModel gameViewModel,
    WorldFortificationId fortificationId,
    Action? onPurchased = null,
    Action? openHire = null)
{
    [RelayCommand]
    private void Hire()
    {
        if (openHire is not null)
        {
            openHire();
            return;
        }

        gameViewModel.OpenScreen(new LeaderPurchaseViewModel(gameModel, gameViewModel, fortificationId, onPurchased));
    }
}
