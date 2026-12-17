using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class RaceSelectScreenViewModel : AbstractScreenViewModel
{
    private readonly GameViewModel gameViewModel;
    private readonly IAssetPreloader assetPreloader;
    private readonly IGameTextProvider texts;
    private readonly IGameDefinitionProvider definitions;
    private readonly IUnitStatsProvider stats;
    private readonly GameScenario scenario;
    private readonly CleanupList assetLeases = new();

    public RaceSelectScreenViewModel(
        GameViewModel gameViewModel,
        IAssetPreloader assetPreloader,
        IGameTextProvider texts,
        IGameDefinitionProvider definitions,
        IUnitStatsProvider stats,
        GameScenario scenario)
    {
        this.gameViewModel = gameViewModel;
        this.assetPreloader = assetPreloader;
        this.texts = texts;
        this.definitions = definitions;
        this.stats = stats;
        this.scenario = scenario;

        List<RaceSelectItemViewModel> races = [];

        foreach (ScenarioRace race in scenario.PlayableRaces)
        {
            GlobalText name = texts.GetGlobalText(race.NameTextId);
            PlayerType playerType = races.Count > 0 ? PlayerType.Computer : PlayerType.Human;

            races.Add(new RaceSelectItemViewModel(this, race, name.Text, playerType));
        }

        Races = races;
        SelectedRace = Races.Count > 0 ? Races[0] : null;
    }

    [ObservableProperty]
    public partial RaceSelectItemViewModel? SelectedRace { get; set; }

    [ObservableProperty]
    public partial MenuBackgroundViewModel? Background { get; private set; }

    public IReadOnlyList<RaceSelectItemViewModel> Races { get; }

    public void OnPlayerTypeChanged()
    {
        NextCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Cycles the player type (human/computer) of the given race by the given step, wrapping
    /// around at the ends. Driven by gamepad left/right input on the race selection screen.
    /// </summary>
    public void CyclePlayerType(RaceSelectItemViewModel race, int step)
    {
        IReadOnlyList<PlayerType> playerTypes = race.PlayerTypes;

        if (playerTypes.Count < 2)
        {
            return;
        }

        int index = 0;

        for (int i = 0; i < playerTypes.Count; i++)
        {
            if (playerTypes[i] == race.PlayerType)
            {
                index = i;
                break;
            }
        }

        int next = (index + step) % playerTypes.Count;

        if (next < 0)
        {
            next += playerTypes.Count;
        }

        race.PlayerType = playerTypes[next];
    }

    public override void Dispose()
    {
        assetLeases.Dispose();
    }

    protected override void OnOpened()
    {
        PreloadBackgroundsAsync().FileAndForget();
    }

    private async Task PreloadBackgroundsAsync()
    {
        List<AssetPreloadItem> items = [];

        foreach (RaceSelectItemViewModel race in Races)
        {
            MenuBackgroundViewModel? viewModel = MenuBackgroundViewModel.TryCreateRaceSelection(race.Race, definitions.ModId);

            if (viewModel is not null)
            {
                items.AddRange(viewModel.GetPreloadItems());
            }
        }

        assetLeases.Add(await assetPreloader.PreloadAsync(items));
    }

    partial void OnSelectedRaceChanged(RaceSelectItemViewModel? value)
    {
        if (value is null)
        {
            Background = null;
        }
        else
        {
            MenuBackgroundViewModel? viewModel = MenuBackgroundViewModel.TryCreateRaceSelection(value.Race, definitions.ModId);

            if (Background?.SpriteKey != viewModel?.SpriteKey)
            {
                Background = viewModel;
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanNext))]
    private void Next()
    {
        ImmutableArray<ScenarioRace>.Builder humanRaces = ImmutableArray.CreateBuilder<ScenarioRace>();

        foreach (RaceSelectItemViewModel race in Races)
        {
            if (race.IsHuman)
            {
                humanRaces.Add(race.ScenarioRace);
            }
        }

        ScenarioConfigurationScreenViewModel configurationScreen = new(gameViewModel, texts, definitions, stats, scenario, humanRaces.ToImmutable());
        gameViewModel.OpenScreen(configurationScreen);
    }

    private bool CanNext()
    {
        foreach (RaceSelectItemViewModel race in Races)
        {
            if (race.IsHuman)
            {
                return true;
            }
        }

        return false;
    }

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }
}
