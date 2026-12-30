using System.ComponentModel;
using Gallean.Configuration;

namespace Gallean.Client;

internal sealed class SettingsScreenViewModel : AbstractScreenViewModel
{
    private readonly GameViewModel gameViewModel;
    private int cursorSpeedPercent;
    private int soundVolume;
    private int musicVolume;
    private int renderResolution;
    private int autoSaveInterval;
    private int autoSaveLimit;
    private BattleSpeed battleSpeed;
    private MovementSpeed movementSpeed;
    private UiSize uiSize;
    private bool lockCursor;
    private Language? interfaceLanguage;
    private Language? audioLanguage;
    private bool reachHighlight;
    private bool allowPathBattles;
    private bool mapGrid;
    private bool voiceOver;
    private bool confirmEndTurn;
    private bool cycleAllStacks;
    private bool nintendoGamepadLayout;

    public SettingsScreenViewModel(GameViewModel gameViewModel)
    {
        this.gameViewModel = gameViewModel;

        cursorSpeedPercent = gameViewModel.Settings.CursorSpeedPercent;
        soundVolume = gameViewModel.Settings.SoundVolume;
        musicVolume = gameViewModel.Settings.MusicVolume;
        renderResolution = gameViewModel.Settings.RenderResolution;
        autoSaveInterval = gameViewModel.Settings.AutoSaveInterval;
        autoSaveLimit = gameViewModel.Settings.AutoSaveLimit;
        battleSpeed = gameViewModel.Settings.BattleSpeed;
        movementSpeed = gameViewModel.Settings.MovementSpeed;
        uiSize = gameViewModel.Settings.UiSize;
        lockCursor = gameViewModel.Settings.LockCursor;
        interfaceLanguage = gameViewModel.Settings.InterfaceLanguage;
        audioLanguage = gameViewModel.Settings.AudioLanguage;
        reachHighlight = gameViewModel.Settings.ReachHighlight;
        allowPathBattles = gameViewModel.Settings.AllowPathBattles;
        mapGrid = gameViewModel.Settings.MapGrid;
        voiceOver = gameViewModel.Settings.VoiceOver;
        confirmEndTurn = gameViewModel.Settings.ConfirmEndTurn;
        cycleAllStacks = gameViewModel.Settings.CycleAllStacks;
        nintendoGamepadLayout = gameViewModel.Settings.NintendoGamepadLayout;

        gameViewModel.PropertyChanged += OnGamePropertyChanged;
    }

    public int MinVolume => GameSettings.MinVolume;
    public int MaxVolume => GameSettings.MaxVolume;

    public IReadOnlyList<int> RenderResolutions { get; } = [50, 75, 100];
    public IReadOnlyList<UiSize> UiSizes => Enum.GetValues<UiSize>();
    public IReadOnlyList<int> AutoSaveIntervals => [1, 3, 5, 10, 0];
    public IReadOnlyList<int> AutoSaveLimits { get; } = [1, 3, 5, 10, 20];
    public int MaxBattleSpeedStep => Enum.GetValues<BattleSpeed>().Length - 1;
    public int MaxMovementSpeedStep => Enum.GetValues<MovementSpeed>().Length - 1;
    public IReadOnlyList<Language> Languages { get; } = Enum.GetValues<Language>();

    public int SoundVolume
    {
        get => soundVolume;
        set
        {
            if (SetProperty(ref soundVolume, value))
            {
                Apply();
            }
        }
    }

    public int MusicVolume
    {
        get => musicVolume;
        set
        {
            if (SetProperty(ref musicVolume, value))
            {
                Apply();
            }
        }
    }

    public int RenderResolution
    {
        get => renderResolution;
        set
        {
            if (SetProperty(ref renderResolution, value))
            {
                Apply();
            }
        }
    }

    public UiSize UiSize
    {
        get => uiSize;
        set
        {
            if (SetProperty(ref uiSize, value))
            {
                Apply();
            }
        }
    }

    public int AutoSaveInterval
    {
        get => autoSaveInterval;
        set
        {
            if (SetProperty(ref autoSaveInterval, value))
            {
                Apply();
            }
        }
    }

