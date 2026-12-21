using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Gallean.Client;

internal sealed partial class WorldQuickcastSlotViewModel(
    WorldScreenViewModel screen,
    int slot,
    WorldSpellDefinitionId spellId,
    SpellDetailsViewModel details,
    OfferStatusViewModel status,
    bool isSelected) : ObservableObject, IDetailsSource
{
    public int Slot { get; } = slot;
    public WorldSpellDefinitionId SpellId { get; } = spellId;
    public string Hotkey { get; } = QuickcastHotkeyFormatter.Format(slot);
    public SpellDetailsViewModel Details { get; } = details;
    public OfferStatusViewModel Status { get; } = status;

    [ObservableProperty]
    public partial bool IsSelected { get; set; } = isSelected;

    object? IDetailsSource.DetailsContent => Details;

    [RelayCommand(CanExecute = nameof(CanCast))]
    private async Task CastAsync()
    {
        await screen.CastQuickcastSpellAsync(SpellId);
    }

    private bool CanCast()
    {
        return Status.IsAvailable;
    }
}
