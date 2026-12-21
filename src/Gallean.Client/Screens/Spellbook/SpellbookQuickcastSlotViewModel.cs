namespace Gallean.Client;

internal sealed class SpellbookQuickcastSlotViewModel(
    int slot,
    SpellbookItemViewModel? spell,
    bool isPinned,
    bool isDropTarget) : IDropTarget
{
    public int Slot { get; } = slot;
    public string Hotkey { get; } = QuickcastHotkeyFormatter.Format(slot);
    public SpellbookItemViewModel? Spell { get; } = spell;
    public bool IsPinned { get; } = isPinned;
    public bool IsDropTarget { get; } = isDropTarget;

    public IDragTargetReference DropReference => new SpellbookQuickcastSlotReference(Slot);
}
