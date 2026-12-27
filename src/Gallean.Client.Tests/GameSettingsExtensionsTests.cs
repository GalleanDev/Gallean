using Gallean.Configuration;

namespace Gallean.Client.Tests;

public sealed class GameSettingsExtensionsTests
{
    [Test]
    public void VolumeRatioTest()
    {
        GameSettings settings = GameSettings.Create(0, 25, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true);

        Assert.That(settings.SoundVolumeRatio, Is.Zero);
        Assert.That(settings.MusicVolumeRatio, Is.EqualTo(0.25f));
    }

    [Test]
    public void FullVolumeRatioTest()
    {
        GameSettings settings = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true);

        Assert.That(settings.SoundVolumeRatio, Is.EqualTo(1.0f));
        Assert.That(settings.MusicVolumeRatio, Is.EqualTo(1.0f));
    }

    [Test]
    public void RenderResolutionRatioTest()
    {
        GameSettings settings = GameSettings.Create(100, 100, false, 50, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true);

        Assert.That(settings.RenderResolutionRatio, Is.EqualTo(0.5f));
    }

    [Test]
    public void FullRenderResolutionRatioTest()
    {
        Assert.That(GameSettings.Default.RenderResolutionRatio, Is.EqualTo(1.0f));
    }

    [Test]
    public void BattleSpeedFactorTest()
    {
        GameSettings normal = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true);
        GameSettings fast = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Fast, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true);
        GameSettings veryFast = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.VeryFast, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true);

        Assert.That(normal.BattleSpeedFactor, Is.EqualTo(1.2));
        Assert.That(fast.BattleSpeedFactor, Is.EqualTo(1.5));
        Assert.That(veryFast.BattleSpeedFactor, Is.EqualTo(2.4));
    }

    [Test]
    public void MovementSpeedFactorTest()
    {
        GameSettings normal = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true);
        GameSettings fast = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Fast, Language.English, null, BattlePosition.Left, true, true, false, true);
        GameSettings veryFast = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.VeryFast, Language.English, null, BattlePosition.Left, true, true, false, true);

        Assert.That(normal.MovementSpeedFactor, Is.EqualTo(1.0));
        Assert.That(fast.MovementSpeedFactor, Is.EqualTo(1.3));
        Assert.That(veryFast.MovementSpeedFactor, Is.EqualTo(2.0));
    }

    [Test]
    public void UiSizeFactorTest()
    {
        GameSettings settings = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Large, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true);

        Assert.That(settings.UiSizeFactor, Is.EqualTo(1.2));
    }

    [Test]
    public void AudioLanguageTest()
    {
        GameSettings settings = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, Language.Russian, BattlePosition.Left, true, true, false, true);

        Assert.That(settings.EffectiveInterfaceLanguage, Is.EqualTo(Language.English));
        Assert.That(settings.EffectiveAudioLanguage, Is.EqualTo(Language.Russian));
    }

    [Test]
    public void DefaultAudioLanguageTest()
    {
        GameSettings settings = GameSettings.Create(100, 100, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.Polish, null, BattlePosition.Left, true, true, false, true);

        Assert.That(settings.EffectiveInterfaceLanguage, Is.EqualTo(Language.Polish));
        Assert.That(settings.EffectiveAudioLanguage, Is.EqualTo(Language.Polish));
    }
}
