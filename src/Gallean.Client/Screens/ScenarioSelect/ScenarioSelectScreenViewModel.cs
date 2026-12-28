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
    private readonly List<ScenarioSelectItemViewModel> items = [];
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

        foreach (ScenarioSelectSource source in sources)
        {
            foreach (GameCampaign campaign in source.Campaigns)
            {
                if (campaign.IsSkirmish)
                {
                    foreach (GameScenario scenario in campaign.Scenarios)
                    {
                        items.Add(CreateItem(scenario, source));
                    }
                }
            }
        }

        foreach (ScenarioSelectSource source in sources)
        {
            foreach (GameScenario scenario in source.CustomScenarios)
            {
                items.Add(CreateItem(scenario, source));
            }
        }

        Scenarios = BuildScenarios(items);
        SelectedScenario = Scenarios.Count > 0 ? Scenarios[0] : null;
        Background = MainMenuBackgroundViewModel.Create();
    }

    [ObservableProperty]
    public partial IReadOnlyList<ScenarioSelectItemViewModel> Scenarios { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    [NotifyPropertyChangedFor(nameof(CanDelete))]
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

    public bool CanDelete => SelectedScenario?.Scenario.CustomScenarioId is not null;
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

    private static IReadOnlyList<ScenarioSelectItemViewModel> BuildScenarios(IReadOnlyList<ScenarioSelectItemViewModel> items)
    {
        List<ScenarioSelectItemViewModel> result = [];

        foreach (ScenarioSelectItemViewModel item in items)
        {
            if (item.Scenario.CustomScenarioId is not null)
            {
                result.RemoveAll(other => IsSameScenario(other.Scenario, item.Scenario));
            }

            result.Add(item);
        }

        result.Sort(CompareScenarios);

        return result;
    }

    private static bool IsSameScenario(GameScenario left, GameScenario right)
    {
        return left.ModId == right.ModId &&
               left.Name == right.Name &&
               left.Creator == right.Creator &&
               left.MapSize == right.MapSize &&
               left.CityCount == right.CityCount &&
               left.SuggestedLevel == right.SuggestedLevel &&
               left.PlayableRaces.SequenceEqual(right.PlayableRaces);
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

        IReadOnlyList<ScenarioModViewModel> mods = [.. EnumerateMods(source)];
        ScenarioModViewModel mod = mods[0];

        if (scenario.PlayableRaces.Count == 1)
        {
            Game.OpenScreen(new ScenarioConfigurationScreenViewModel(Game, mod, mods, scenario, [scenario.PlayableRaces[0]]));
        }
        else
        {
            Game.OpenScreen(new RaceSelectScreenViewModel(Game, assetPreloader, mod, mods, scenario));
        }
    }

    private IEnumerable<ScenarioModViewModel> EnumerateMods(ScenarioSelectSource source)
    {
        yield return new ScenarioModViewModel(source.Mod, source.Texts, source.Definitions, source.Stats);

        if (source.Mod is null)
        {
            foreach (ScenarioSelectSource other in sources)
            {
                if (other.Mod is not null)
                {
                    yield return new ScenarioModViewModel(other.Mod, other.Texts, other.Definitions, other.Stats);
                }
            }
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
            List<ScenarioSelectItemViewModel> importedItems = [];

            foreach (GameScenario scenario in scenarios)
            {
                ScenarioSelectItemViewModel importedItem = CreateItem(scenario, FindSource(scenario.ModId));

                items.RemoveAll(item => item.Scenario.ModId == scenario.ModId && item.Scenario.CustomScenarioId == scenario.CustomScenarioId);
                items.Add(importedItem);
                importedItems.Add(importedItem);
            }

            Scenarios = BuildScenarios(items);
            SelectedScenario = Scenarios.FirstOrDefault(importedItems.Contains);
        }
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete()
    {
        if (SelectedScenario is not null && SelectedScenario.Scenario.CustomScenarioId is not null)
        {
            ScenarioSelectItemViewModel item = SelectedScenario;

            Game.OpenScreen(new ConfirmPromptViewModel(
                TrSpans("Delete custom quest"),
                TrSpans("Delete \"{0}\" permanently?", SelectedScenario.Scenario.Name),
                Tr("Delete"),
                ConfirmPromptType.Danger,
                () => DeleteAsync(item)));
        }
    }

    private async Task DeleteAsync(ScenarioSelectItemViewModel item)
    {
        List<(ScenarioSelectItemViewModel Item, CustomScenarioId Id)> versions = [];

        foreach (ScenarioSelectItemViewModel other in items)
        {
            if (other.Scenario.CustomScenarioId is { } id)
            {
                if (IsSameScenario(other.Scenario, item.Scenario))
                {
                    versions.Add((other, id));
                }
            }
        }

        foreach ((ScenarioSelectItemViewModel version, CustomScenarioId id) in versions)
        {
            if (!await Game.TryDeleteCustomScenarioAsync(version.Source.Mod?.Id, id))
            {
                return;
            }

            items.Remove(version);
        }

        Scenarios = BuildScenarios(items);
        SelectedScenario = Scenarios.Count > 0 ? Scenarios[0] : null;
    }

    protected override bool TryClose()
    {
        Game.ShowMainMenuCommand.Execute(null);

        return true;
    }
}