    public int AutoSaveLimit
    {
        get => autoSaveLimit;
        set
        {
            if (SetProperty(ref autoSaveLimit, value))
            {
                Apply();
            }
        }
    }

    public BattleSpeed BattleSpeed
    {
        get => battleSpeed;
        set
        {
            if (SetProperty(ref battleSpeed, value))
            {
                OnPropertyChanged(nameof(BattleSpeedStep));
                Apply();
            }
        }
    }

    public int BattleSpeedStep
    {
        get => (int)battleSpeed;
        set => BattleSpeed = (BattleSpeed)value;
    }

    public MovementSpeed MovementSpeed
    {
        get => movementSpeed;
        set
        {
            if (SetProperty(ref movementSpeed, value))
            {
                OnPropertyChanged(nameof(MovementSpeedStep));
                Apply();
            }
        }
    }

    public int MovementSpeedStep
    {
        get => (int)movementSpeed;
        set => MovementSpeed = (MovementSpeed)value;
    }

    public bool LockCursor
    {
        get => lockCursor;
        set
        {
            if (SetProperty(ref lockCursor, value))
            {
                Apply();
            }
        }
    }

    public Language InterfaceLanguage
    {
        get => interfaceLanguage ?? gameViewModel.Settings.EffectiveInterfaceLanguage;
        set
        {
            if (SetProperty(ref interfaceLanguage, value))
            {
                OnPropertyChanged(nameof(AudioLanguage));
                Apply();
            }
        }
    }

    public Language AudioLanguage
    {
        get => audioLanguage ?? InterfaceLanguage;
        set
        {
            if (SetProperty(ref audioLanguage, value))
            {
                Apply();
            }
        }
    }

    public bool ReachHighlight
    {
        get => reachHighlight;
        set
        {
            if (SetProperty(ref reachHighlight, value))
            {
                Apply();
            }
        }
    }

    public bool AllowPathBattles
    {
        get => allowPathBattles;
        set
        {
            if (SetProperty(ref allowPathBattles, value))
            {
                Apply();
            }
        }
    }

    public bool MapGrid
    {
        get => mapGrid;
        set
        {
            if (SetProperty(ref mapGrid, value))
            {
                Apply();
            }
        }
    }

    public bool VoiceOver
    {
        get => voiceOver;
        set
        {
            if (SetProperty(ref voiceOver, value))
            {
                Apply();
            }
        }
    }

    public bool ConfirmEndTurn
    {
        get => confirmEndTurn;
        set
        {
            if (SetProperty(ref confirmEndTurn, value))
            {
                Apply();
            }
        }
    }

    public bool CycleAllStacks
    {
        get => cycleAllStacks;
        set
        {
            if (SetProperty(ref cycleAllStacks, value))
            {
                Apply();
            }
        }
    }

    public int CursorSpeedPercent
    {
        get => cursorSpeedPercent;
        set
        {
            if (SetProperty(ref cursorSpeedPercent, Math.Clamp(value, 50, 200)))
                Apply();
        }
    }

    public bool NintendoGamepadLayout
    {
        get => nintendoGamepadLayout;
        set
        {
            if (SetProperty(ref nintendoGamepadLayout, value))
            {
                Apply();
            }
        }
    }

    public bool Windowed
    {
        get => gameViewModel.IsWindowed;
        set => gameViewModel.IsWindowed = value;
    }

    public override void Dispose()
    {
        gameViewModel.PropertyChanged -= OnGamePropertyChanged;

        base.Dispose();
    }

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }

    private void Apply()
    {
        gameViewModel.UpdateSettings(GameSettings.Create(soundVolume, musicVolume, gameViewModel.IsWindowed, renderResolution, autoSaveInterval, autoSaveLimit, battleSpeed, uiSize, lockCursor, movementSpeed, interfaceLanguage, audioLanguage, gameViewModel.Settings.BattlePosition, reachHighlight, allowPathBattles, mapGrid, voiceOver, confirmEndTurn, nintendoGamepadLayout, cursorSpeedPercent, cycleAllStacks));
    }

    private void OnGamePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GameViewModel.IsWindowed))
        {
            OnPropertyChanged(nameof(Windowed));
        }
    }
}
