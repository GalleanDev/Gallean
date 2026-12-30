using Gallean.Engine.Contracts;
using Gallean.Tests.Common;

namespace Gallean.Configuration.Tests;

public sealed class GameSettingsStoreTests
{
    [Test]
    public async Task SaveReplaceTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameSettingsStore store = new(sb.GetPath("config"));

        store.Save(GameSettings.Create(40, 25, false, 100, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true, cycleAllStacks: true));
        store.Save(GameSettings.Create(70, 0, false, 100, 0, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true, cycleAllStacks: true));

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(70, 0, false, 100, 0, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, null, BattlePosition.Left, true, true, false, true, cycleAllStacks: true)));
        Assert.That(sb.GetTree(), Is.EquivalentTo(["config/", "config/settings.json"]));
    }

    [Test]
    public void SaveFormatTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameSettingsStore store = new(sb.RootPath);

        store.Save(GameSettings.Create(40, 25, false, 50, 10, 20, BattleSpeed.Fast, UiSize.Large, true, MovementSpeed.Fast, Language.English, Language.German, BattlePosition.Left, true, true, false, true));

        Assert.That(
            sb.ReadTextFile("settings.json").ReplaceLineEndings("\n"),
            Is.EqualTo(
                "{\n  \"formatVersion\": 6,\n  \"windowed\": false,\n  \"battleSpeed\": \"Fast\",\n  \"uiSize\": \"Large\",\n  \"lockCursor\": true,\n  \"movementSpeed\": \"Fast\",\n  \"language\": \"English\",\n  \"battlePosition\": \"Left\",\n  \"audioLanguage\": \"German\",\n  \"reachHighlight\": true,\n  \"allowPathBattles\": true,\n  \"mapGrid\": false,\n  \"voiceOver\": true,\n  \"confirmEndTurn\": true,\n  \"nintendoGamepadLayout\": false,\n  \"cycleAllStacks\": false,\n  \"cursorSpeedPercent\": 100,\n  \"soundVolume2\": 40,\n  \"musicVolume2\": 25,\n  \"renderResolution\": 50,\n  \"autoSaveInterval\": 10,\n  \"autoSaveLimit\": 20\n}"));
    }

    [Test]
    public async Task LoadMissingTest()
    {
        using Sandbox sb = Sandbox.Create();

        GameSettingsStore store = new(sb.GetPath("config"));

        Assert.That(await store.TryLoadAsync(), Is.Null);
    }

    [Test]
    public void LoadUnreadableTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile("settings.json", "not json");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(
            async () => await store.TryLoadAsync(),
            Throws.TypeOf<GameSettingsInvalidException>().With.Message.EqualTo(
                $"Unable to load the settings from '{sb.GetPath("settings.json")}': " +
                "'not json' is an invalid JSON literal. Expected the literal 'null'. " +
                "LineNumber: 0 | BytePositionInLine: 1."));
    }

    [Test]
    public void LoadEmptyTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile("settings.json", string.Empty);

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(
            async () => await store.TryLoadAsync(),
            Throws.TypeOf<GameSettingsInvalidException>().With.Message.EqualTo(
                $"Unable to load the settings from '{sb.GetPath("settings.json")}': " +
                "The input does not contain any JSON tokens. " +
                "Expected the input to start with a valid JSON token, when isFinalBlock is true. " +
                "LineNumber: 0 | BytePositionInLine: 0."));
    }

    [Test]
    public void LoadUnversionedTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile("settings.json", "{\"soundVolume2\": 40, \"musicVolume2\": 25}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(
            async () => await store.TryLoadAsync(),
            Throws.TypeOf<GameSettingsInvalidException>().With.Message.EqualTo(
                $"Unable to load the settings from '{sb.GetPath("settings.json")}': " +
                "The file does not start with a format version."));
    }

    [Test]
    public void LoadFutureFormatTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 7, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": false, \"renderResolution\": 100, \"autoSaveInterval\": 5}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(
            async () => await store.TryLoadAsync(),
            Throws.TypeOf<GameSettingsUnsupportedFormatException>().With.Message.EqualTo(
                $"Unable to load the settings from '{sb.GetPath("settings.json")}': " +
                "Unsupported settings format '7'."));
    }

    [Test]
    public void LoadPreviousFormatTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 5, \"soundVolume\": 40, \"musicVolume\": 25, \"windowed\": true, \"renderResolution\": 100}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(
            async () => await store.TryLoadAsync(),
            Throws.TypeOf<GameSettingsUnsupportedFormatException>().With.Message.EqualTo(
                $"Unable to load the settings from '{sb.GetPath("settings.json")}': " +
                "Unsupported settings format '5'."));
    }

    [Test]
    public async Task LoadOutOfRangeTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 900, \"musicVolume2\": -3, \"windowed\": true, \"renderResolution\": 0, \"autoSaveInterval\": -2}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(100, 0, true, 50, 0, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public void LoadLockedTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile("settings.json", "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": false, \"renderResolution\": 100, \"autoSaveInterval\": 5}");

        GameSettingsStore store = new(sb.RootPath);

        using FileStream lockingStream = new(
            sb.GetPath("settings.json"),
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None);

        Assert.That(
            async () => await store.TryLoadAsync(),
            Throws.TypeOf<IOException>().With.Message.EqualTo(
                $"The process cannot access the file '{sb.GetPath("settings.json")}' " +
                "because it is being used by another process."));
    }

    [Test]
    public async Task LoadMissingPropertyTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile("settings.json", "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 5, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public async Task LoadUnknownPropertyTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"theme\": \"dark\", \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"keys\": {\"endTurn\": \"Enter\"}}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public void LoadMissingRequiredPropertyTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile("settings.json", "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"autoSaveInterval\": 3}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(
            async () => await store.TryLoadAsync(),
            Throws.TypeOf<GameSettingsInvalidException>().With.Message.EqualTo(
                $"Unable to load the settings from '{sb.GetPath("settings.json")}': " +
                "JSON deserialization for type 'Gallean.Configuration.GameSettings' was missing required properties including: 'renderResolution'."));
    }

    [Test]
    public async Task LoadBattleSpeedTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"battleSpeed\": \"Fast\"}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Fast, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public async Task LoadMovementSpeedTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"movementSpeed\": \"Fast\"}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Fast, null, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public async Task LoadUiSizeTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"uiSize\": \"Large\"}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Large, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public async Task LoadBattlePositionTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"battlePosition\": \"Right\"}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Right, true, true, false, true)));
    }

    [Test]
    public async Task LoadAudioLanguageTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"language\": \"English\", \"audioLanguage\": \"Russian\"}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, Language.English, Language.Russian, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public async Task LoadVoiceOverTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"voiceOver\": false}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, false)));
    }

    [Test]
    public async Task LoadLegacyUiScaleTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"uiScale\": 150}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public async Task LoadLegacyVolumeTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume\": 15, \"musicVolume\": 15, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(70, 70, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, true)));
    }

    [Test]
    public async Task LoadConfirmEndTurnTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"confirmEndTurn\": false}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, confirmEndTurn: false)));
    }

    [Test]
    public async Task LoadNintendoGamepadLayoutTest()
    {
        using Sandbox sb = Sandbox.Create();

        sb.WriteTextFile(
            "settings.json",
            "{\"formatVersion\": 6, \"soundVolume2\": 40, \"musicVolume2\": 25, \"windowed\": true, \"renderResolution\": 75, \"autoSaveInterval\": 3, \"nintendoGamepadLayout\": true}");

        GameSettingsStore store = new(sb.RootPath);

        Assert.That(await store.TryLoadAsync(), Is.EqualTo(GameSettings.Create(40, 25, true, 75, 3, 10, BattleSpeed.Normal, UiSize.Normal, true, MovementSpeed.Normal, null, null, BattlePosition.Left, true, true, false, confirmEndTurn: true, nintendoGamepadLayout: true)));
    }
}
