using System.Text.Json.Serialization;
using Gallean.Engine.Contracts;

namespace Gallean.Configuration;

public sealed record GameSettings(
    [property: JsonPropertyOrder(-1)] int FormatVersion,
    bool Windowed,
    int RenderResolution,
    int AutoSaveInterval = GameSettings.DefaultAutoSaveInterval,
    int AutoSaveLimit = GameSettings.DefaultAutoSaveLimit,
    BattleSpeed BattleSpeed = GameSettings.DefaultBattleSpeed,
    UiSize UiSize = GameSettings.DefaultUiSize,
    bool LockCursor = true,
    MovementSpeed MovementSpeed = GameSettings.DefaultMovementSpeed,
    [property: JsonPropertyName("language")] Language? InterfaceLanguage = null,
    BattlePosition BattlePosition = GameSettings.DefaultBattlePosition,
    int SoundVolume = GameSettings.DefaultSoundVolume,
    int MusicVolume = GameSettings.DefaultMusicVolume,
    Language? AudioLanguage = null,
    bool ReachHighlight = true,
    bool AllowPathBattles = true,
    bool MapGrid = false,
    bool VoiceOver = true,
    bool ConfirmEndTurn = true,
    bool NintendoGamepadLayout = false,
    int CursorSpeedPercent = 100,
    bool CycleAllStacks = false)
{
    public int CursorSpeedPercent { get; } = Math.Clamp(CursorSpeedPercent, 50, 200);

    public const int CurrentFormatVersion = 6;
    public const int MinVolume = 0;
    public const int MaxVolume = 100;
    public const int DefaultSoundVolume = 70;
    public const int DefaultMusicVolume = 70;
    public const int MinRenderResolution = 50;
    public const int MaxRenderResolution = 100;
    public const int DefaultAutoSaveInterval = 5;
    public const int MinAutoSaveLimit = 1;
    public const int DefaultAutoSaveLimit = 10;
    public const BattleSpeed DefaultBattleSpeed = BattleSpeed.Normal;
    public const MovementSpeed DefaultMovementSpeed = MovementSpeed.Normal;
    public const UiSize DefaultUiSize = UiSize.Normal;
    public const BattlePosition DefaultBattlePosition = BattlePosition.Left;

    public static GameSettings Default { get; } = Create(
        DefaultSoundVolume,
        DefaultMusicVolume,
        false,
        MaxRenderResolution,
        DefaultAutoSaveInterval,
        DefaultAutoSaveLimit,
        DefaultBattleSpeed,
        DefaultUiSize,
        true,
        DefaultMovementSpeed,
        null,
        null,
        DefaultBattlePosition,
        true,
        true,
        false,
        true,
        true,
        false);

    [JsonPropertyName("soundVolume2")]
    public int SoundVolume { get; } = Math.Clamp(SoundVolume, MinVolume, MaxVolume);

    [JsonPropertyName("musicVolume2")]
    public int MusicVolume { get; } = Math.Clamp(MusicVolume, MinVolume, MaxVolume);

    public int RenderResolution { get; } = Math.Clamp(RenderResolution, MinRenderResolution, MaxRenderResolution);
    public int AutoSaveInterval { get; } = Math.Max(AutoSaveInterval, 0);
    public int AutoSaveLimit { get; } = Math.Max(AutoSaveLimit, MinAutoSaveLimit);

    public static GameSettings Create(
        int soundVolume,
        int musicVolume,
        bool windowed,
        int renderResolution,
        int autoSaveInterval,
        int autoSaveLimit,
        BattleSpeed battleSpeed,
        UiSize uiSize,
        bool lockCursor,
        MovementSpeed movementSpeed,
        Language? interfaceLanguage,
        Language? audioLanguage,
        BattlePosition battlePosition,
        bool reachHighlight,
        bool allowPathBattles,
        bool mapGrid,
        bool voiceOver = true,
        bool confirmEndTurn = true,
        bool nintendoGamepadLayout = false,
        int cursorSpeedPercent = 100,
        bool cycleAllStacks = false)
    {
        return new GameSettings(
            CurrentFormatVersion,
            windowed,
            renderResolution,
            autoSaveInterval,
            autoSaveLimit,
            battleSpeed,
            uiSize,
            lockCursor,
            movementSpeed,
            interfaceLanguage,
            battlePosition,
            soundVolume,
            musicVolume,
            audioLanguage,
            reachHighlight,
            allowPathBattles,
            mapGrid,
            voiceOver,
            confirmEndTurn,
            nintendoGamepadLayout,
            cursorSpeedPercent,
            cycleAllStacks);
    }
}
