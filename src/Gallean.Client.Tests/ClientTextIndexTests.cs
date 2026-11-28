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
            "Sound effects",
            "Game",
            "Highlight the selected party and where it can move.",
            "Interface",
            "Interface size",
            "Interval",
            "Language",
            "Limit",
            "Lock cursor to window",
            "Map",
            "Music",
            "Reach highlight",
            "Render resolution",
            "Settings",
            "Sound and music",
            "Speed",
            "Windowed mode (F11)"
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
