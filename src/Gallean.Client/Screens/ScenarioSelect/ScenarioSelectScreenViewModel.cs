using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Configuration;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class ScenarioSelectScreenViewModel : AbstractScreenViewModel
{
    private static readonly IReadOnlyList<Color> ModColors =
    [
        Theme.ScenarioSelect.Mod.AzureColor,
        Theme.ScenarioSelect.Mod.AmberColor,
        Theme.ScenarioSelect.Mod.VioletColor,
        Theme.ScenarioSelect.Mod.JadeColor,
        Theme.ScenarioSelect.Mod.RoseColor,
        Theme.ScenarioSelect.Mod.TealColor
    ];

    private readonly IAssetPreloader assetPreloader;
    private readonly IReadOnlyList<ScenarioSelectSource> sources;
    private readonly List<ModInfo> mods = [];
    private readonly MusicQueue musicQueue = MusicQueue.Create([new AssetSoundKey.MenuMusic { ModId = null }], isLooping: true);

    public ScenarioSelectScreenViewModel(GameViewModel gameViewModel, IAssetPreloader assetPreloader, IReadOnlyList<ScenarioSelectSource> sources)
    {
        this.assetPreloader = assetPreloader;
        this.sources = sources;

        Game = gameViewModel;

        foreach (ScenarioSelectSource source in sources)
        {
            if (source.Mod is not null)
            {
                mods.Add(source.Mod);
            }
        }

        List<ScenarioSelectItemViewModel> scenarios = [];

        foreach (ScenarioSelectSource source in sources)
        {
            foreach (GameScenario scenario in source.CustomScenarios)
            {
                scenarios.Add(CreateItem(scenario, source));
            }

            foreach (GameCampaign campaign in source.Campaigns)
            {
                if (campaign.IsSkirmish)
                {
                    foreach (GameScenario scenario in campaign.Scenarios)
                    {
                        scenarios.Add(CreateItem(scenario, source));
                    }
                }
            }
        }

        Scenarios = OrderScenarios(scenarios);
        SelectedScenario = Scenarios.Count > 0 ? Scenarios[0] : null;
        Background = MainMenuBackgroundViewModel.Create();
    }

    [ObservableProperty]
    public partial IReadOnlyList<ScenarioSelectItemViewModel> Scenarios { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    [NotifyPropertyChangedFor(nameof(IsCustomScenarioSelected))]
    [NotifyPropertyChangedFor(nameof(SelectedScenarioName))]
    [NotifyPropertyChangedFor(nameof(SelectedScenarioDescription))]
    [NotifyPropertyChangedFor(nameof(SelectedScenarioObjective))]
    [NotifyPropertyChangedFor(nameof(SelectedScenarioLevel))]
    [NotifyPropertyChangedFor(nameof(SelectedScenarioMapSize))]
    [NotifyPropertyChangedFor(nameof(SelectedScenarioCityCount))]
    [NotifyPropertyChangedFor(nameof(SelectedScenarioRaces))]
    [NotifyPropertyChangedFor(nameof(SelectedScenarioCreator))]
    public partial ScenarioSelectItemViewModel? SelectedScenario { get; set; }

    public GameViewModel Game { get; }
    public MainMenuBackgroundViewModel Background { get; }

    public bool IsCustomScenarioSelected => SelectedScenario?.Scenario.CustomScenarioId is not null;
    public string? SelectedScenarioName => SelectedScenario?.Scenario.Name;
    public string? SelectedScenarioDescription => SelectedScenario?.Scenario.Description;
    public string? SelectedScenarioObjective => FormatObjective(SelectedScenario?.Scenario);
    public string? SelectedScenarioLevel => SelectedScenario?.Scenario.SuggestedLevel.ToString();
    public string? SelectedScenarioMapSize => FormatMapSize(SelectedScenario?.Scenario);
    public string? SelectedScenarioCityCount => SelectedScenario?.Scenario.CityCount.ToString();
    public string? SelectedScenarioRaces => FormatRaces(SelectedScenario);
    public string? SelectedScenarioCreator => SelectedScenario?.Scenario.Creator;

    public override ScreenMusic Music => ScreenMusic.Tracks(musicQueue);
    public override AssetSoundKey OpenSound => new AssetSoundKey.InterfaceOpen { ModId = null };

    private static IReadOnlyList<ScenarioSelectItemViewModel> OrderScenarios(IEnumerable<ScenarioSelectItemViewModel> scenarios)
    {
        List<ScenarioSelectItemViewModel> result = [.. scenarios];

        result.Sort(CompareScenarios);

        return result;
    }

    private static int CompareScenarios(ScenarioSelectItemViewModel left, ScenarioSelectItemViewModel right)
    {
        int rv;

        rv = string.Compare(left.Scenario.Name, right.Scenario.Name, StringComparison.OrdinalIgnoreCase);
        if (rv != 0)
        {
            return rv;
        }

        rv = string.Compare(left.Scenario.Id, right.Scenario.Id, StringComparison.OrdinalIgnoreCase);
        if (rv != 0)
        {
            return rv;
        }

        rv = string.CompareOrdinal(left.Scenario.CustomScenarioId?.Value, right.Scenario.CustomScenarioId?.Value);
        if (rv != 0)
        {
            return rv;
        }

        rv = string.CompareOrdinal(left.Scenario.ModId?.Value, right.Scenario.ModId?.Value);
        if (rv != 0)
        {
            return rv;
        }

        return 0;
    }

    private static string? FormatRaces(ScenarioSelectItemViewModel? item)
    {
        if (item is not null)
        {
            List<string> names = [];

            foreach (ScenarioRace race in item.Scenario.PlayableRaces)
            {
                GlobalText name = item.Source.Texts.GetGlobalText(race.NameTextId);

                names.Add(name.Text);
            }

            return string.Join(", ", names);
        }
        else
        {
            return null;
        }
    }

    private static string? FormatObjective(GameScenario? scenario)
    {
        if (scenario?.Objective is not null)
        {
            return ScenarioFormatter.FormatObjective(scenario.Objective);
        }
        else
        {
            return null;
        }
    }

    private static string? FormatMapSize(GameScenario? scenario)
    {
        if (scenario is not null)
        {
            return $"{scenario.MapSize} × {scenario.MapSize}";
        }
        else
        {
            return null;
        }
    }

    private ScenarioSelectItemViewModel CreateItem(GameScenario scenario, ScenarioSelectSource source)
    {
        if (source.Mod is not null)
        {
            Color color = ModColors[mods.IndexOf(source.Mod) % ModColors.Count];

            return new ScenarioSelectItemViewModel(scenario, source, new ScenarioSelectModTagViewModel(source.Mod.Name, color));
        }
        else
        {
            return new ScenarioSelectItemViewModel(scenario, source, ModTag: null);
        }
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        if (SelectedScenario is null)
        {
            return;
        }

        ScenarioSelectSource source = SelectedScenario.Source;
        GameScenario scenario = SelectedScenario.Scenario;

        if (!Game.CheckModAssets(scenario.ModId))
        {
            return;
        }

        if (scenario.PlayableRaces.Count == 1)
        {
            Game.OpenScreen(new ScenarioConfigurationScreenViewModel(Game, source.Texts, source.Definitions, source.Stats, scenario, [scenario.PlayableRaces[0]]));
        }
        else
        {
            Game.OpenScreen(new RaceSelectScreenViewModel(Game, assetPreloader, source.Texts, source.Definitions, source.Stats, scenario));
        }
    }

    private bool CanStart()
    {
        return SelectedScenario is not null;
    }

    [RelayCommand]
    private async Task ImportAsync(IReadOnlyList<ScenarioImportFile>? files)
    {
        if (files is not null && files.Count > 0)
        {
            IReadOnlyList<GameScenario> scenarios = await Game.ImportCustomScenariosAsync(files);

            AddScenarios(scenarios);
        }
    }

    private ScenarioSelectSource FindSource(ModId? modId)
    {
        foreach (ScenarioSelectSource source in sources)
        {
            if (source.Mod?.Id == modId)
            {
                return source;
            }
        }

        throw new InvalidOperationException($"The mod '{modId}' is not loaded.");
    }

    private void AddScenarios(IReadOnlyList<GameScenario> scenarios)
    {
        if (scenarios.Count > 0)
        {
            HashSet<(ModId? ModId, CustomScenarioId? Id)> importedIds = [];
            List<ScenarioSelectItemViewModel> importedItems = [];
            List<ScenarioSelectItemViewModel> items = [];

            foreach (GameScenario scenario in scenarios)
            {
                if (importedIds.Add((scenario.ModId, scenario.CustomScenarioId)))
                {
                    importedItems.Add(CreateItem(scenario, FindSource(scenario.ModId)));
                }
            }

            items.AddRange(importedItems);

            foreach (ScenarioSelectItemViewModel item in Scenarios)
            {
                if (!importedIds.Contains((item.Scenario.ModId, item.Scenario.CustomScenarioId)))
                {
                    items.Add(item);
                }
            }

            Scenarios = OrderScenarios(items);
            SelectedScenario = Scenarios.FirstOrDefault(importedItems.Contains);
        }
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete()
    {
        if (SelectedScenario is not null && SelectedScenario.Scenario.CustomScenarioId is not null)
        {
            ScenarioSelectItemViewModel item = SelectedScenario;
            CustomScenarioId id = SelectedScenario.Scenario.CustomScenarioId.Value;

            Game.OpenScreen(new ConfirmPromptViewModel(
                TrSpans("Delete custom quest"),
                TrSpans("Delete \"{0}\" permanently?", SelectedScenario.Scenario.Name),
                Tr("Delete"),
                ConfirmPromptType.Danger,
                () => DeleteAsync(item, id)));
        }
    }

    private bool CanDelete()
    {
        return IsCustomScenarioSelected;
    }

    private async Task DeleteAsync(ScenarioSelectItemViewModel item, CustomScenarioId id)
    {
        if (await Game.TryDeleteCustomScenarioAsync(item.Source.Mod?.Id, id))
        {
            Scenarios = [.. Scenarios.Where(scenario => scenario != item)];
            SelectedScenario = Scenarios.Count > 0 ? Scenarios[0] : null;
        }
    }

    protected override bool TryClose()
    {
        Game.ShowMainMenuCommand.Execute(null);

        return true;
    }
}
