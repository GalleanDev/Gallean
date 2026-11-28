using System.ComponentModel;
using Gallean.Configuration;

namespace Gallean.Client;

internal sealed class SettingsScreenViewModel : AbstractScreenViewModel
{
    private readonly GameViewModel gameViewModel;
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
    private BattlePosition battlePosition;
    private bool reachHighlight;

    public SettingsScreenViewModel(GameViewModel gameViewModel)
    {
        this.gameViewModel = gameViewModel;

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
        battlePosition = gameViewModel.Settings.BattlePosition;
        reachHighlight = gameViewModel.Settings.ReachHighlight;

        gameViewModel.PropertyChanged += OnGamePropertyChanged;
    }

    public int MinVolume => GameSettings.MinVolume;
    public int MaxVolume => GameSettings.MaxVolume;

    public IReadOnlyList<int> RenderResolutions { get; } = [50, 75, 100];
    public IReadOnlyList<UiSize> UiSizes => Enum.GetValues<UiSize>();
    public IReadOnlyList<int> AutoSaveIntervals => [1, 3, 5, 10, 0];
    public IReadOnlyList<int> AutoSaveLimits { get; } = [1, 3, 5, 10, 20];
    public IReadOnlyList<BattleSpeed> BattleSpeeds => Enum.GetValues<BattleSpeed>();
    public IReadOnlyList<MovementSpeed> MovementSpeeds => Enum.GetValues<MovementSpeed>();
    public IReadOnlyList<Language> Languages { get; } = Enum.GetValues<Language>();
    public IReadOnlyList<BattlePosition> BattlePositions => Enum.GetValues<BattlePosition>();
    public IReadOnlyList<bool> ReachHighlights { get; } = [true, false];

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
                Apply();
            }
        }
    }

    public MovementSpeed MovementSpeed
    {
        get => movementSpeed;
        set
        {
            if (SetProperty(ref movementSpeed, value))
            {
                Apply();
            }
        }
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

    public BattlePosition BattlePosition
    {
        get => battlePosition;
        set
        {
            if (SetProperty(ref battlePosition, value))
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
        gameViewModel.UpdateSettings(GameSettings.Create(soundVolume, musicVolume, gameViewModel.IsWindowed, renderResolution, autoSaveInterval, autoSaveLimit, battleSpeed, uiSize, lockCursor, movementSpeed, interfaceLanguage, audioLanguage, battlePosition, reachHighlight));
    }

    private void OnGamePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GameViewModel.IsWindowed))
        {
            OnPropertyChanged(nameof(Windowed));
        }
    }
}
