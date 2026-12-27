namespace Gallean.Client.Tests;

public sealed class ClientTextIndexTests
{
    [Test]
    public void SettingsTest()
    {
        IReadOnlyList<string> settings = ClientTextIndex.All
            .Where(entry => entry.File == "Screens/Settings/SettingsScreenView.axaml")
            .Select(entry => entry.Text)
            .ToList();

        Assert.That(settings, Is.EquivalentTo([
            "Allow battles on the path",
            "Ctrl",
            "Hold",
            "to alternate",
            "Audio",
            "Autosave",
            "Battle",
            "Close",
            "Display",
            "F11",
            "Sound effects",
            "Game",
            "Highlight where the selected party can move.",
            "Interface",
            "Interface size",
            "Interval",
            "Language",
            "Limit",
            "Lock cursor to window",
            "Map",
            "Map grid",
            "Music",
            "Reach highlight",
            "Render resolution",
            "Settings",
            "Show a grid over the map.",
            "Sound and music",
            "Speed",
            "Voice-over",
            "When this option is off, you will not be allowed to make a path that leads to a battle. This can prevent you from reaching certain locations.",
            "Windowed mode"
        ]));
    }

    [Test]
    public void EntriesTest()
    {
        foreach (ClientTextEntry entry in ClientTextIndex.All)
        {
            Assert.That(entry.Text, Is.Not.Empty);
            Assert.That(entry.File, Is.Not.Empty);
            Assert.That(entry.Line, Is.GreaterThan(0));
        }
    }
}
