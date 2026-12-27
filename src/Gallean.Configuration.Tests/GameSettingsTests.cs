using Gallean.Engine.Contracts;

namespace Gallean.Configuration.Tests;

public sealed class GameSettingsTests
{
    [Test]
    public void DefaultTest()
    {
        Assert.That(GameSettings.Default, Is.EqualTo(GameSettings.Create(70, 70, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public void ClampSimpleTest()
    {
        Assert.That(
            GameSettings.Create(900, -3, false, 5, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true),
            Is.EqualTo(GameSettings.Create(100, 0, false, 50, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public void ClampRenderResolutionTest()
    {
        Assert.That(
            GameSettings.Create(40, 25, false, 400, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true),
            Is.EqualTo(GameSettings.Create(40, 25, false, 100, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public void ClampAutoSaveIntervalTest()
    {
        Assert.That(
            GameSettings.Create(40, 25, false, 100, -4, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true),
            Is.EqualTo(GameSettings.Create(40, 25, false, 100, 0, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public void ClampAutoSaveLimitTest()
    {
        Assert.That(
            GameSettings.Create(40, 25, false, 100, 5, 0, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true),
            Is.EqualTo(GameSettings.Create(40, 25, false, 100, 5, 1, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true)));
    }
}
