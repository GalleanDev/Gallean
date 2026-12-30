using Avalonia;

namespace Gallean.Client;

/// <summary>
/// O(1) registry for tab views that the gamepad controller queries each frame.
/// Views self-register on attach and unregister on detach.
/// </summary>
internal static class GamepadViewRegistry
{
    private static WeakReference<CityTabView>? _city;
    private static WeakReference<StackTabView>? _stack;
    private static WeakReference<SpellbookTabView>? _spellbook;

    internal static void Register(CityTabView view) => _city = new(view);
    internal static void Unregister(CityTabView view) { if (IsTarget(_city, view)) _city = null; }
    internal static CityTabView? GetActiveCityView() => TryGet(_city);

    internal static void Register(StackTabView view) => _stack = new(view);
    internal static void Unregister(StackTabView view) { if (IsTarget(_stack, view)) _stack = null; }
    internal static StackTabView? GetActiveStackView() => TryGet(_stack);

    internal static void Register(SpellbookTabView view) => _spellbook = new(view);
    internal static void Unregister(SpellbookTabView view) { if (IsTarget(_spellbook, view)) _spellbook = null; }
    internal static SpellbookTabView? GetActiveSpellbookView() => TryGet(_spellbook);

    private static bool IsTarget<T>(WeakReference<T>? weakRef, T view) where T : class
    {
        return weakRef is not null &&
               weakRef.TryGetTarget(out T? target) &&
               ReferenceEquals(target, view);
    }

    private static T? TryGet<T>(WeakReference<T>? weakRef) where T : Visual
    {
        if (weakRef is not null && weakRef.TryGetTarget(out T? view) && view is { IsEffectivelyVisible: true })
            return view;
        return null;
    }
}
