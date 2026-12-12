namespace Gallean.Client.Tests;

public sealed class ScenarioEventPopupMessageViewModelTests
{
    [Test]
    public void ShortNarrationTest()
    {
        ScenarioEventPopupMessageViewModel message = new(new ScenarioEventPopupMessage([new ScenarioTextSpan("We shall no longer be bothered by these shadows. Their lair has been destroyed.", ScenarioTextSpanType.Text)], Emote: null, "", PortraitKey: null, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("We shall no longer be bothered by these shadows. Their lair has been destroyed.")) { ModId = null }));

        Assert.That(message.IsNarration, Is.True);
        Assert.That(message.IsShortNarration, Is.True);
    }

    [Test]
    public void LongNarrationTest()
    {
        ScenarioEventPopupMessageViewModel message = new(new ScenarioEventPopupMessage([new ScenarioTextSpan("This is the Dwarven frontline. It is too dangerous at this point to enter the area.", ScenarioTextSpanType.Text)], Emote: null, "", PortraitKey: null, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("This is the Dwarven frontline. It is too dangerous at this point to enter the area.")) { ModId = null }));

        Assert.That(message.IsNarration, Is.True);
        Assert.That(message.IsShortNarration, Is.False);
    }

    [Test]
    public void SpeakerNarrationTest()
    {
        ScenarioEventPopupMessageViewModel message = new(new ScenarioEventPopupMessage([new ScenarioTextSpan("The Eye!", ScenarioTextSpanType.Text)], Emote: null, "Advisor", PortraitKey: null, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("The Eye!")) { ModId = null }));

        Assert.That(message.IsNarration, Is.True);
        Assert.That(message.IsShortNarration, Is.True);
    }

    [Test]
    public void PortraitTest()
    {
        ScenarioEventPopupMessageViewModel message = new(new ScenarioEventPopupMessage([new ScenarioTextSpan("Well met.", ScenarioTextSpanType.Text)], Emote: null, "Scout", new AssetSpriteKey.UnitEventPortrait(new ScenarioEventPortraitId("speaker")) { ModId = null }, IsPortraitLeft: true, Voice: new AssetSoundKey.ScenarioEventVoice(new ScenarioId("test-scenario"), new ScenarioTextId("Well met.")) { ModId = null }));

        Assert.That(message.IsNarration, Is.False);
        Assert.That(message.IsShortNarration, Is.False);
    }
}
