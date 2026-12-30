using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using NUnit.Framework;

namespace Gallean.Client.Tests;

public sealed class GamepadActionsTests
{
    [AvaloniaTest]
    [TestCase(Key.Enter, "control", true, true, true, false, 1)]
    [TestCase(Key.Escape, "control", true, true, true, false, 1)]
    [TestCase(Key.Enter, "button", true, true, true, false, 0)]
    [TestCase(Key.Escape, "button", true, true, true, false, 0)]
    [TestCase(Key.Enter, "combo", true, true, true, true, 0)]
    [TestCase(Key.Enter, "combo", true, true, true, false, 1)]
    [TestCase(Key.Escape, "combo", true, true, true, true, 1)]
    [TestCase(Key.Enter, "control", false, true, true, false, 0)]
    [TestCase(Key.Enter, "control", true, false, true, false, 0)]
    [TestCase(Key.Enter, "control", true, true, false, false, 0)]
    public void ConfirmAndCancel_RespectInputOwnerAndCommandAvailability(
        Key key, string source, bool gamepad, bool topmost, bool enabled, bool excludeComboBox, int expected)
    {
        Control target = source switch { "button" => new Button(), "combo" => new ComboBox(), _ => new Control() };
        StackPanel view = new() { Children = { target } };
        view.SetValue(ScreenPanel.IsTopmostProperty, topmost);
        int confirms = 0, cancels = 0;
        RelayCommand confirm = new(() => confirms++, () => enabled);
        RelayCommand cancel = new(() => cancels++, () => enabled);
        GamepadActions.Attach(view, () => confirm, () => cancel, excludeComboBox);
        KeyEventArgs args = new()
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = target,
            Key = key,
            KeyDeviceType = gamepad ? KeyDeviceType.Gamepad : KeyDeviceType.Keyboard
        };
        target.RaiseEvent(args);
        Assert.Multiple(() =>
        {
            Assert.That(confirms, Is.EqualTo(key == Key.Enter ? expected : 0));
            Assert.That(cancels, Is.EqualTo(key == Key.Escape ? expected : 0));
            // Ignored events may still be handled by Button or ComboBox themselves.
            if (expected == 1) Assert.That(args.Handled, Is.True);
        });
    }
}
