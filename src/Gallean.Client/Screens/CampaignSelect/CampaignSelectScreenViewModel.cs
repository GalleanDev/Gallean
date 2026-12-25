using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed partial class CampaignSelectScreenViewModel : AbstractScreenViewModel
{
    private readonly IAssetPreloader assetPreloader;
    private readonly IGameTextProvider texts;
    private readonly IGameDefinitionProvider definitions;
    private readonly IUnitStatsProvider stats;
    private readonly MusicQueue musicQueue;
    private readonly CleanupList assetLeases = new();
    private readonly IReadOnlyList<GameCampaign> campaigns;
    private IReadOnlyList<GameCampaign> customCampaigns;
    private bool isBackgroundRevealed;

    public CampaignSelectScreenViewModel(
        GameViewModel gameViewModel,
        IAssetPreloader assetPreloader,
        IGameTextProvider texts,
        IGameDefinitionProvider definitions,
        IUnitStatsProvider stats,
        IReadOnlyList<GameCampaign> campaigns,
        IReadOnlyList<GameCampaign> customCampaigns)
    {
        this.assetPreloader = assetPreloader;
        this.texts = texts;
        this.definitions = definitions;
        this.stats = stats;
        this.campaigns = campaigns;
        this.customCampaigns = customCampaigns;
        musicQueue = MusicQueue.Create([new AssetSoundKey.MenuMusic { ModId = definitions.ModId }], isLooping: true);

        Game = gameViewModel;
        Mod = gameViewModel.Mods.FirstOrDefault(mod => mod.Id == definitions.ModId);
        (MainCampaigns, ExpansionCampaigns) = BuildItems();
        CustomCampaigns = BuildCustomItems();
        SelectedCampaign = FindFirstItem();
    }

    [ObservableProperty]
    public partial IReadOnlyList<CampaignSelectItemViewModel> CustomCampaigns { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FirstScenario))]
    [NotifyPropertyChangedFor(nameof(IsCustomCampaignSelected))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial CampaignSelectItemViewModel? SelectedCampaign { get; set; }

    [ObservableProperty]
    public partial CampaignSelectItemViewModel? SelectedMainCampaign { get; set; }

    [ObservableProperty]
    public partial CampaignSelectItemViewModel? SelectedExpansionCampaign { get; set; }

    [ObservableProperty]
    public partial CampaignSelectItemViewModel? SelectedCustomCampaign { get; set; }

    [ObservableProperty]
    public partial MenuBackgroundViewModel? Background { get; private set; }

    public MainMenuBackgroundViewModel MainMenuBackground { get; } = MainMenuBackgroundViewModel.Create();
    public IReadOnlyList<CampaignSelectItemViewModel> MainCampaigns { get; }
    public IReadOnlyList<CampaignSelectItemViewModel> ExpansionCampaigns { get; }
    public GameViewModel Game { get; }
    public ModInfo? Mod { get; }
    public bool IsCustomCampaignSelected => SelectedCampaign?.Campaign.CustomScenarioId is not null;

    public GameScenario? FirstScenario
    {
        get
        {
            if (SelectedCampaign is null)
            {
                return null;
            }
            else
            {
                return SelectedCampaign.Campaign.Scenarios[0];
            }
        }
    }

    public override ScreenMusic Music => ScreenMusic.Tracks(musicQueue);
    public override AssetSoundKey OpenSound => new AssetSoundKey.InterfaceOpen { ModId = definitions.ModId };

    private static int CompareCampaigns(GameCampaign left, GameCampaign right)
    {
        bool leftCustom = left.CustomScenarioId is not null;
        bool rightCustom = right.CustomScenarioId is not null;
        int leftOrder = GetCampaignOrder(left.PlayRace.Race);
        int rightOrder = GetCampaignOrder(right.PlayRace.Race);
        int rv;

        rv = leftCustom.CompareTo(rightCustom);
        if (rv != 0)
        {
            return rv;
        }

        rv = leftOrder.CompareTo(rightOrder);
        if (rv != 0)
        {
            return rv;
        }

        rv = string.Compare(left.Id, right.Id, StringComparison.OrdinalIgnoreCase);
        if (rv != 0)
        {
            return rv;
        }

        rv = string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
        if (rv != 0)
        {
            return rv;
        }

        rv = string.CompareOrdinal(left.CustomScenarioId?.Value, right.CustomScenarioId?.Value);
        if (rv != 0)
        {
            return rv;
        }

        return 0;
    }

    private static CampaignSelectItemViewModel? FindItem(IReadOnlyList<CampaignSelectItemViewModel> items, CampaignSelectItemViewModel? item)
    {
        if (item is not null && items.Contains(item))
        {
            return item;
        }
        else
        {
            return null;
        }
    }

    private static UnitDefinitionId GetLeader(IGameDefinitionProvider definitions, WorldRaceDefinition race, UnitLeaderCategory category)
    {
        foreach (UnitDefinitionId leaderId in race.Leaders)
        {
            UnitDefinition leader = definitions.GetUnit(leaderId);

            if (leader.LeaderCategory == category)
            {
                return leaderId;
            }
        }

        throw new InvalidOperationException($"Race {race.Race} has no {category} leader.");
    }

    private static int GetCampaignOrder(WorldRace race)
    {
        return race switch
        {
            WorldRace.Undead => 0,
            WorldRace.Human => 1,
            WorldRace.Heretic => 2,
            WorldRace.Dwarf => 3,
            WorldRace.Elf => 4,
            WorldRace.Neutral => 5
        };
    }

    public override void Dispose()
    {
        assetLeases.Dispose();
    }

    protected override void OnOpened()
    {
        PreloadBackgroundsAsync().FileAndForget();
    }

    private static List<AssetPreloadItem> GetBackgroundPreloadItems(IEnumerable<WorldRace> races, ModId? modId)
    {
        List<AssetPreloadItem> items = [];

        foreach (WorldRace race in races)
        {
            MenuBackgroundViewModel? viewModel = MenuBackgroundViewModel.TryCreateRaceSelection(race, modId);

            if (viewModel is not null)
            {
                items.AddRange(viewModel.GetPreloadItems());
            }
        }

        return items;
    }

    private async Task PreloadBackgroundsAsync()
    {
        IReadOnlyList<CampaignSelectItemViewModel> items = [.. MainCampaigns, .. ExpansionCampaigns, .. CustomCampaigns];

        assetLeases.Add(await assetPreloader.PreloadAsync(GetBackgroundPreloadItems(items.Select(item => item.Campaign.PlayRace.Race).Distinct(), definitions.ModId)));
    }

    [RelayCommand]
    private async Task RevealBackgroundAsync()
    {
        if (SelectedCampaign is not null)
        {
            assetLeases.Add(await assetPreloader.PreloadAsync(GetBackgroundPreloadItems([SelectedCampaign.Campaign.PlayRace.Race], definitions.ModId)));
        }

        isBackgroundRevealed = true;
        ShowSelectedBackground();
    }

    partial void OnSelectedCampaignChanged(CampaignSelectItemViewModel? value)
    {
        SelectedMainCampaign = FindItem(MainCampaigns, value);
        SelectedExpansionCampaign = FindItem(ExpansionCampaigns, value);
        SelectedCustomCampaign = FindItem(CustomCampaigns, value);

        if (isBackgroundRevealed)
        {
            ShowSelectedBackground();
        }
    }

    partial void OnSelectedMainCampaignChanged(CampaignSelectItemViewModel? value)
    {
        if (value is not null)
        {
            SelectedCampaign = value;
        }
    }

    partial void OnSelectedExpansionCampaignChanged(CampaignSelectItemViewModel? value)
    {
        if (value is not null)
        {
            SelectedCampaign = value;
        }
    }

    partial void OnSelectedCustomCampaignChanged(CampaignSelectItemViewModel? value)
    {
        if (value is not null)
        {
            SelectedCampaign = value;
        }
    }

    private void ShowSelectedBackground()
    {
        if (SelectedCampaign is null)
        {
            Background = null;
        }
        else
        {
            MenuBackgroundViewModel? viewModel = MenuBackgroundViewModel.TryCreateRaceSelection(SelectedCampaign.Campaign.PlayRace.Race, definitions.ModId);

            if (Background?.SpriteKey != viewModel?.SpriteKey)
            {
                Background = viewModel;
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        if (SelectedCampaign is null || FirstScenario is null)
        {
            return;
        }

        Game.OpenScreen(new ScenarioConfigurationScreenViewModel(Game, texts, definitions, stats, FirstScenario, [SelectedCampaign.Campaign.PlayRace]));
    }

    private bool CanStart()
    {
        return FirstScenario is not null;
    }

    private (IReadOnlyList<CampaignSelectItemViewModel> MainCampaigns, IReadOnlyList<CampaignSelectItemViewModel> ExpansionCampaigns) BuildItems()
    {
        List<GameCampaign> orderedCampaigns = [.. campaigns.Where(campaign => !campaign.IsSkirmish)];

        orderedCampaigns.Sort(CompareCampaigns);

        List<CampaignSelectItemViewModel> mainItems = [];
        List<CampaignSelectItemViewModel> expansionItems = [];
        HashSet<WorldRace> races = [];

        foreach (GameCampaign campaign in orderedCampaigns)
        {
            GlobalText raceName = texts.GetGlobalText(campaign.PlayRace.NameTextId);
            WorldRaceDefinition race = definitions.GetRace(campaign.PlayRace.Race);
            string name = CampaignFormatter.FormatName(campaign);

            if (races.Add(campaign.PlayRace.Race))
            {
                AssetSpriteKey.UnitPortrait portraitKey = new(GetLeader(definitions, race, UnitLeaderCategory.Fighter)) { ModId = definitions.ModId };

                mainItems.Add(new CampaignSelectItemViewModel(campaign, portraitKey, raceName.Text, name));
            }
            else
            {
                AssetSpriteKey.UnitPortrait portraitKey = new(GetLeader(definitions, race, UnitLeaderCategory.Mage)) { ModId = definitions.ModId };
                string level = Tr("Level {0}+", campaign.Scenarios[0].SuggestedLevel);

                expansionItems.Add(new CampaignSelectItemViewModel(campaign, portraitKey, raceName.Text, $"{name} ({level})"));
            }
        }

        return (mainItems, expansionItems);
    }

    private IReadOnlyList<CampaignSelectItemViewModel> BuildCustomItems()
    {
        List<GameCampaign> orderedCampaigns = [.. customCampaigns];

        orderedCampaigns.Sort(CompareCampaigns);

        List<CampaignSelectItemViewModel> items = [];

        foreach (GameCampaign campaign in orderedCampaigns)
        {
            GlobalText raceName = texts.GetGlobalText(campaign.PlayRace.NameTextId);
            WorldRaceDefinition race = definitions.GetRace(campaign.PlayRace.Race);
            AssetSpriteKey.UnitPortrait portraitKey = new(GetLeader(definitions, race, UnitLeaderCategory.Explorer)) { ModId = definitions.ModId };

            items.Add(new CampaignSelectItemViewModel(campaign, portraitKey, raceName.Text, campaign.Name));
        }

        return items;
    }

    private CampaignSelectItemViewModel? FindFirstItem()
    {
        IReadOnlyList<CampaignSelectItemViewModel> items = [.. MainCampaigns, .. ExpansionCampaigns, .. CustomCampaigns];

        return items.Count > 0 ? items[0] : null;
    }

    [RelayCommand]
    private async Task ImportAsync(IReadOnlyList<ScenarioImportFile>? files)
    {
        if (files is not null && files.Count > 0)
        {
            IReadOnlyList<GameCampaign> campaigns = await Game.ImportCustomCampaignsAsync(definitions.ModId, files);

            if (campaigns.Count > 0)
            {
                HashSet<CustomScenarioId?> importedIds = [];
                List<GameCampaign> importedCampaigns = [];

                foreach (GameCampaign campaign in campaigns)
                {
                    if (importedIds.Add(campaign.CustomScenarioId))
                    {
                        importedCampaigns.Add(campaign);
                    }
                }

                foreach (GameCampaign campaign in customCampaigns)
                {
                    if (!importedIds.Contains(campaign.CustomScenarioId))
                    {
                        importedCampaigns.Add(campaign);
                    }
                }

                customCampaigns = importedCampaigns;
                CustomCampaigns = BuildCustomItems();
                SelectedCampaign = FindFirstCustomItem(importedIds);
            }
        }
    }

    private CampaignSelectItemViewModel? FindFirstCustomItem(HashSet<CustomScenarioId?> ids)
    {
        foreach (CampaignSelectItemViewModel item in CustomCampaigns)
        {
            if (ids.Contains(item.Campaign.CustomScenarioId))
            {
                return item;
            }
        }

        return null;
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete()
    {
        if (SelectedCampaign is not null && SelectedCampaign.Campaign.CustomScenarioId is not null)
        {
            CustomScenarioId id = SelectedCampaign.Campaign.CustomScenarioId.Value;

            Game.OpenScreen(new ConfirmPromptViewModel(
                TrSpans("Delete custom saga"),
                TrSpans("Delete \"{0}\" permanently?", SelectedCampaign.Campaign.Name),
                Tr("Delete"),
                ConfirmPromptType.Danger,
                () => DeleteAsync(id)));
        }
    }

    private bool CanDelete()
    {
        return IsCustomCampaignSelected;
    }

    private async Task DeleteAsync(CustomScenarioId id)
    {
        if (await Game.TryDeleteCustomScenarioAsync(definitions.ModId, id))
        {
            customCampaigns = [.. customCampaigns.Where(campaign => campaign.CustomScenarioId != id)];
            CustomCampaigns = BuildCustomItems();
            SelectedCampaign = FindFirstItem();
        }
    }

    [RelayCommand]
    private void SelectMod()
    {
        Game.OpenScreen(new ModSelectPromptViewModel(Game.Mods, definitions.ModId, Game.Language, SelectModAsync));
    }

    private async Task SelectModAsync(ModId? modId)
    {
        if (modId != definitions.ModId)
        {
            await Game.ShowModCampaignSelectAsync(modId);
        }
    }

    protected override bool TryClose()
    {
        Game.ShowMainMenuCommand.Execute(null);

        return true;
    }
}
