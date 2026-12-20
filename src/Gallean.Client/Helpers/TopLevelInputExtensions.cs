using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Gallean.Client;

/// <summary>
/// Extension methods that subscribe to top-level key events from a UserControl.
/// Replaces the repeated 4-line boilerplate across BattleScreenView, ManagementScreenView,
/// SpellbookTabView, and StackTabView.
/// </summary>
internal static class TopLevelInputExtensions
{
    internal static IDisposable? SubscribeKeyDown(this UserControl view, EventHandler<KeyEventArgs> handler)
        => TopLevel.GetTopLevel(view)?.AddDisposableHandler(InputElement.KeyDownEvent, handler, RoutingStrategies.Tunnel);

    internal static IDisposable? SubscribeKeyUp(this UserControl view, EventHandler<KeyEventArgs> handler)
        => TopLevel.GetTopLevel(view)?.AddDisposableHandler(InputElement.KeyUpEvent, handler, RoutingStrategies.Tunnel);
}
