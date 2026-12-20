using Avalonia.Input;

namespace Gallean.Client;

internal readonly record struct GamepadKeyEvent(Key Key, bool IsUp);
