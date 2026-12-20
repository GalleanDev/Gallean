using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace Gallean.Client;

/// <summary>
/// Shared helpers for focusing and locating unit grid slots across tab views.
/// Extracted from CityTabView and StackTabView to eliminate duplication.
/// </summary>
internal static class UnitGridHelper
{
    internal static void RefocusSlot(Visual root, UnitGridSlotReference slotReference)
    {
        foreach (Button button in root.GetVisualDescendants().OfType<Button>())
        {
            if (button.DataContext is UnitGridSlotViewModel slot &&
                slot.Reference == slotReference &&
                button.IsEffectivelyVisible &&
                button.IsEffectivelyEnabled)
            {
                button.Focus();
                return;
            }
        }
    }

    internal static UnitGridSlotReference? FindSlotReference(object? source)
    {
        for (Visual? current = source as Visual; current is not null; current = current.GetVisualParent())
        {
            if (current is Button { DataContext: UnitGridSlotViewModel slot })
                return slot.Reference;
        }
        return null;
    }
}
