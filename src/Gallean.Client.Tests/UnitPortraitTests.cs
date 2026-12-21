using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.VisualTree;

namespace Gallean.Client.Tests;

[NonParallelizable]
public sealed class UnitPortraitTests
{
    [AvaloniaTest]
    public void WorldPlaceholderTest()
    {
        UnitPortrait placeholder = new();
        placeholder.Classes.Add("placeholder");
        UnitPortrait slot = new();
        Window window = new() { Content = new Panel { Children = { placeholder, slot } } };

        try
        {
            window.Show();
            Assert.That(placeholder.GetVisualDescendants().OfType<Border>().Any(b => b.Name == "PART_Frame"), Is.True);
            Assert.That(placeholder.GetVisualDescendants().OfType<AnimatedFill>(), Is.Empty);
            Assert.That(placeholder.GetVisualDescendants().OfType<ItemsControl>(), Is.Empty);
            Assert.That(slot.GetVisualDescendants().OfType<AnimatedFill>(), Is.Not.Empty);
            Assert.That(slot.GetVisualDescendants().OfType<ItemsControl>(), Is.Not.Empty);
        }
        finally
        {
            window.Close();
        }
    }
}
